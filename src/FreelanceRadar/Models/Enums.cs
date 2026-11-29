namespace FreelanceRadar.Models;

public enum ExperienceLevel { Junior, Mid, Senior, Expert }

public enum SkillLevel { Beginner, Intermediate, Advanced, Expert }

public enum PreferredBudgetType { Any, Fixed, Hourly }

public enum Availability { FullTime, PartTime, Weekends, NotAvailable }

public enum WorkType { Any, Remote, Onsite, Hybrid }

public enum LanguageProficiency { Basic, Conversational, Fluent, Native }

public enum CvAnalysisStatus { Pending, Processing, Completed, Failed, Confirmed, Discarded }

public enum AccountStatus { Active, Suspended, Deleted }

public enum PlatformIntegrationStatus { OfficialIntegrationAvailable, AuthorizationRequired, LimitedAccess, ManualOnly, DemoOnly, Unsupported }

public enum PlatformConnectionMethod { OfficialApiOauth, AuthorizedIntegration, ManualPlatformLink }

public enum PlatformConnectionStatus { NotConnected, Connecting, UnderReview, Connected, LimitedAccess, ConnectionExpired, ConnectionError }

public enum OpportunityBudgetType { Fixed, Hourly }

public enum OpportunitySourceType { Live, Synced, Manual, Demo }

public enum OpportunityDataStatus { Available, Stale, MissingData, PendingValidation }

public enum ApplicationStatus { UnderReview, Accepted, Rejected }

public enum ApplicationSourceType { SubmittedThroughFreelanceRadar, ExternalManualEntry, AuthorizedPlatformIntegration }

public enum ApplicationStatusSource { Manual, AuthorizedPlatformSync }

public enum PreferenceTheme { Light, Dark, System }

public enum PreferenceLanguage { English, Arabic }