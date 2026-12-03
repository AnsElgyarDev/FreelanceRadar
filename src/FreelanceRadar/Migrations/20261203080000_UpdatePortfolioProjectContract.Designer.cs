using System;
using FreelanceRadar.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace FreelanceRadar.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261203080000_UpdatePortfolioProjectContract")]
    partial class UpdatePortfolioProjectContract
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.14")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("FreelanceRadar.Models.Application", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("ApplicationDate")
                        .HasColumnType("datetime2");

                    b.Property<decimal?>("BudgetMaxSnapshot")
                        .HasPrecision(18, 2)
                        .HasColumnType("decimal(18,2)");

                    b.Property<decimal?>("BudgetMinSnapshot")
                        .HasPrecision(18, 2)
                        .HasColumnType("decimal(18,2)");

                    b.Property<string>("BudgetTypeSnapshot")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("CurrencySnapshot")
                        .HasMaxLength(3)
                        .IsUnicode(false)
                        .HasColumnType("char(3)")
                        .IsFixedLength();

                    b.Property<DateTime>("LastStatusUpdateAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Notes")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<int?>("OpportunityId")
                        .HasColumnType("int");

                    b.Property<int?>("PlatformId")
                        .HasColumnType("int");

                    b.Property<string>("ProjectDescriptionSnapshot")
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("ProjectTitleSnapshot")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("nvarchar(300)");

                    b.Property<string>("ProjectUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("SourceType")
                        .IsRequired()
                        .HasMaxLength(40)
                        .HasColumnType("nvarchar(40)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("StatusSource")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("nvarchar(30)");

                    b.Property<string>("SubmittedProposalSnapshot")
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("OpportunityId");

                    b.HasIndex("PlatformId");

                    b.HasIndex("UserId", "ApplicationDate");

                    b.HasIndex("UserId", "Status");

                    b.ToTable("Applications", t =>
                        {
                            t.HasCheckConstraint("CK_Applications_BudgetRange", "[BudgetMinSnapshot] IS NULL OR [BudgetMaxSnapshot] IS NULL OR [BudgetMinSnapshot] <= [BudgetMaxSnapshot]");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.AssistantConversation", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId", "UpdatedAt");

                    b.ToTable("AssistantConversations");
                });

            modelBuilder.Entity("FreelanceRadar.Models.AssistantMessage", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Content")
                        .IsRequired()
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ConversationId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int?>("RelatedOpportunityId")
                        .HasColumnType("int");

                    b.Property<int?>("RelatedProposalId")
                        .HasColumnType("int");

                    b.Property<string>("Role")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("RelatedOpportunityId");

                    b.HasIndex("RelatedProposalId");

                    b.HasIndex("ConversationId", "CreatedAt", "Id");

                    b.ToTable("AssistantMessages");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Category", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Slug")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.HasIndex("Slug")
                        .IsUnique();

                    b.ToTable("Categories");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Name = "Web Development",
                            Slug = "web-development"
                        },
                        new
                        {
                            Id = 2,
                            Name = "Mobile Development",
                            Slug = "mobile-development"
                        },
                        new
                        {
                            Id = 3,
                            Name = "Backend / API",
                            Slug = "backend-api"
                        },
                        new
                        {
                            Id = 4,
                            Name = "Data & AI",
                            Slug = "data-ai"
                        },
                        new
                        {
                            Id = 5,
                            Name = "UI/UX & Design",
                            Slug = "ui-ux-design"
                        },
                        new
                        {
                            Id = 6,
                            Name = "DevOps & Cloud",
                            Slug = "devops-cloud"
                        },
                        new
                        {
                            Id = 7,
                            Name = "Writing & Translation",
                            Slug = "writing-translation"
                        },
                        new
                        {
                            Id = 8,
                            Name = "Marketing & SEO",
                            Slug = "marketing-seo"
                        },
                        new
                        {
                            Id = 9,
                            Name = "Other",
                            Slug = "other"
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Certification", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("CertificateName")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("CredentialId")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("CredentialUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<DateOnly?>("ExpiryDate")
                        .HasColumnType("date");

                    b.Property<DateOnly?>("IssueDate")
                        .HasColumnType("date");

                    b.Property<string>("IssuingOrganization")
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.ToTable("Certifications", t =>
                        {
                            t.HasCheckConstraint("CK_Certifications_DateRange", "[IssueDate] IS NULL OR [ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Client", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Currency")
                        .HasMaxLength(3)
                        .IsUnicode(false)
                        .HasColumnType("char(3)")
                        .IsFixedLength();

                    b.Property<string>("DisplayName")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<string>("ExternalClientId")
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<decimal?>("HiringRate")
                        .HasPrecision(5, 2)
                        .HasColumnType("decimal(5,2)");

                    b.Property<bool?>("PaymentVerified")
                        .HasColumnType("bit");

                    b.Property<int?>("PlatformId")
                        .HasColumnType("int");

                    b.Property<string>("ProfileUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<decimal?>("Rating")
                        .HasPrecision(3, 2)
                        .HasColumnType("decimal(3,2)");

                    b.Property<int?>("TotalProjectsHired")
                        .HasColumnType("int");

                    b.Property<int?>("TotalProjectsPosted")
                        .HasColumnType("int");

                    b.Property<int?>("TotalReviews")
                        .HasColumnType("int");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("PlatformId", "ExternalClientId")
                        .IsUnique()
                        .HasFilter("[PlatformId] IS NOT NULL AND [ExternalClientId] IS NOT NULL");

                    b.ToTable("Clients", t =>
                        {
                            t.HasCheckConstraint("CK_Clients_HiringRate", "[HiringRate] IS NULL OR ([HiringRate] >= 0 AND [HiringRate] <= 100)");

                            t.HasCheckConstraint("CK_Clients_Rating", "[Rating] IS NULL OR ([Rating] >= 0 AND [Rating] <= 5)");
                        });

                    b.HasData(
                        new
                        {
                            Id = 1,
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            DisplayName = "Northwind Demo",
                            ExternalClientId = "demo-client-1",
                            PlatformId = 1,
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 2,
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            DisplayName = "Contoso Sample",
                            ExternalClientId = "demo-client-2",
                            PlatformId = 2,
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 3,
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            DisplayName = "Dar Alamal Demo",
                            ExternalClientId = "demo-client-3",
                            PlatformId = 3,
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 4,
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            DisplayName = "Future Labs Demo",
                            ExternalClientId = "demo-client-4",
                            PlatformId = 4,
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 5,
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            DisplayName = "Khamsat Demo",
                            ExternalClientId = "demo-client-5",
                            PlatformId = 5,
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.CvAnalysis", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime?>("CompletedAt")
                        .HasColumnType("datetime2");

                    b.Property<DateTime?>("ConfirmedAt")
                        .HasColumnType("datetime2");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int>("CvFileId")
                        .HasColumnType("int");

                    b.Property<string>("ErrorMessage")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<string>("ExtractedDataJson")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CvFileId")
                        .IsUnique();

                    b.ToTable("CvAnalyses");
                });

            modelBuilder.Entity("FreelanceRadar.Models.CvFile", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("ContentType")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("OriginalFileName")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("nvarchar(255)");

                    b.Property<long>("SizeBytes")
                        .HasColumnType("bigint");

                    b.Property<string>("StoragePath")
                        .IsRequired()
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.ToTable("CvFiles", t =>
                        {
                            t.HasCheckConstraint("CK_CvFiles_Size", "[SizeBytes] > 0");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Education", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Degree")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<string>("FieldOfStudy")
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<DateOnly?>("GraduationDate")
                        .HasColumnType("date");

                    b.Property<string>("Institution")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateOnly?>("StartDate")
                        .HasColumnType("date");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.ToTable("Educations", t =>
                        {
                            t.HasCheckConstraint("CK_Educations_DateRange", "[StartDate] IS NULL OR [GraduationDate] IS NULL OR [GraduationDate] >= [StartDate]");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.EmailVerificationToken", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<DateTime>("ExpiresAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("TokenHash")
                        .IsRequired()
                        .HasMaxLength(128)
                        .HasColumnType("nvarchar(128)");

                    b.Property<DateTime?>("UsedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("TokenHash")
                        .IsUnique();

                    b.HasIndex("UserId");

                    b.ToTable("EmailVerificationTokens");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Experience", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Company")
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<DateOnly?>("EndDate")
                        .HasColumnType("date");

                    b.Property<DateOnly>("StartDate")
                        .HasColumnType("date");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.ToTable("Experiences", t =>
                        {
                            t.HasCheckConstraint("CK_Experiences_DateRange", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.FreelancerProfile", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("AdditionalEmail")
                        .HasMaxLength(256)
                        .HasColumnType("nvarchar(256)");

                    b.Property<string>("Availability")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Bio")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<string>("City")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Country")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("ExperienceLevel")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("GitHubUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("Headline")
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<string>("LinkedInUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("PhoneNumber")
                        .HasMaxLength(30)
                        .HasColumnType("nvarchar(30)");

                    b.Property<string>("PortfolioWebsiteUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<decimal?>("PreferredBudgetMax")
                        .HasPrecision(18, 2)
                        .HasColumnType("decimal(18,2)");

                    b.Property<decimal?>("PreferredBudgetMin")
                        .HasPrecision(18, 2)
                        .HasColumnType("decimal(18,2)");

                    b.Property<string>("PreferredBudgetType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("PreferredCurrency")
                        .HasMaxLength(3)
                        .IsUnicode(false)
                        .HasColumnType("char(3)")
                        .IsFixedLength();

                    b.Property<string>("PreferredWorkType")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("TimeZone")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<decimal?>("YearsOfExperience")
                        .HasPrecision(3, 1)
                        .HasColumnType("decimal(3,1)");

                    b.HasKey("Id");

                    b.HasIndex("UserId")
                        .IsUnique();

                    b.ToTable("FreelancerProfiles", t =>
                        {
                            t.HasCheckConstraint("CK_FreelancerProfiles_BudgetRange", "[PreferredBudgetMin] IS NULL OR [PreferredBudgetMax] IS NULL OR [PreferredBudgetMin] <= [PreferredBudgetMax]");

                            t.HasCheckConstraint("CK_FreelancerProfiles_Years", "[YearsOfExperience] IS NULL OR ([YearsOfExperience] >= 0 AND [YearsOfExperience] <= 60)");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.MatchResult", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("AnalysisJson")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("CalculatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int>("OpportunityId")
                        .HasColumnType("int");

                    b.Property<int>("Score")
                        .HasColumnType("int");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("OpportunityId");

                    b.HasIndex("UserId", "OpportunityId")
                        .IsUnique();

                    b.HasIndex("UserId", "Score");

                    b.ToTable("MatchResults", t =>
                        {
                            t.HasCheckConstraint("CK_MatchResults_Score", "[Score] >= 0 AND [Score] <= 100");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Opportunity", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<decimal?>("BudgetMax")
                        .HasPrecision(18, 2)
                        .HasColumnType("decimal(18,2)");

                    b.Property<decimal?>("BudgetMin")
                        .HasPrecision(18, 2)
                        .HasColumnType("decimal(18,2)");

                    b.Property<string>("BudgetType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<int?>("CategoryId")
                        .HasColumnType("int");

                    b.Property<int?>("ClientId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CollectedAt")
                        .HasColumnType("datetime2");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Currency")
                        .HasMaxLength(3)
                        .IsUnicode(false)
                        .HasColumnType("char(3)")
                        .IsFixedLength();

                    b.Property<string>("DataStatus")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("ExperienceLevel")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("ExternalOpportunityId")
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("bit");

                    b.Property<DateTime>("LastUpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int?>("PlatformId")
                        .HasColumnType("int");

                    b.Property<string>("ProjectUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<DateTime?>("PublishedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("SourceType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("nvarchar(300)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CategoryId");

                    b.HasIndex("ClientId");

                    b.HasIndex("IsActive");

                    b.HasIndex("PublishedAt");

                    b.HasIndex("PlatformId", "ExternalOpportunityId")
                        .IsUnique()
                        .HasFilter("[PlatformId] IS NOT NULL AND [ExternalOpportunityId] IS NOT NULL");

                    b.ToTable("Opportunities", t =>
                        {
                            t.HasCheckConstraint("CK_Opportunities_BudgetRange", "[BudgetMin] IS NULL OR [BudgetMax] IS NULL OR [BudgetMin] <= [BudgetMax]");
                        });

                    b.HasData(
                        new
                        {
                            Id = 1,
                            BudgetMax = 1200m,
                            BudgetMin = 600m,
                            BudgetType = "Fixed",
                            CategoryId = 3,
                            ClientId = 1,
                            CollectedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            Currency = "USD",
                            DataStatus = "Available",
                            Description = "Demo project: Build ASP.NET Core API. This synthetic listing is for P1 UI and backend testing.",
                            ExperienceLevel = "Mid",
                            ExternalOpportunityId = "demo-opportunity-1",
                            IsActive = true,
                            LastUpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            PlatformId = 1,
                            PublishedAt = new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Utc),
                            SourceType = "Demo",
                            Title = "Build ASP.NET Core API",
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 2,
                            BudgetMax = 45m,
                            BudgetMin = 25m,
                            BudgetType = "Hourly",
                            CategoryId = 1,
                            ClientId = 2,
                            CollectedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            Currency = "USD",
                            DataStatus = "Available",
                            Description = "Demo project: React Dashboard Redesign. This synthetic listing is for P1 UI and backend testing.",
                            ExperienceLevel = "Senior",
                            ExternalOpportunityId = "demo-opportunity-2",
                            IsActive = true,
                            LastUpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            PlatformId = 2,
                            PublishedAt = new DateTime(2026, 11, 21, 12, 0, 0, 0, DateTimeKind.Utc),
                            SourceType = "Demo",
                            Title = "React Dashboard Redesign",
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 3,
                            BudgetMax = 900m,
                            BudgetMin = 400m,
                            BudgetType = "Fixed",
                            CategoryId = 1,
                            ClientId = 3,
                            CollectedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            Currency = "USD",
                            DataStatus = "Available",
                            Description = "Demo project: WordPress Business Website. This synthetic listing is for P1 UI and backend testing.",
                            ExperienceLevel = "Junior",
                            ExternalOpportunityId = "demo-opportunity-3",
                            IsActive = true,
                            LastUpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            PlatformId = 3,
                            PublishedAt = new DateTime(2026, 11, 22, 12, 0, 0, 0, DateTimeKind.Utc),
                            SourceType = "Demo",
                            Title = "WordPress Business Website",
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 4,
                            BudgetMax = 700m,
                            BudgetMin = 350m,
                            BudgetType = "Fixed",
                            CategoryId = 4,
                            ClientId = 4,
                            CollectedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            Currency = "USD",
                            DataStatus = "Available",
                            Description = "Demo project: Python Data Analysis Report. This synthetic listing is for P1 UI and backend testing.",
                            ExperienceLevel = "Mid",
                            ExternalOpportunityId = "demo-opportunity-4",
                            IsActive = true,
                            LastUpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            PlatformId = 4,
                            PublishedAt = new DateTime(2026, 11, 23, 12, 0, 0, 0, DateTimeKind.Utc),
                            SourceType = "Demo",
                            Title = "Python Data Analysis Report",
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 5,
                            BudgetMax = 550m,
                            BudgetMin = 250m,
                            BudgetType = "Fixed",
                            CategoryId = 5,
                            ClientId = 5,
                            CollectedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            Currency = "USD",
                            DataStatus = "Available",
                            Description = "Demo project: UI/UX Landing Page Concept. This synthetic listing is for P1 UI and backend testing.",
                            ExperienceLevel = "Mid",
                            ExternalOpportunityId = "demo-opportunity-5",
                            IsActive = true,
                            LastUpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            PlatformId = 5,
                            PublishedAt = new DateTime(2026, 11, 24, 12, 0, 0, 0, DateTimeKind.Utc),
                            SourceType = "Demo",
                            Title = "UI/UX Landing Page Concept",
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = 6,
                            BudgetMax = 60m,
                            BudgetMin = 30m,
                            BudgetType = "Hourly",
                            CategoryId = 6,
                            ClientId = 2,
                            CollectedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            CreatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            Currency = "USD",
                            DataStatus = "Available",
                            Description = "Demo project: Azure Deployment Automation. This synthetic listing is for P1 UI and backend testing.",
                            ExperienceLevel = "Senior",
                            ExternalOpportunityId = "demo-opportunity-6",
                            IsActive = true,
                            LastUpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            PlatformId = 2,
                            PublishedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc),
                            SourceType = "Demo",
                            Title = "Azure Deployment Automation",
                            UpdatedAt = new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc)
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.OpportunitySkill", b =>
                {
                    b.Property<int>("OpportunityId")
                        .HasColumnType("int");

                    b.Property<int>("SkillId")
                        .HasColumnType("int");

                    b.Property<bool>("IsRequired")
                        .HasColumnType("bit");

                    b.Property<string>("MinimumLevel")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.HasKey("OpportunityId", "SkillId");

                    b.HasIndex("SkillId");

                    b.ToTable("OpportunitySkills");

                    b.HasData(
                        new
                        {
                            OpportunityId = 1,
                            SkillId = 3,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 1,
                            SkillId = 5,
                            IsRequired = true,
                            MinimumLevel = "Intermediate"
                        },
                        new
                        {
                            OpportunityId = 2,
                            SkillId = 7,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 2,
                            SkillId = 8,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 3,
                            SkillId = 27,
                            IsRequired = true,
                            MinimumLevel = "Intermediate"
                        },
                        new
                        {
                            OpportunityId = 4,
                            SkillId = 12,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 4,
                            SkillId = 35,
                            IsRequired = true,
                            MinimumLevel = "Intermediate"
                        },
                        new
                        {
                            OpportunityId = 5,
                            SkillId = 25,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 5,
                            SkillId = 26,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 6,
                            SkillId = 28,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        },
                        new
                        {
                            OpportunityId = 6,
                            SkillId = 29,
                            IsRequired = true,
                            MinimumLevel = "Advanced"
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.PasswordResetToken", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<DateTime>("ExpiresAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("TokenHash")
                        .IsRequired()
                        .HasMaxLength(128)
                        .HasColumnType("nvarchar(128)");

                    b.Property<DateTime?>("UsedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("TokenHash")
                        .IsUnique();

                    b.HasIndex("UserId");

                    b.ToTable("PasswordResetTokens");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Platform", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<string>("DisplayName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("IntegrationStatus")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("nvarchar(30)");

                    b.Property<bool>("IsEnabled")
                        .HasColumnType("bit");

                    b.Property<bool>("IsOfficialIntegrationAvailable")
                        .HasColumnType("bit");

                    b.Property<string>("LogoUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Slug")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.HasIndex("Slug")
                        .IsUnique();

                    b.ToTable("Platforms");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            DisplayName = "Freelancer.com",
                            IntegrationStatus = "Unsupported",
                            IsEnabled = true,
                            IsOfficialIntegrationAvailable = false,
                            Name = "Freelancer",
                            Slug = "freelancer"
                        },
                        new
                        {
                            Id = 2,
                            DisplayName = "Upwork",
                            IntegrationStatus = "Unsupported",
                            IsEnabled = true,
                            IsOfficialIntegrationAvailable = false,
                            Name = "Upwork",
                            Slug = "upwork"
                        },
                        new
                        {
                            Id = 3,
                            DisplayName = "Mostaql",
                            IntegrationStatus = "Unsupported",
                            IsEnabled = true,
                            IsOfficialIntegrationAvailable = false,
                            Name = "Mostaql",
                            Slug = "mostaql"
                        },
                        new
                        {
                            Id = 4,
                            DisplayName = "Nafezly",
                            IntegrationStatus = "Unsupported",
                            IsEnabled = true,
                            IsOfficialIntegrationAvailable = false,
                            Name = "Nafezly",
                            Slug = "nafezly"
                        },
                        new
                        {
                            Id = 5,
                            Description = "Predefined services and project marketplace.",
                            DisplayName = "Khamsat",
                            IntegrationStatus = "Unsupported",
                            IsEnabled = true,
                            IsOfficialIntegrationAvailable = false,
                            Name = "Khamsat",
                            Slug = "khamsat"
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Portfolio", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateOnly?>("CompletedAt")
                        .HasColumnType("date");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<string>("ImageUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("ProjectName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<string>("ProjectUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("Role")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Technologies")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.ToTable("Portfolios");
                });

            modelBuilder.Entity("FreelanceRadar.Models.ProfessionalTrack", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Slug")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.HasIndex("Slug")
                        .IsUnique();

                    b.ToTable("ProfessionalTracks");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Name = "Backend Developer",
                            Slug = "backend-developer"
                        },
                        new
                        {
                            Id = 2,
                            Name = "Frontend Developer",
                            Slug = "frontend-developer"
                        },
                        new
                        {
                            Id = 3,
                            Name = "Full-Stack Developer",
                            Slug = "full-stack-developer"
                        },
                        new
                        {
                            Id = 4,
                            Name = "Mobile Developer",
                            Slug = "mobile-developer"
                        },
                        new
                        {
                            Id = 5,
                            Name = "Data & AI Engineer",
                            Slug = "data-ai-engineer"
                        },
                        new
                        {
                            Id = 6,
                            Name = "UI/UX Designer",
                            Slug = "ui-ux-designer"
                        },
                        new
                        {
                            Id = 7,
                            Name = "DevOps & Cloud Engineer",
                            Slug = "devops-cloud-engineer"
                        },
                        new
                        {
                            Id = 8,
                            Name = "Writer & Translator",
                            Slug = "writer-translator"
                        },
                        new
                        {
                            Id = 9,
                            Name = "Digital Marketer",
                            Slug = "digital-marketer"
                        },
                        new
                        {
                            Id = 10,
                            Name = "Other",
                            Slug = "other"
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Proposal", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Content")
                        .IsRequired()
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int>("GenerationId")
                        .HasColumnType("int");

                    b.Property<bool>("IsEdited")
                        .HasColumnType("bit");

                    b.Property<int?>("OpportunityId")
                        .HasColumnType("int");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Style")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("nvarchar(30)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<int>("Version")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("GenerationId");

                    b.HasIndex("OpportunityId", "Style", "Version")
                        .IsUnique()
                        .HasFilter("[OpportunityId] IS NOT NULL");

                    b.HasIndex("UserId", "OpportunityId", "Style", "Version");

                    b.ToTable("Proposals");
                });

            modelBuilder.Entity("FreelanceRadar.Models.ProposalGeneration", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("AdditionalInstructions")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<bool>("AnswersApproved")
                        .HasColumnType("bit");

                    b.Property<string>("AnswersJson")
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int?>("OpportunityId")
                        .HasColumnType("int");

                    b.Property<string>("QuestionsJson")
                        .HasMaxLength(10000)
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("OpportunityId");

                    b.HasIndex("UserId", "OpportunityId", "CreatedAt");

                    b.ToTable("ProposalGenerations");
                });

            modelBuilder.Entity("FreelanceRadar.Models.RefreshToken", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("CreatedByIp")
                        .HasMaxLength(45)
                        .HasColumnType("nvarchar(45)");

                    b.Property<DateTime>("ExpiresAt")
                        .HasColumnType("datetime2");

                    b.Property<int?>("ReplacedByTokenId")
                        .HasColumnType("int");

                    b.Property<DateTime?>("RevokedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("TokenHash")
                        .IsRequired()
                        .HasMaxLength(128)
                        .HasColumnType("nvarchar(128)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("ReplacedByTokenId");

                    b.HasIndex("TokenHash")
                        .IsUnique();

                    b.HasIndex("UserId");

                    b.ToTable("RefreshTokens");
                });

            modelBuilder.Entity("FreelanceRadar.Models.SavedOpportunity", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("OpportunityId")
                        .HasColumnType("int");

                    b.Property<DateTime>("SavedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("OpportunityId");

                    b.HasIndex("SavedAt");

                    b.HasIndex("UserId", "OpportunityId")
                        .IsUnique();

                    b.ToTable("SavedOpportunities");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Skill", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<bool>("IsActive")
                        .HasColumnType("bit");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("NormalizedName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("Id");

                    b.HasIndex("NormalizedName")
                        .IsUnique();

                    b.ToTable("Skills");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            IsActive = true,
                            Name = "C#",
                            NormalizedName = "c#"
                        },
                        new
                        {
                            Id = 2,
                            IsActive = true,
                            Name = ".NET",
                            NormalizedName = ".net"
                        },
                        new
                        {
                            Id = 3,
                            IsActive = true,
                            Name = "ASP.NET Core",
                            NormalizedName = "asp.net core"
                        },
                        new
                        {
                            Id = 4,
                            IsActive = true,
                            Name = "Entity Framework",
                            NormalizedName = "entity framework"
                        },
                        new
                        {
                            Id = 5,
                            IsActive = true,
                            Name = "SQL Server",
                            NormalizedName = "sql server"
                        },
                        new
                        {
                            Id = 6,
                            IsActive = true,
                            Name = "JavaScript",
                            NormalizedName = "javascript"
                        },
                        new
                        {
                            Id = 7,
                            IsActive = true,
                            Name = "TypeScript",
                            NormalizedName = "typescript"
                        },
                        new
                        {
                            Id = 8,
                            IsActive = true,
                            Name = "React",
                            NormalizedName = "react"
                        },
                        new
                        {
                            Id = 9,
                            IsActive = true,
                            Name = "Angular",
                            NormalizedName = "angular"
                        },
                        new
                        {
                            Id = 10,
                            IsActive = true,
                            Name = "Vue.js",
                            NormalizedName = "vue.js"
                        },
                        new
                        {
                            Id = 11,
                            IsActive = true,
                            Name = "Node.js",
                            NormalizedName = "node.js"
                        },
                        new
                        {
                            Id = 12,
                            IsActive = true,
                            Name = "Python",
                            NormalizedName = "python"
                        },
                        new
                        {
                            Id = 13,
                            IsActive = true,
                            Name = "Django",
                            NormalizedName = "django"
                        },
                        new
                        {
                            Id = 14,
                            IsActive = true,
                            Name = "Java",
                            NormalizedName = "java"
                        },
                        new
                        {
                            Id = 15,
                            IsActive = true,
                            Name = "Spring Boot",
                            NormalizedName = "spring boot"
                        },
                        new
                        {
                            Id = 16,
                            IsActive = true,
                            Name = "PHP",
                            NormalizedName = "php"
                        },
                        new
                        {
                            Id = 17,
                            IsActive = true,
                            Name = "Laravel",
                            NormalizedName = "laravel"
                        },
                        new
                        {
                            Id = 18,
                            IsActive = true,
                            Name = "Flutter",
                            NormalizedName = "flutter"
                        },
                        new
                        {
                            Id = 19,
                            IsActive = true,
                            Name = "Dart",
                            NormalizedName = "dart"
                        },
                        new
                        {
                            Id = 20,
                            IsActive = true,
                            Name = "React Native",
                            NormalizedName = "react native"
                        },
                        new
                        {
                            Id = 21,
                            IsActive = true,
                            Name = "Kotlin",
                            NormalizedName = "kotlin"
                        },
                        new
                        {
                            Id = 22,
                            IsActive = true,
                            Name = "Swift",
                            NormalizedName = "swift"
                        },
                        new
                        {
                            Id = 23,
                            IsActive = true,
                            Name = "HTML/CSS",
                            NormalizedName = "html/css"
                        },
                        new
                        {
                            Id = 24,
                            IsActive = true,
                            Name = "Tailwind CSS",
                            NormalizedName = "tailwind css"
                        },
                        new
                        {
                            Id = 25,
                            IsActive = true,
                            Name = "Figma",
                            NormalizedName = "figma"
                        },
                        new
                        {
                            Id = 26,
                            IsActive = true,
                            Name = "UI/UX Design",
                            NormalizedName = "ui/ux design"
                        },
                        new
                        {
                            Id = 27,
                            IsActive = true,
                            Name = "WordPress",
                            NormalizedName = "wordpress"
                        },
                        new
                        {
                            Id = 28,
                            IsActive = true,
                            Name = "Docker",
                            NormalizedName = "docker"
                        },
                        new
                        {
                            Id = 29,
                            IsActive = true,
                            Name = "Azure",
                            NormalizedName = "azure"
                        },
                        new
                        {
                            Id = 30,
                            IsActive = true,
                            Name = "AWS",
                            NormalizedName = "aws"
                        },
                        new
                        {
                            Id = 31,
                            IsActive = true,
                            Name = "Git",
                            NormalizedName = "git"
                        },
                        new
                        {
                            Id = 32,
                            IsActive = true,
                            Name = "REST APIs",
                            NormalizedName = "rest apis"
                        },
                        new
                        {
                            Id = 33,
                            IsActive = true,
                            Name = "GraphQL",
                            NormalizedName = "graphql"
                        },
                        new
                        {
                            Id = 34,
                            IsActive = true,
                            Name = "Machine Learning",
                            NormalizedName = "machine learning"
                        },
                        new
                        {
                            Id = 35,
                            IsActive = true,
                            Name = "Data Analysis",
                            NormalizedName = "data analysis"
                        },
                        new
                        {
                            Id = 36,
                            IsActive = true,
                            Name = "SEO",
                            NormalizedName = "seo"
                        },
                        new
                        {
                            Id = 37,
                            IsActive = true,
                            Name = "Content Writing",
                            NormalizedName = "content writing"
                        },
                        new
                        {
                            Id = 38,
                            IsActive = true,
                            Name = "Translation",
                            NormalizedName = "translation"
                        },
                        new
                        {
                            Id = 39,
                            IsActive = true,
                            Name = "Graphic Design",
                            NormalizedName = "graphic design"
                        },
                        new
                        {
                            Id = 40,
                            IsActive = true,
                            Name = "Video Editing",
                            NormalizedName = "video editing"
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.SkillCategory", b =>
                {
                    b.Property<int>("SkillId")
                        .HasColumnType("int");

                    b.Property<int>("CategoryId")
                        .HasColumnType("int");

                    b.HasKey("SkillId", "CategoryId");

                    b.HasIndex("CategoryId");

                    b.ToTable("SkillCategory");

                    b.HasData(
                        new
                        {
                            SkillId = 1,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 2,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 3,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 3,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 4,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 5,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 5,
                            CategoryId = 4
                        },
                        new
                        {
                            SkillId = 6,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 7,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 8,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 9,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 10,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 11,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 11,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 12,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 12,
                            CategoryId = 4
                        },
                        new
                        {
                            SkillId = 13,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 13,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 14,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 14,
                            CategoryId = 2
                        },
                        new
                        {
                            SkillId = 15,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 16,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 16,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 17,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 17,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 18,
                            CategoryId = 2
                        },
                        new
                        {
                            SkillId = 19,
                            CategoryId = 2
                        },
                        new
                        {
                            SkillId = 20,
                            CategoryId = 2
                        },
                        new
                        {
                            SkillId = 21,
                            CategoryId = 2
                        },
                        new
                        {
                            SkillId = 21,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 22,
                            CategoryId = 2
                        },
                        new
                        {
                            SkillId = 23,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 24,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 25,
                            CategoryId = 5
                        },
                        new
                        {
                            SkillId = 26,
                            CategoryId = 5
                        },
                        new
                        {
                            SkillId = 27,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 28,
                            CategoryId = 6
                        },
                        new
                        {
                            SkillId = 29,
                            CategoryId = 6
                        },
                        new
                        {
                            SkillId = 30,
                            CategoryId = 6
                        },
                        new
                        {
                            SkillId = 31,
                            CategoryId = 6
                        },
                        new
                        {
                            SkillId = 32,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 32,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 33,
                            CategoryId = 3
                        },
                        new
                        {
                            SkillId = 33,
                            CategoryId = 1
                        },
                        new
                        {
                            SkillId = 34,
                            CategoryId = 4
                        },
                        new
                        {
                            SkillId = 35,
                            CategoryId = 4
                        },
                        new
                        {
                            SkillId = 36,
                            CategoryId = 8
                        },
                        new
                        {
                            SkillId = 37,
                            CategoryId = 7
                        },
                        new
                        {
                            SkillId = 37,
                            CategoryId = 8
                        },
                        new
                        {
                            SkillId = 38,
                            CategoryId = 7
                        },
                        new
                        {
                            SkillId = 39,
                            CategoryId = 5
                        },
                        new
                        {
                            SkillId = 40,
                            CategoryId = 9
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.User", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("AccountStatus")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasMaxLength(256)
                        .HasColumnType("nvarchar(256)");

                    b.Property<bool>("IsEmailVerified")
                        .HasColumnType("bit");

                    b.Property<DateTime?>("LastLoginAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("ProfilePhotoUrl")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("Role")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.ToTable("Users");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserCategory", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<int>("CategoryId")
                        .HasColumnType("int");

                    b.HasKey("UserId", "CategoryId");

                    b.HasIndex("CategoryId");

                    b.ToTable("UserCategories");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserLanguage", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Language")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("ProficiencyLevel")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId", "Language")
                        .IsUnique();

                    b.ToTable("UserLanguages");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserPlatformConnection", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("ConnectionMethod")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("nvarchar(30)");

                    b.Property<string>("ConnectionStatus")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("nvarchar(30)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("ExternalAccountReference")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("LastError")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<DateTime?>("LastSyncAt")
                        .HasColumnType("datetime2");

                    b.Property<int>("PlatformId")
                        .HasColumnType("int");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("PlatformId");

                    b.HasIndex("UserId", "PlatformId")
                        .IsUnique();

                    b.ToTable("UserPlatformConnections");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserPreference", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<bool>("ApplicationStatusUpdates")
                        .HasColumnType("bit");

                    b.Property<bool>("ImportantPlatformUpdates")
                        .HasColumnType("bit");

                    b.Property<string>("Language")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<bool>("NewInvitations")
                        .HasColumnType("bit");

                    b.Property<bool>("NewMatchingOpportunities")
                        .HasColumnType("bit");

                    b.Property<string>("PreferredBudgetType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<bool>("Reminders")
                        .HasColumnType("bit");

                    b.Property<bool>("StrongMatches")
                        .HasColumnType("bit");

                    b.Property<string>("Theme")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Id");

                    b.HasIndex("UserId")
                        .IsUnique();

                    b.ToTable("UserPreferences");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserProfessionalTrack", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<int>("ProfessionalTrackId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Level")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.HasKey("UserId", "ProfessionalTrackId");

                    b.HasIndex("ProfessionalTrackId");

                    b.ToTable("UserProfessionalTracks");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserSkill", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<int>("SkillId")
                        .HasColumnType("int");

                    b.Property<string>("Level")
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<decimal?>("YearsOfExperience")
                        .HasPrecision(3, 1)
                        .HasColumnType("decimal(3,1)");

                    b.HasKey("UserId", "SkillId");

                    b.HasIndex("SkillId");

                    b.ToTable("UserSkills", t =>
                        {
                            t.HasCheckConstraint("CK_UserSkills_Years", "[YearsOfExperience] IS NULL OR ([YearsOfExperience] >= 0 AND [YearsOfExperience] <= 60)");
                        });
                });

            modelBuilder.Entity("FreelanceRadar.Models.Application", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Opportunity", "Opportunity")
                        .WithMany()
                        .HasForeignKey("OpportunityId")
                        .OnDelete(DeleteBehavior.SetNull);

                    b.HasOne("FreelanceRadar.Models.Platform", "Platform")
                        .WithMany()
                        .HasForeignKey("PlatformId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("Applications")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Opportunity");

                    b.Navigation("Platform");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.AssistantConversation", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.AssistantMessage", b =>
                {
                    b.HasOne("FreelanceRadar.Models.AssistantConversation", "Conversation")
                        .WithMany()
                        .HasForeignKey("ConversationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.Opportunity", "RelatedOpportunity")
                        .WithMany()
                        .HasForeignKey("RelatedOpportunityId")
                        .OnDelete(DeleteBehavior.SetNull);

                    b.HasOne("FreelanceRadar.Models.Proposal", "RelatedProposal")
                        .WithMany()
                        .HasForeignKey("RelatedProposalId")
                        .OnDelete(DeleteBehavior.NoAction);

                    b.Navigation("Conversation");

                    b.Navigation("RelatedOpportunity");

                    b.Navigation("RelatedProposal");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Certification", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("Certifications")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Client", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Platform", "Platform")
                        .WithMany()
                        .HasForeignKey("PlatformId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.Navigation("Platform");
                });

            modelBuilder.Entity("FreelanceRadar.Models.CvAnalysis", b =>
                {
                    b.HasOne("FreelanceRadar.Models.CvFile", "CvFile")
                        .WithOne("Analysis")
                        .HasForeignKey("FreelanceRadar.Models.CvAnalysis", "CvFileId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("CvFile");
                });

            modelBuilder.Entity("FreelanceRadar.Models.CvFile", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("CvFiles")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Education", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("Educations")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.EmailVerificationToken", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("EmailVerificationTokens")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Experience", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("Experiences")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.FreelancerProfile", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithOne("Profile")
                        .HasForeignKey("FreelanceRadar.Models.FreelancerProfile", "UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.MatchResult", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Opportunity", null)
                        .WithMany()
                        .HasForeignKey("OpportunityId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.User", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("FreelanceRadar.Models.Opportunity", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Category", "Category")
                        .WithMany()
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("FreelanceRadar.Models.Client", "Client")
                        .WithMany("Opportunities")
                        .HasForeignKey("ClientId")
                        .OnDelete(DeleteBehavior.SetNull);

                    b.HasOne("FreelanceRadar.Models.Platform", "Platform")
                        .WithMany()
                        .HasForeignKey("PlatformId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.Navigation("Category");

                    b.Navigation("Client");

                    b.Navigation("Platform");
                });

            modelBuilder.Entity("FreelanceRadar.Models.OpportunitySkill", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Opportunity", "Opportunity")
                        .WithMany("OpportunitySkills")
                        .HasForeignKey("OpportunityId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.Skill", "Skill")
                        .WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Opportunity");

                    b.Navigation("Skill");
                });

            modelBuilder.Entity("FreelanceRadar.Models.PasswordResetToken", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("PasswordResetTokens")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Portfolio", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("Portfolios")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Proposal", b =>
                {
                    b.HasOne("FreelanceRadar.Models.ProposalGeneration", "Generation")
                        .WithMany()
                        .HasForeignKey("GenerationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.Opportunity", "Opportunity")
                        .WithMany()
                        .HasForeignKey("OpportunityId")
                        .OnDelete(DeleteBehavior.SetNull);

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.Navigation("Generation");

                    b.Navigation("Opportunity");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.ProposalGeneration", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Opportunity", "Opportunity")
                        .WithMany()
                        .HasForeignKey("OpportunityId")
                        .OnDelete(DeleteBehavior.SetNull);

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Opportunity");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.RefreshToken", b =>
                {
                    b.HasOne("FreelanceRadar.Models.RefreshToken", "ReplacedByToken")
                        .WithMany()
                        .HasForeignKey("ReplacedByTokenId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("RefreshTokens")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("ReplacedByToken");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.SavedOpportunity", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Opportunity", "Opportunity")
                        .WithMany("SavedByUsers")
                        .HasForeignKey("OpportunityId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("SavedOpportunities")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Opportunity");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.SkillCategory", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Category", "Category")
                        .WithMany("SkillCategories")
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.Skill", "Skill")
                        .WithMany("SkillCategories")
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Category");

                    b.Navigation("Skill");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserCategory", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Category", "Category")
                        .WithMany("UserCategories")
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("UserCategories")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Category");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserLanguage", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("UserLanguages")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserPlatformConnection", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Platform", "Platform")
                        .WithMany("UserConnections")
                        .HasForeignKey("PlatformId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("PlatformConnections")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Platform");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserPreference", b =>
                {
                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithOne("Preferences")
                        .HasForeignKey("FreelanceRadar.Models.UserPreference", "UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserProfessionalTrack", b =>
                {
                    b.HasOne("FreelanceRadar.Models.ProfessionalTrack", "ProfessionalTrack")
                        .WithMany("UserProfessionalTracks")
                        .HasForeignKey("ProfessionalTrackId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("UserProfessionalTracks")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("ProfessionalTrack");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.UserSkill", b =>
                {
                    b.HasOne("FreelanceRadar.Models.Skill", "Skill")
                        .WithMany("UserSkills")
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("FreelanceRadar.Models.User", "User")
                        .WithMany("UserSkills")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Skill");

                    b.Navigation("User");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Category", b =>
                {
                    b.Navigation("SkillCategories");

                    b.Navigation("UserCategories");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Client", b =>
                {
                    b.Navigation("Opportunities");
                });

            modelBuilder.Entity("FreelanceRadar.Models.CvFile", b =>
                {
                    b.Navigation("Analysis");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Opportunity", b =>
                {
                    b.Navigation("OpportunitySkills");

                    b.Navigation("SavedByUsers");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Platform", b =>
                {
                    b.Navigation("UserConnections");
                });

            modelBuilder.Entity("FreelanceRadar.Models.ProfessionalTrack", b =>
                {
                    b.Navigation("UserProfessionalTracks");
                });

            modelBuilder.Entity("FreelanceRadar.Models.Skill", b =>
                {
                    b.Navigation("SkillCategories");

                    b.Navigation("UserSkills");
                });

            modelBuilder.Entity("FreelanceRadar.Models.User", b =>
                {
                    b.Navigation("Applications");

                    b.Navigation("Certifications");

                    b.Navigation("CvFiles");

                    b.Navigation("Educations");

                    b.Navigation("EmailVerificationTokens");

                    b.Navigation("Experiences");

                    b.Navigation("PasswordResetTokens");

                    b.Navigation("PlatformConnections");

                    b.Navigation("Portfolios");

                    b.Navigation("Preferences");

                    b.Navigation("Profile");

                    b.Navigation("RefreshTokens");

                    b.Navigation("SavedOpportunities");

                    b.Navigation("UserCategories");

                    b.Navigation("UserLanguages");

                    b.Navigation("UserProfessionalTracks");

                    b.Navigation("UserSkills");
                });
#pragma warning restore 612, 618
        }
    }
}
