/** DTO shapes returned by the Practice Manager student API. */

export interface Me {
  id: string;
  fullName: string;
  shortName: string;
  group: string;
  specialtyCode: string;
  specialtyName: string;
  course: number;
  studentNumber: string;
  phone: string | null;
  email: string | null;
}

export interface PersonInfo {
  shortName: string;
  fullName: string;
  position: string | null;
}

export interface OrganizationInfo {
  name: string;
  address: string | null;
  inn: string | null;
}

export interface StageInfo {
  name: string;
  status: string;
  statusLabel: string;
}

export interface DeadlineInfo {
  date: string;
  title: string;
  daysLeft: number;
}

export interface AssessmentInfo {
  grade: string | null;
  result: string;
  resultLabel: string;
  date: string | null;
  comment: string | null;
}

export interface PracticeCurrent {
  participantId: string;
  practiceName: string;
  practiceType: string;
  professionalModule: string;
  specialtyCode: string;
  specialtyName: string;
  dateStart: string;
  dateEnd: string;
  organization: OrganizationInfo;
  collegeSupervisor: PersonInfo;
  organizationSupervisor: PersonInfo;
  status: string;
  statusLabel: string;
  progressPercent: number;
  currentStage: StageInfo | null;
  stages: StageInfo[];
  assessment: AssessmentInfo | null;
  deadline: DeadlineInfo | null;
  unreadNotifications: number;
}

export interface PracticeHistoryItem {
  participantId: string;
  practiceName: string;
  professionalModule: string;
  dateStart: string;
  dateEnd: string;
  organization: string;
  status: string;
  statusLabel: string;
  grade: string | null;
  resultLabel: string;
}

export interface PracticesResponse {
  current: PracticeCurrent | null;
  history: PracticeHistoryItem[];
}

export interface TaskItem {
  id: string;
  title: string;
  description: string | null;
  deadline: string;
  status: string;
  statusLabel: string;
  teacherComment: string | null;
  isGroup: boolean;
}

export interface DiaryEntry {
  id: string;
  date: string;
  workDescription: string;
  supervisorMark: string | null;
}

export interface DiaryEntryInput {
  date: string;
  workDescription: string;
  supervisorMark: string | null;
}

export interface TeacherCommentDto {
  id: string;
  documentId: string;
  versionNumber: number | null;
  authorName: string;
  authorRole: string;
  kind: "return" | "acceptance" | "clarification";
  summary: string;
  fullText: string;
  createdAt: string;
}

export interface DocumentListItem {
  id: string;
  name: string;
  typeCode: string;
  typeName: string;
  status: string;
  statusLabel: string;
  updatedAt: string | null;
  teacherComment: string | null;
  currentVersionNumber: number | null;
  canGenerate: boolean;
  canUpload: boolean;
  canSubmit: boolean;
  canDelete: boolean;
  printStatus?: string;
  printStatusLabel?: string;
  isRequired?: boolean;
  stageId?: string | null;
  stageName?: string | null;
}

export interface DocumentVersion {
  id: string;
  versionNumber: number;
  source: string;
  sourceLabel: string;
  fileName: string;
  sizeBytes: number;
  createdAt: string;
  teacherComment: string | null;
  downloadUrl: string;
}

export interface DocumentDetail {
  id: string;
  name: string;
  typeCode: string;
  typeName: string;
  status: string;
  statusLabel: string;
  content: string | null;
  updatedAt: string | null;
  teacherComment: string | null;
  versions: DocumentVersion[];
  canGenerate: boolean;
  canUpload: boolean;
  canSubmit: boolean;
  previewUrl: string | null;
  downloadUrl: string | null;
  comments: TeacherCommentDto[];
  canDelete: boolean;
  printStatus?: string;
  printStatusLabel?: string;
  isRequired?: boolean;
  stageId?: string | null;
  stageName?: string | null;
}

export interface GenerateDocumentResponse {
  document: DocumentDetail;
  warnings: string[];
}

export interface DocumentTemplate {
  id: string;
  code: string;
  name: string;
  /** Backward-compatible field used by the original API. */
  documentTypeCode?: string;
  /** Revision 1 may return `documentType` instead of `documentTypeCode`. */
  documentType?: string;
  professionalModule: string | null;
  version: number;
  fileName?: string;
  sizeBytes?: number;
  downloadUrl?: string;
  isActive?: boolean;
}

export interface NotificationItem {
  id: string;
  title: string;
  message: string;
  isRead: boolean;
  link: string | null;
  createdAt: string;
}

export interface ApiErrorBody {
  detail?: string;
  title?: string;
  traceId?: string;
}

/* ---------- Workspace / student portal ---------- */

export interface InternshipSummary {
  participantId: string;
  practiceName: string;
  practiceType: string;
  practiceCode: string;
  practiceKind: string;
  practiceIndex: number;
  moduleId: string | null;
  moduleCode: string;
  moduleName: string;
  dateStart: string;
  dateEnd: string;
  organization: string;
  status: string;
  statusLabel: string;
  progressPercent: number;
  stagesTotal: number;
  stagesCompleted: number;
  stagesInProgress: number;
  stagesProblem: number;
  documentsTotal: number;
  documentsAccepted: number;
  documentsOutstanding: number;
  currentStage: string | null;
  grade: string | null;
  resultLabel: string | null;
}

export interface InternshipModuleGroup {
  moduleId: string | null;
  code: string;
  name: string;
  order: number;
  internships: InternshipSummary[];
}

export interface InternshipsResponse {
  modules: InternshipModuleGroup[];
  ungrouped: InternshipSummary[];
}

export interface StageDocumentDto {
  id: string;
  name: string;
  typeCode: string;
  typeName: string;
  electronicStatus: string;
  electronicStatusLabel: string;
  printStatus: string;
  printStatusLabel: string;
  isRequired: boolean;
  updatedAt: string | null;
  teacherComment: string | null;
  canGenerate: boolean;
  canUpload: boolean;
  canSubmit: boolean;
}

export interface InternshipStageDto {
  id: string;
  order: number;
  course: number;
  semester: number;
  name: string;
  description: string | null;
  plannedStart: string | null;
  plannedEnd: string | null;
  plannedHours: number;
  completedHours: number;
  status: string;
  statusLabel: string;
  isOverdue: boolean;
  hasProblems: boolean;
  documents: StageDocumentDto[];
}

export interface OrganizationDetails {
  name: string;
  address: string | null;
  phone: string | null;
  email: string | null;
  inn: string | null;
  contactPerson: string | null;
}

export interface SupervisorInfo {
  fullName: string;
  position: string | null;
  phone: string | null;
}

export interface AssignmentDto {
  id: string;
  title: string;
  instructorContent: string;
  requirements: string;
  templateVersion: number;
  assignedAt: string;
  completedTasks: string | null;
  acquiredSkills: string | null;
  didacticUnits: string | null;
  reportUpdatedAt: string | null;
  reportSubmittedAt: string | null;
  canEditReport: boolean;
}

export interface InternshipDetailResponse {
  participantId: string;
  practiceName: string;
  practiceType: string;
  moduleId: string | null;
  moduleCode: string;
  moduleName: string;
  specialtyCode: string;
  specialtyName: string;
  dateStart: string;
  dateEnd: string;
  organization: OrganizationDetails;
  collegeSupervisor: SupervisorInfo;
  organizationSupervisor: SupervisorInfo;
  status: string;
  statusLabel: string;
  progressPercent: number;
  stagesTotal: number;
  stagesCompleted: number;
  stagesInProgress: number;
  stagesProblem: number;
  plannedHours: number;
  completedHours: number;
  documentsTotal: number;
  documentsAccepted: number;
  documentsOutstanding: number;
  currentStage: InternshipStageDto | null;
  stages: InternshipStageDto[];
  otherDocuments: StageDocumentDto[];
  assignment: AssignmentDto | null;
  assessment: AssessmentInfo | null;
}

export interface UpdateAssignmentReportRequest {
  completedTasks: string | null;
  acquiredSkills: string | null;
  didacticUnits: string | null;
}

export interface DeadlineDto {
  date: string;
  title: string;
  daysLeft: number;
  participantId: string;
  practiceName: string;
  kind: string;
}

export interface ProblemStageDto {
  participantId: string;
  practiceName: string;
  stageId: string;
  stageName: string;
  reason: string;
  plannedEnd: string | null;
}

export interface DashboardInternshipDto {
  participantId: string;
  practiceName: string;
  moduleCode: string;
  moduleName: string;
  organization: string;
  dateStart: string;
  dateEnd: string;
  status: string;
  statusLabel: string;
  progressPercent: number;
  currentStage: string | null;
  stagesCompleted: number;
  stagesTotal: number;
  documentsAccepted: number;
  documentsTotal: number;
  outstandingCount: number;
  nextDeadline: DeadlineDto | null;
  problemStages: ProblemStageDto[];
  grade: string | null;
  resultLabel: string | null;
}

export interface DashboardResponse {
  active: DashboardInternshipDto[];
  history: DashboardInternshipDto[];
  upcomingDeadlines: DeadlineDto[];
  notifications: NotificationItem[];
  problemStages: ProblemStageDto[];
  outstandingCount: number;
  unreadNotifications: number;
  overall: ProgressOverallDto;
}

export interface ProgressOverallDto {
  internshipsTotal: number;
  internshipsCompleted: number;
  stagesTotal: number;
  stagesCompleted: number;
  stagesInProgress: number;
  stagesProblem: number;
  documentsTotal: number;
  documentsAccepted: number;
  documentsSubmitted: number;
  documentsReturned: number;
  documentsOutstanding: number;
  plannedHours: number;
  completedHours: number;
  progressPercent: number;
}

export interface ProgressInternshipDto {
  participantId: string;
  practiceName: string;
  moduleCode: string;
  moduleName: string;
  status: string;
  statusLabel: string;
  progressPercent: number;
  stagesTotal: number;
  stagesCompleted: number;
  stagesInProgress: number;
  stagesProblem: number;
  documentsTotal: number;
  documentsAccepted: number;
  documentsOutstanding: number;
  plannedHours: number;
  completedHours: number;
  grade: string | null;
  resultLabel: string | null;
  dateStart: string;
  dateEnd: string;
}

export interface ProgressResponse {
  overall: ProgressOverallDto;
  internships: ProgressInternshipDto[];
}

export interface OutstandingItemDto {
  participantId: string;
  practiceName: string;
  moduleCode: string;
  documentId: string | null;
  documentName: string;
  typeCode: string;
  typeName: string;
  stageId: string | null;
  stageName: string | null;
  reason: string;
  electronicStatus: string;
  electronicStatusLabel: string;
  printStatus: string;
  printStatusLabel: string;
  isRequired: boolean;
}

export interface OutstandingResponse {
  items: OutstandingItemDto[];
}

export interface AssignmentListItem {
  participantId: string;
  practiceName: string;
  moduleCode: string;
  moduleName: string;
  organization: string;
  dateStart: string;
  dateEnd: string;
  assignmentId: string;
  title: string;
  templateVersion: number;
  assignedAt: string;
  status: string;
  statusLabel: string;
  hasReport: boolean;
  reportUpdatedAt: string | null;
  reportSubmittedAt: string | null;
  canEditReport: boolean;
}

export interface AssignmentsResponse {
  items: AssignmentListItem[];
}

/* ---------- Teacher workspace (teacher cabinet) ---------- */

export interface TeacherProfile {
  id: string;
  fullName: string;
  shortName: string;
  position: string;
  teacherId: string;
  specialtyCode: string;
  specialtyName: string;
  group: string;
}

export interface TeacherPracticeSummary {
  teacherPracticeId: string;
  participantIds: string[];
  practiceName: string;
  practiceType: string;
  professionalModule: string;
  moduleCode: string;
  moduleName: string;
  specialtyCode: string;
  specialtyName: string;
  dateStart: string;
  dateEnd: string;
  organization: string;
  status: string;
  statusLabel: string;
  studentsTotal: number;
  studentsInProgress: number;
  documentsAwaitingReview: number;
  documentsAccepted: number;
  documentsReturned: number;
  stagesTotal: number;
  stagesCompleted: number;
  stagesProblem: number;
  progressPercent: number;
}

export interface TeacherStudentSummary {
  participantId: string;
  studentName: string;
  group: string;
  organization: string;
  stage: string | null;
  status: string;
  statusLabel: string;
  progressPercent: number;
  documents: {
    total: number;
    accepted: number;
    submitted: number;
    returned: number;
    outstanding: number;
  };
}

export interface TeacherDocumentItem {
  documentId: string;
  participantId: string;
  studentName: string;
  practiceName: string;
  moduleCode: string;
  stageName: string | null;
  typeCode: string;
  typeName: string;
  status: string;
  statusLabel: string;
  electronicStatus: string;
  electronicStatusLabel: string;
  printStatus: string;
  printStatusLabel: string;
  isRequired: boolean;
  updatedAt: string | null;
  teacherComment: string | null;
  currentVersionNumber: number | null;
  canAccept: boolean;
  canReturn: boolean;
}

export interface TeacherDocumentDetail {
  documentId: string;
  participantId: string;
  studentName: string;
  practiceName: string;
  moduleCode: string;
  stageName: string | null;
  typeCode: string;
  typeName: string;
  status: string;
  statusLabel: string;
  content: string | null;
  updatedAt: string | null;
  teacherComment: string | null;
  versions: DocumentVersion[];
  canAccept: boolean;
  canReturn: boolean;
  canComment: boolean;
  previewUrl: string | null;
  downloadUrl: string | null;
  comments: TeacherCommentDto[];
  printStatus: string;
  printStatusLabel: string;
  isRequired: boolean;
}

export interface TeacherAssignmentItem {
  participantId: string;
  practiceName: string;
  moduleCode: string;
  organization: string;
  dateStart: string;
  dateEnd: string;
  assignmentId: string;
  title: string;
  templateVersion: number;
  assignedAt: string;
  status: string;
  statusLabel: string;
  hasReport: boolean;
  reportUpdatedAt: string | null;
  reportSubmittedAt: string | null;
  canChangeStatus: boolean;
  canComment: boolean;
}

export interface TeacherAssignmentInput {
  participantId: string | null;
  groupId?: string | null;
  title: string;
  description: string;
  requirements: string;
  deadline: string;
  templateId?: string | null;
}

export interface TeacherAssessmentInput {
  grade: string | null;
  result: string;
  date: string;
  comment: string | null;
}

export interface TeacherDashboardResponse {
  practices: TeacherPracticeSummary[];
  awaitingReview: TeacherDocumentItem[];
  overdueStages: ProblemStageDto[];
  upcomingDeadlines: DeadlineDto[];
  notifications: NotificationItem[];
}

export interface TeacherPracticesResponse {
  items: TeacherPracticeSummary[];
}

export interface TeacherNotificationItem {
  id: string;
  title: string;
  message: string;
  isRead: boolean;
  link: string | null;
  createdAt: string;
}
