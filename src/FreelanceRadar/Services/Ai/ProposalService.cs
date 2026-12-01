using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Models;

namespace FreelanceRadar.Services.Ai;

public sealed class ProposalService : IProposalService
{
    private const int MaxContentLength = 10000;
    private readonly AppDbContext _db;
    private readonly IProfessionalContextService _context;
    private readonly IAiProvider _provider;

    public ProposalService(AppDbContext db, IProfessionalContextService context, IAiProvider provider)
    {
        _db = db;
        _context = context;
        _provider = provider;
    }

    public async Task<ProposalGenerationResponse?> GenerateAsync(Guid userId, ProposalGenerateRequest request, CancellationToken cancellationToken)
    {
        if (request.GenerationId is null)
        {
            if (request.OpportunityId is null or <= 0) return null;
            var opportunity = await _db.Opportunities.AsNoTracking()
                .Include(o => o.OpportunitySkills).ThenInclude(s => s.Skill)
                .FirstOrDefaultAsync(o => o.Id == request.OpportunityId && o.IsActive, cancellationToken);
            if (opportunity is null) return null;

            var professionalContext = await _context.GetForUserAsync(userId, cancellationToken);
            var prompt = ProposalPromptBuilder.BuildQuestionOrProposalPrompt(opportunity, professionalContext, null, request.AdditionalInstructions);
            var providerResult = await _provider.GenerateAsync(new AiProviderRequest(prompt, 10000), cancellationToken);
            if (!providerResult.IsSuccess || string.IsNullOrWhiteSpace(providerResult.Content))
                throw new ProposalProviderException(providerResult.Failure ?? AiProviderFailure.InvalidResponse);

            if (!TryParse(providerResult.Content, out var output))
                throw new ProposalProviderException(AiProviderFailure.InvalidResponse);

            if (output.Mode == "questions")
            {
                if (output.Questions.Count is < 1 or > 5) throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
                if (output.Questions.Any(q => string.IsNullOrWhiteSpace(q.Key) || string.IsNullOrWhiteSpace(q.Question)))
                    throw new ProposalProviderException(AiProviderFailure.InvalidResponse);

                var questions = output.Questions.Select(q => new ProposalQuestion(q.Question, q.Key)).ToList();
                var generation = new ProposalGeneration
                {
                    UserId = userId,
                    OpportunityId = opportunity.Id,
                    AdditionalInstructions = request.AdditionalInstructions,
                    QuestionsJson = JsonSerializer.Serialize(questions),
                    Status = ProposalGenerationStatus.AwaitingAnswers
                };
                _db.ProposalGenerations.Add(generation);
                await _db.SaveChangesAsync(cancellationToken);

                return new ProposalGenerationResponse(generation.Id, generation.Status.ToString(), questions, null, new List<ProposalResponse>());
            }

            if (output.Mode != "proposals") throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
            var proposals = ValidateAndMap(output.Proposals);

            var completedGeneration = new ProposalGeneration
            {
                UserId = userId,
                OpportunityId = opportunity.Id,
                AdditionalInstructions = request.AdditionalInstructions,
                AnswersApproved = false,
                Status = ProposalGenerationStatus.Completed
            };
            _db.ProposalGenerations.Add(completedGeneration);
            await _db.SaveChangesAsync(cancellationToken);

            var proposalRows = await CreateThreeAsync(completedGeneration, userId, opportunity.Id, proposals, false, cancellationToken);
            return new ProposalGenerationResponse(completedGeneration.Id, completedGeneration.Status.ToString(), new List<ProposalQuestion>(), null, proposalRows.ToList());
        }

        var existing = await _db.ProposalGenerations.FirstOrDefaultAsync(g => g.Id == request.GenerationId && g.UserId == userId, cancellationToken);
        if (existing is null || existing.OpportunityId is null) return null;

        if (request.Answers is { Count: > 0 } answers && request.ApproveAnswers is not true)
        {
            if (answers.Count > 5 || answers.Any(a => string.IsNullOrWhiteSpace(a.Key) || string.IsNullOrWhiteSpace(a.Value)))
                return null;

            existing.AnswersJson = JsonSerializer.Serialize(answers);
            existing.AnswersApproved = false;
            existing.Status = ProposalGenerationStatus.AwaitingApproval;
            await _db.SaveChangesAsync(cancellationToken);

            var pending = answers.Select(a => new ProposalQuestion(a.Value, a.Key)).ToList();
            return new ProposalGenerationResponse(existing.Id, existing.Status.ToString(), pending, answers, new List<ProposalResponse>());
        }

        if (request.ApproveAnswers is true)
        {
            if (string.IsNullOrWhiteSpace(existing.AnswersJson)) return null;
            var approvedAnswers = JsonSerializer.Deserialize<Dictionary<string, string>>(existing.AnswersJson);
            if (approvedAnswers is null || approvedAnswers.Count is < 1 or > 5) return null;

            existing.AnswersApproved = true;

            var opportunity = await _db.Opportunities.AsNoTracking()
                .Include(o => o.OpportunitySkills).ThenInclude(s => s.Skill)
                .FirstOrDefaultAsync(o => o.Id == existing.OpportunityId && o.IsActive, cancellationToken);
            if (opportunity is null) return null;

            var professionalContext = await _context.GetForUserAsync(userId, cancellationToken);
            var prompt = ProposalPromptBuilder.BuildQuestionOrProposalPrompt(opportunity, professionalContext, approvedAnswers, existing.AdditionalInstructions);
            var providerResult = await _provider.GenerateAsync(new AiProviderRequest(prompt, 10000), cancellationToken);
            if (!providerResult.IsSuccess || string.IsNullOrWhiteSpace(providerResult.Content))
                throw new ProposalProviderException(providerResult.Failure ?? AiProviderFailure.InvalidResponse);

            if (!TryParse(providerResult.Content, out var output) || output.Mode != "proposals")
                throw new ProposalProviderException(AiProviderFailure.InvalidResponse);

            var proposals = ValidateAndMap(output.Proposals);
            existing.Status = ProposalGenerationStatus.Completed;
            _db.ProposalGenerations.Update(existing);
            await _db.SaveChangesAsync(cancellationToken);

            var proposalRows = await CreateThreeAsync(existing, userId, opportunity.Id, proposals, false, cancellationToken);
            return new ProposalGenerationResponse(existing.Id, existing.Status.ToString(), new List<ProposalQuestion>(), null, proposalRows.ToList());
        }

        return null;
    }

    public async Task<ProposalResponse?> GetAsync(Guid userId, int proposalId, CancellationToken cancellationToken)
    {
        var proposal = await _db.Proposals.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == proposalId && p.UserId == userId, cancellationToken);
        return proposal is null ? null : ToResponse(proposal);
    }

    public async Task<IReadOnlyList<ProposalResponse>> GetVersionsAsync(Guid userId, int proposalId, CancellationToken cancellationToken)
    {
        var source = await _db.Proposals.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == proposalId && p.UserId == userId, cancellationToken);
        if (source is null || source.OpportunityId is null)
            return Array.Empty<ProposalResponse>();

        var rows = await _db.Proposals.AsNoTracking()
            .Where(p => p.UserId == userId && p.OpportunityId == source.OpportunityId && p.Style == source.Style)
            .OrderBy(p => p.Version)
            .ToListAsync(cancellationToken);
        return rows.Select(ToResponse).ToList();
    }

    public async Task<ProposalResponse?> UpdateAsync(Guid userId, int proposalId, UpdateProposalRequest request, CancellationToken cancellationToken)
    {
        var source = await _db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.UserId == userId, cancellationToken);
        if (source is null) return null;
        if (string.IsNullOrWhiteSpace(request.Content)) return null;
        if (request.Content.Length > MaxContentLength) return null;

        var previousStatus = source.Status;
        if (source.OpportunityId is null) return null;
        var nextVersion = await NextVersionAsync(source.OpportunityId.Value, source.Style, cancellationToken);

        source.Status = ProposalStatus.Superseded;
        var edited = new Proposal
        {
            UserId = userId,
            OpportunityId = source.OpportunityId,
            GenerationId = source.GenerationId,
            Style = source.Style,
            Content = request.Content,
            Version = nextVersion,
            IsEdited = true,
            Status = previousStatus == ProposalStatus.Saved ? ProposalStatus.Saved : ProposalStatus.Draft
        };
        _db.Proposals.Add(edited);
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(edited);
    }

    public async Task<IReadOnlyList<ProposalResponse>?> RegenerateAsync(Guid userId, int proposalId, RegenerateProposalRequest request, CancellationToken cancellationToken)
    {
        var source = await _db.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == proposalId && p.UserId == userId, cancellationToken);
        if (source is null || source.OpportunityId is null) return null;

        var opportunity = await _db.Opportunities.AsNoTracking()
            .Include(o => o.OpportunitySkills).ThenInclude(s => s.Skill)
            .FirstOrDefaultAsync(o => o.Id == source.OpportunityId && o.IsActive, cancellationToken);
        if (opportunity is null) return null;

        var professionalContext = await _context.GetForUserAsync(userId, cancellationToken);
        var prompt = ProposalPromptBuilder.BuildQuestionOrProposalPrompt(opportunity, professionalContext, null, request.AdditionalInstructions);
        var providerResult = await _provider.GenerateAsync(new AiProviderRequest(prompt, 10000), cancellationToken);
        if (!providerResult.IsSuccess || string.IsNullOrWhiteSpace(providerResult.Content))
            throw new ProposalProviderException(providerResult.Failure ?? AiProviderFailure.InvalidResponse);

        if (!TryParse(providerResult.Content, out var output) || output.Mode != "proposals")
            throw new ProposalProviderException(AiProviderFailure.InvalidResponse);

        var mapped = ValidateAndMap(output.Proposals);
        var generation = new ProposalGeneration
        {
            UserId = userId,
            OpportunityId = opportunity.Id,
            AdditionalInstructions = request.AdditionalInstructions,
            AnswersApproved = true,
            Status = ProposalGenerationStatus.Completed
        };
        _db.ProposalGenerations.Add(generation);
        await _db.SaveChangesAsync(cancellationToken);

        return await CreateThreeAsync(generation, userId, opportunity.Id, mapped, false, cancellationToken);
    }

    public async Task<ProposalResponse?> SaveAsync(Guid userId, int proposalId, CancellationToken cancellationToken)
    {
        var proposal = await _db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.UserId == userId, cancellationToken);
        if (proposal is null) return null;
        proposal.Status = ProposalStatus.Saved;
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(proposal);
    }

    private async Task<IReadOnlyList<ProposalResponse>> CreateThreeAsync(
        ProposalGeneration generation,
        Guid userId,
        int opportunityId,
        IReadOnlyDictionary<ProposalStyle, string> content,
        bool isEdited,
        CancellationToken cancellationToken)
    {
        var rows = new List<Proposal>();
        foreach (var style in new[] { ProposalStyle.ShortDirect, ProposalStyle.CreativePersuasive, ProposalStyle.DetailedProfessional })
        {
            var version = await NextVersionAsync(opportunityId, style, cancellationToken);
            rows.Add(new Proposal
            {
                UserId = userId,
                OpportunityId = opportunityId,
                GenerationId = generation.Id,
                Style = style,
                Content = content[style],
                Version = version,
                IsEdited = isEdited,
                Status = ProposalStatus.Draft
            });
        }
        _db.Proposals.AddRange(rows);
        await _db.SaveChangesAsync(cancellationToken);
        return rows.Select(ToResponse).ToList();
    }

    private async Task<int> NextVersionAsync(int opportunityId, ProposalStyle style, CancellationToken cancellationToken)
    {
        var max = await _db.Proposals.AsNoTracking()
            .Where(p => p.OpportunityId == opportunityId && p.Style == style)
            .Select(p => (int?)p.Version)
            .MaxAsync(cancellationToken);
        return (max ?? 0) + 1;
    }

    private static bool TryParse(string json, out ProposalProviderOutput output)
    {
        try
        {
            output = JsonSerializer.Deserialize<ProposalProviderOutput>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new ProposalProviderOutput();
            return true;
        }
        catch (JsonException)
        {
            output = new ProposalProviderOutput();
            return false;
        }
    }

    private static IReadOnlyDictionary<ProposalStyle, string> ValidateAndMap(IReadOnlyList<ProposalProviderVariant> variants)
    {
        if (variants.Count != 3) throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
        var result = new Dictionary<ProposalStyle, string>();
        foreach (var variant in variants)
        {
            if (string.IsNullOrWhiteSpace(variant.Content) || variant.Content.Length > MaxContentLength)
                throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
            ProposalStyle? style = variant.Style switch
            {
                "ShortDirect" => ProposalStyle.ShortDirect,
                "CreativePersuasive" => ProposalStyle.CreativePersuasive,
                "DetailedProfessional" => ProposalStyle.DetailedProfessional,
                _ => null
            };
            if (style is null || result.ContainsKey(style.Value))
                throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
            result[style.Value] = variant.Content.Trim();
        }
        if (result.Count != 3) throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
        if (result.Values.Select(v => v.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 3)
            throw new ProposalProviderException(AiProviderFailure.InvalidResponse);
        return result;
    }

    private static ProposalResponse ToResponse(Proposal proposal) => new(
        proposal.Id,
        proposal.OpportunityId,
        proposal.GenerationId,
        proposal.Style.ToString(),
        proposal.Content,
        proposal.Version,
        proposal.IsEdited,
        proposal.Status.ToString(),
        proposal.CreatedAt,
        proposal.UpdatedAt);
}

public sealed class ProposalProviderException : Exception
{
    public AiProviderFailure Failure { get; }

    public ProposalProviderException(AiProviderFailure failure) : base(failure.ToString())
    {
        Failure = failure;
    }
}
