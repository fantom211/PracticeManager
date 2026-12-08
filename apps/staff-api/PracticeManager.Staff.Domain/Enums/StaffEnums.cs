namespace PracticeManager.Staff.Domain.Enums;

// Enum member names intentionally match the canonical camelCase values in the database and API.
// EF Core uses HasConversion<string>() and System.Text.Json uses a camelCase policy.
public enum DocumentStatus { notUploaded, draft, submitted, returned, accepted }
public enum ParticipantStatus { assigned, notStarted, inProgress, completed, failed }
public enum TaskStatus { assigned, inProgress, submitted, accepted, returned }
public enum StageStatus { notStarted, inProgress, completed }
public enum AssessmentResult { notAssessed, passed, failed }
public enum DocumentSource { generated, uploaded, seed }
public enum PracticeStatus { draft, planned, active, completed, cancelled }
public enum ContractStatus { draft, onApproval, active, expired, terminated }
public enum UserRole { admin, teacher }
public enum PlaceType { organization, college }
public enum ContractFileKind { generated, signedScan }
public enum ReviewDecision { accept, @return }
public enum PlanStatus { draft, active, archived }
