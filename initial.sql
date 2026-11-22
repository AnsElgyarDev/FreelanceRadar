IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Categories] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Slug] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);

CREATE TABLE [Skills] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [NormalizedName] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Skills] PRIMARY KEY ([Id])
);

CREATE TABLE [Users] (
    [Id] uniqueidentifier NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [Role] nvarchar(50) NOT NULL,
    [IsActive] bit NOT NULL,
    [LastLoginAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);

CREATE TABLE [Experiences] (
    [Id] int NOT NULL IDENTITY,
    [UserId] uniqueidentifier NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Company] nvarchar(150) NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [Description] nvarchar(2000) NULL,
    CONSTRAINT [PK_Experiences] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Experiences_DateRange] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate]),
    CONSTRAINT [FK_Experiences_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [FreelancerProfiles] (
    [Id] int NOT NULL IDENTITY,
    [UserId] uniqueidentifier NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [Headline] nvarchar(150) NULL,
    [Bio] nvarchar(2000) NULL,
    [Country] nvarchar(100) NULL,
    [YearsOfExperience] tinyint NULL,
    [ExperienceLevel] nvarchar(20) NULL,
    [PreferredBudgetMin] decimal(18,2) NULL,
    [PreferredBudgetMax] decimal(18,2) NULL,
    [PreferredCurrency] char(3) NULL,
    [PreferredBudgetType] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_FreelancerProfiles] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_FreelancerProfiles_BudgetRange] CHECK ([PreferredBudgetMin] IS NULL OR [PreferredBudgetMax] IS NULL OR [PreferredBudgetMin] <= [PreferredBudgetMax]),
    CONSTRAINT [CK_FreelancerProfiles_Years] CHECK ([YearsOfExperience] IS NULL OR [YearsOfExperience] <= 60),
    CONSTRAINT [FK_FreelancerProfiles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Portfolios] (
    [Id] int NOT NULL IDENTITY,
    [UserId] uniqueidentifier NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [ProjectUrl] nvarchar(500) NULL,
    [ImageUrl] nvarchar(500) NULL,
    [CompletedAt] date NULL,
    CONSTRAINT [PK_Portfolios] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Portfolios_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [RefreshTokens] (
    [Id] int NOT NULL IDENTITY,
    [UserId] uniqueidentifier NOT NULL,
    [TokenHash] nvarchar(128) NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedByIp] nvarchar(45) NULL,
    [RevokedAt] datetime2 NULL,
    [ReplacedByTokenId] int NULL,
    CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefreshTokens_RefreshTokens_ReplacedByTokenId] FOREIGN KEY ([ReplacedByTokenId]) REFERENCES [RefreshTokens] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [UserCategories] (
    [UserId] uniqueidentifier NOT NULL,
    [CategoryId] int NOT NULL,
    CONSTRAINT [PK_UserCategories] PRIMARY KEY ([UserId], [CategoryId]),
    CONSTRAINT [FK_UserCategories_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserCategories_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [UserSkills] (
    [UserId] uniqueidentifier NOT NULL,
    [SkillId] int NOT NULL,
    [Level] nvarchar(20) NULL,
    [YearsOfExperience] tinyint NULL,
    CONSTRAINT [PK_UserSkills] PRIMARY KEY ([UserId], [SkillId]),
    CONSTRAINT [CK_UserSkills_Years] CHECK ([YearsOfExperience] IS NULL OR [YearsOfExperience] <= 60),
    CONSTRAINT [FK_UserSkills_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserSkills_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name', N'Slug') AND [object_id] = OBJECT_ID(N'[Categories]'))
    SET IDENTITY_INSERT [Categories] ON;
INSERT INTO [Categories] ([Id], [Name], [Slug])
VALUES (1, N'Web Development', N'web-development'),
(2, N'Mobile Development', N'mobile-development'),
(3, N'Backend / API', N'backend-api'),
(4, N'Data & AI', N'data-ai'),
(5, N'UI/UX & Design', N'ui-ux-design'),
(6, N'DevOps & Cloud', N'devops-cloud'),
(7, N'Writing & Translation', N'writing-translation'),
(8, N'Marketing & SEO', N'marketing-seo'),
(9, N'Other', N'other');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name', N'Slug') AND [object_id] = OBJECT_ID(N'[Categories]'))
    SET IDENTITY_INSERT [Categories] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'IsActive', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[Skills]'))
    SET IDENTITY_INSERT [Skills] ON;
INSERT INTO [Skills] ([Id], [IsActive], [Name], [NormalizedName])
VALUES (1, CAST(1 AS bit), N'C#', N'c#'),
(2, CAST(1 AS bit), N'.NET', N'.net'),
(3, CAST(1 AS bit), N'ASP.NET Core', N'asp.net core'),
(4, CAST(1 AS bit), N'Entity Framework', N'entity framework'),
(5, CAST(1 AS bit), N'SQL Server', N'sql server'),
(6, CAST(1 AS bit), N'JavaScript', N'javascript'),
(7, CAST(1 AS bit), N'TypeScript', N'typescript'),
(8, CAST(1 AS bit), N'React', N'react'),
(9, CAST(1 AS bit), N'Angular', N'angular'),
(10, CAST(1 AS bit), N'Vue.js', N'vue.js'),
(11, CAST(1 AS bit), N'Node.js', N'node.js'),
(12, CAST(1 AS bit), N'Python', N'python'),
(13, CAST(1 AS bit), N'Django', N'django'),
(14, CAST(1 AS bit), N'Java', N'java'),
(15, CAST(1 AS bit), N'Spring Boot', N'spring boot'),
(16, CAST(1 AS bit), N'PHP', N'php'),
(17, CAST(1 AS bit), N'Laravel', N'laravel'),
(18, CAST(1 AS bit), N'Flutter', N'flutter'),
(19, CAST(1 AS bit), N'Dart', N'dart'),
(20, CAST(1 AS bit), N'React Native', N'react native'),
(21, CAST(1 AS bit), N'Kotlin', N'kotlin'),
(22, CAST(1 AS bit), N'Swift', N'swift'),
(23, CAST(1 AS bit), N'HTML/CSS', N'html/css'),
(24, CAST(1 AS bit), N'Tailwind CSS', N'tailwind css'),
(25, CAST(1 AS bit), N'Figma', N'figma'),
(26, CAST(1 AS bit), N'UI/UX Design', N'ui/ux design'),
(27, CAST(1 AS bit), N'WordPress', N'wordpress'),
(28, CAST(1 AS bit), N'Docker', N'docker'),
(29, CAST(1 AS bit), N'Azure', N'azure'),
(30, CAST(1 AS bit), N'AWS', N'aws'),
(31, CAST(1 AS bit), N'Git', N'git'),
(32, CAST(1 AS bit), N'REST APIs', N'rest apis'),
(33, CAST(1 AS bit), N'GraphQL', N'graphql'),
(34, CAST(1 AS bit), N'Machine Learning', N'machine learning'),
(35, CAST(1 AS bit), N'Data Analysis', N'data analysis'),
(36, CAST(1 AS bit), N'SEO', N'seo'),
(37, CAST(1 AS bit), N'Content Writing', N'content writing'),
(38, CAST(1 AS bit), N'Translation', N'translation'),
(39, CAST(1 AS bit), N'Graphic Design', N'graphic design'),
(40, CAST(1 AS bit), N'Video Editing', N'video editing');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'IsActive', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[Skills]'))
    SET IDENTITY_INSERT [Skills] OFF;

CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);

CREATE UNIQUE INDEX [IX_Categories_Slug] ON [Categories] ([Slug]);

CREATE INDEX [IX_Experiences_UserId] ON [Experiences] ([UserId]);

CREATE UNIQUE INDEX [IX_FreelancerProfiles_UserId] ON [FreelancerProfiles] ([UserId]);

CREATE INDEX [IX_Portfolios_UserId] ON [Portfolios] ([UserId]);

CREATE INDEX [IX_RefreshTokens_ReplacedByTokenId] ON [RefreshTokens] ([ReplacedByTokenId]);

CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);

CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);

CREATE UNIQUE INDEX [IX_Skills_NormalizedName] ON [Skills] ([NormalizedName]);

CREATE INDEX [IX_UserCategories_CategoryId] ON [UserCategories] ([CategoryId]);

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);

CREATE INDEX [IX_UserSkills_SkillId] ON [UserSkills] ([SkillId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261122091716_InitialSchema', N'10.0.14');

COMMIT;
GO

