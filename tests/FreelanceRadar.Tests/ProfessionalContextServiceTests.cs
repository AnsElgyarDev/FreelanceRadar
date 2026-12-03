using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Models;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class ProfessionalContextServiceTests
{
    private static async Task<(AppDbContext Db, ProfessionalContextService Service)> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE Users (Id TEXT NOT NULL PRIMARY KEY, Email TEXT NOT NULL, PasswordHash TEXT NOT NULL, Role TEXT NOT NULL, IsEmailVerified INTEGER NOT NULL, AccountStatus TEXT NOT NULL, ProfilePhotoUrl TEXT NULL, LastLoginAt TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE FreelancerProfiles (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, FullName TEXT NOT NULL, Headline TEXT NULL, Bio TEXT NULL, Country TEXT NULL, City TEXT NULL, TimeZone TEXT NULL, PhoneNumber TEXT NULL, AdditionalEmail TEXT NULL, LinkedInUrl TEXT NULL, GitHubUrl TEXT NULL, PortfolioWebsiteUrl TEXT NULL, YearsOfExperience REAL NULL, ExperienceLevel TEXT NULL, Availability TEXT NULL, PreferredWorkType TEXT NULL, PreferredBudgetMin REAL NULL, PreferredBudgetMax REAL NULL, PreferredCurrency TEXT NULL, PreferredBudgetType TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE ProfessionalTracks (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Slug TEXT NOT NULL);
CREATE TABLE UserProfessionalTracks (UserId TEXT NOT NULL, ProfessionalTrackId INTEGER NOT NULL, Level TEXT NOT NULL, CreatedAt TEXT NOT NULL, PRIMARY KEY (UserId, ProfessionalTrackId));
CREATE TABLE Skills (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NormalizedName TEXT NOT NULL, IsActive INTEGER NOT NULL);
CREATE TABLE UserSkills (UserId TEXT NOT NULL, SkillId INTEGER NOT NULL, Level TEXT NULL, YearsOfExperience REAL NULL, PRIMARY KEY (UserId, SkillId));
CREATE TABLE Experiences (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, Title TEXT NOT NULL, Company TEXT NULL, StartDate TEXT NOT NULL, EndDate TEXT NULL, Description TEXT NULL);
CREATE TABLE Portfolios (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, ProjectName TEXT NOT NULL, Description TEXT NULL, Role TEXT NULL, Technologies TEXT NULL, ProjectUrl TEXT NULL, ImageUrl TEXT NULL, CompletedAt TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Educations (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, Institution TEXT NOT NULL, Degree TEXT NOT NULL, FieldOfStudy TEXT NULL, StartDate TEXT NULL, GraduationDate TEXT NULL, Description TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Certifications (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, CertificateName TEXT NOT NULL, IssuingOrganization TEXT NULL, IssueDate TEXT NULL, ExpiryDate TEXT NULL, CredentialId TEXT NULL, CredentialUrl TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE UserLanguages (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, Language TEXT NOT NULL, ProficiencyLevel TEXT NOT NULL);
CREATE TABLE UserPreferences (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, Language TEXT NOT NULL, Theme TEXT NOT NULL, PreferredBudgetType TEXT NOT NULL, NewMatchingOpportunities INTEGER NOT NULL, StrongMatches INTEGER NOT NULL, ApplicationStatusUpdates INTEGER NOT NULL, NewInvitations INTEGER NOT NULL, ImportantPlatformUpdates INTEGER NOT NULL, Reminders INTEGER NOT NULL, UpdatedAt TEXT NOT NULL);
");
        return (db, new ProfessionalContextService(db));
    }

    [Fact]
    public async Task GetForUserAsync_ReturnsOnlyOwnedConfirmedData()
    {
        var (db, service) = await CreateAsync();
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" },
            new User { Id = otherId, Email = "other@test.com", PasswordHash = "x" });
        db.FreelancerProfiles.AddRange(
            new FreelancerProfile { UserId = userId, FullName = "Owner", Headline = "Backend Developer", Bio = "Confirmed bio", PhoneNumber = "999" },
            new FreelancerProfile { UserId = otherId, FullName = "Other", Headline = "Do not return", PhoneNumber = "111" });
        await db.SaveChangesAsync();

        var context = await service.GetForUserAsync(userId, CancellationToken.None);

        Assert.NotNull(context);
        Assert.Equal("Backend Developer", context.Profile?.Headline);
        Assert.DoesNotContain("Other", context.Profile?.Bio);
        Assert.Empty(context.VerifiedAdditionalInfo);
    }

    [Fact]
    public async Task GetForUserAsync_KeepsCurrentExperienceBeforePastExperience()
    {
        var (db, service) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" });
        db.Experiences.AddRange(
            new Experience { UserId = userId, Title = "Past", StartDate = new DateOnly(2020, 1, 1), EndDate = new DateOnly(2021, 1, 1) },
            new Experience { UserId = userId, Title = "Current", StartDate = new DateOnly(2024, 1, 1), EndDate = null });
        await db.SaveChangesAsync();

        var context = await service.GetForUserAsync(userId, CancellationToken.None);

        Assert.NotNull(context);
        Assert.Equal("Current", context.Experience[0].Title);
    }

    [Fact]
    public async Task GetForUserAsync_NoOwnedData_ReturnsNull()
    {
        var (db, service) = await CreateAsync();

        var context = await service.GetForUserAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(context);
    }
}
