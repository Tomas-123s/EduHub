export type AccountType = 'Teacher' | 'Student' | 'Assistant';

export interface AccountResponse {
  userAccountId: number;
  personId: number;
  fullName: string;
  loginPhone: string;
  normalizedEmail: string | null;
  accountType: AccountType;
  accountStatus: string;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  account: AccountResponse;
  globalRoles: string[];
}

export interface RegisterResponse {
  message: string;
  email: string;
  requiresEmailVerification: boolean;
}

export interface RegisterPayload {
  fullName: string;
  phone: string;
  email: string | null;
  password: string;
  accountType: AccountType;
  studentStudyYearId: number | null;
}

export interface StudyYear {
  studyYearId: number;
  stage: string;
  name: string;
  sortOrder: number;
  nextStudyYearId: number | null;
}

export interface AcademicYear {
  academicYearId: number;
  name: string;
  startDate: string;
  endDate: string;
  preservationGracePeriodDays: number;
  preservationPrice: number | null;
  isPreservationActive: boolean;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface Role {
  roleId: number;
  name: string;
  scope: 'Global' | 'TeacherSpace';
  description: string | null;
  isActive: boolean;
}

export interface Permission {
  permissionId: number;
  permissionKey: string;
  scope: 'Global' | 'TeacherSpace';
  description: string | null;
}

export interface TeacherSpace {
  teacherSpaceId: number;
  ownerPersonId: number;
  ownerFullName?: string | null;
  name: string;
  description?: string | null;
  status: string;
  createdAt: string;
  updatedAt: string;
}

export interface TeacherTeachingProfile {
  personId: number;
  subjectName: string | null;
  stages: ('Primary' | 'Preparatory' | 'Secondary')[];
  isConfigured: boolean;
}

export interface TeacherSpaceSummary {
  teacherSpaceId: number;
  teacherPersonId: number;
  name: string;
  teacherName: string;
  subjectName?: string | null;
  description: string | null;
  averageRating: number;
  ratingCount: number;
  status: string;
  hasTeacherImage: boolean;
}

export interface PersonLookupResult {
  personId: number;
  fullName: string;
}

export interface UserAccountLookupResult {
  userAccountId: number;
  personId: number;
  fullName: string;
  loginPhone: string;
  accountType: AccountType;
}

export interface MemberPermissionStatus {
  permissionId: number;
  permissionKey: string;
  description: string | null;
  isEnabled: boolean;
}

export interface TeacherSpaceStatusHistory {
  teacherSpaceStatusHistoryId: number;
  teacherSpaceId: number;
  previousStatus: string | null;
  newStatus: string;
  reason: string | null;
  changedByPersonId: number | null;
  changedAt: string;
}

export interface SpaceMember {
  spaceMemberId: number;
  teacherSpaceId: number;
  personId: number;
  roleId: number;
  status: string;
  joinedAt: string;
  endedAt: string | null;
  accessExpiresAt?: string | null;
  fullName?: string | null;
  accountType?: AccountType | null;
  teacherSpaceName?: string | null;
}

export interface Course {
  courseId: number;
  teacherSpaceId: number;
  title: string;
  description: string | null;
  originalPrice: number;
  isPublished: boolean;
  isDeleted: boolean;
  hasImage: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface TeacherSpaceAdminOverview {
  teacherSpaceId: number;
  spaceName: string;
  teacherName: string;
  description: string | null;
  status: string;
  hasTeacherImage: boolean;
  averageRating: number;
  ratingCount: number;
  activeStudentMembers: number;
  activeOnlineEnrollments: number;
  activeOfflineEnrollments: number;
  courseCount: number;
  publishedCourseCount: number;
  unbilledVideoFeesAmount: number;
  outstandingUsageStatementCount: number;
  outstandingUsageStatementAmount: number;
}

export interface TrackedStudent {
  personId: number;
  fullName: string;
  phone: string;
  studyYear: string | null;
  lastLesson: string | null;
  lastVideoStartedAt: string | null;
  onlineCourses: number;
  offlineCourses: number;
  teacherNames: string | null;
}

export interface StudentTrackingDetails {
  student: TrackedStudent;
  courses: Array<{
    courseEnrollmentId: number;
    courseId: number;
    courseTitle: string;
    mode: 'Online' | 'Offline';
    status: string;
    enrolledAt: string;
  }>;
  startedLessons: Array<{
    courseId: number;
    courseTitle: string;
    sectionTitle: string;
    lessonTitle: string;
    starts: number;
    lastStartedAt: string;
  }>;
  assessmentResults: Array<{
    courseTitle: string;
    assessmentTitle: string;
    assessmentType: 'Exam' | 'Assignment';
    attemptNumber: number;
    submittedAt: string | null;
    status: string;
    earnedMarks: number | null;
    totalMarks: number | null;
    gradingStatus: string;
  }>;
  teachers: Array<{
    teacherSpaceId: number;
    teacherSpaceName: string;
    teacherName: string;
    teacherPhone: string;
    membershipStatus: string;
    joinedAt: string;
  }>;
}

export interface TeacherUsageStatement {
  teacherUsageStatementId: number;
  teacherSpaceIdSnapshot: number;
  billingYear: number;
  billingMonth: number;
  totalVideoFeeAmount: number;
  status: string;
  generatedAt: string;
}

export interface CourseSection {
  courseSectionId: number;
  courseId: number;
  title: string;
  description: string | null;
  sortOrder: number;
}

export interface CourseSectionAccess {
  courseSectionId: number;
  isLocked: boolean;
  requiredAssessmentId: number | null;
  requiredAssessmentTitle: string | null;
  requiredScorePercentage: number | null;
  currentBestScorePercentage: number | null;
}

export interface AssessmentSectionGate {
  assessmentId: number;
  courseSectionId: number;
  requiredScorePercentage: number;
  assessmentTitle: string | null;
  courseSectionTitle: string | null;
}

export interface Lesson {
  lessonId: number;
  courseSectionId: number;
  title: string;
  description: string | null;
  sortOrder: number;
  isPublished: boolean;
  availableAt: string | null;
}

export interface Video {
  videoId: number;
  lessonId: number;
  title: string;
  providerVideoId: string | null;
  processingStatus: string;
  providerStorageGB: number | null;
  deleteRequestedAt: string | null;
  lastDeleteError: string | null;
  deletedAt: string | null;
}

export interface CourseEnrollment {
  courseEnrollmentId: number;
  courseId: number;
  spaceMemberId: number;
  mode: 'Online' | 'Offline';
  status: string;
  enrolledAt: string;
  activatedAt: string | null;
  endedAt: string | null;
}

export interface Discount {
  discountId: number;
  teacherSpaceId: number;
  name: string;
  discountType: 'Fixed' | 'Percentage';
  discountValue: number;
  startsAt: string;
  expiresAt: string | null;
  isActive: boolean;
}

export interface ReceiptMetadataResponse {
  receiptId: number;
  imageContentType: string | null;
  originalFileName: string | null;
  status: string;
  submittedAt: string;
  reviewedByPersonId: number | null;
  reviewerNameSnapshot: string | null;
  reviewedAt: string | null;
  reviewNotes: string | null;
  imageDeleteAfter: string | null;
  imageDeletedAt: string | null;
  hasImageData: boolean;
}

export interface TeacherReceiptSummary extends ReceiptMetadataResponse {
  coursePaymentId: number;
  studentName: string;
  studentPhone: string;
  courseTitle: string;
  finalAmount: number;
  paymentMethod: string;
  paymentStatus: string;
}

export interface Assessment {
  assessmentId: number;
  courseId: number;
  courseSectionId: number | null;
  lessonId: number | null;
  title: string;
  description: string | null;
  assessmentType: 'Exam' | 'Assignment';
  isPublished: boolean;
  maximumAttempts: number;
  timeLimitMinutes: number | null;
  randomizeQuestions: boolean;
  randomizeOptions: boolean;
  availableAt: string | null;
  closedAt: string | null;
  correctAnswersRevealedAt: string | null;
  correctAnswersRevealedByPersonId: number | null;
  createdAt: string;
  updatedAt: string;
}

export interface AssessmentQuestion {
  assessmentQuestionId: number;
  assessmentId: number;
  questionType: 'MultipleChoice' | 'TrueFalse' | 'Essay';
  questionText: string;
  sortOrder: number;
  maximumMarks: number;
  trueFalseCorrectAnswer: boolean | null;
}

export interface AssessmentQuestionOption {
  assessmentQuestionOptionId: number;
  assessmentQuestionId: number;
  optionText: string;
  sortOrder: number;
  isCorrect: boolean;
}

export interface AssessmentAttempt {
  assessmentAttemptId: number;
  assessmentId: number;
  courseEnrollmentId: number;
  status: string;
  gradingStatus: string;
  startedAt: string;
  submittedAt: string | null;
  totalEarnedMarks: number | null;
  totalMaximumMarks: number | null;
}

export interface StudentAnswer {
  studentAnswerId: number;
  assessmentAttemptId: number;
  assessmentQuestionId: number;
  selectedOptionId: number | null;
  booleanAnswer: boolean | null;
  essayText: string | null;
  isCorrect: boolean | null;
  earnedMarks: number | null;
  gradedByPersonId: number | null;
  gradedAt: string | null;
  feedback: string | null;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TeacherPost {
  teacherPostId: number;
  teacherSpaceId: number;
  createdByPersonId: number;
  content: string;
  audience: 'OnlineOnly' | 'OfflineOnly' | 'Both';
  createdAt: string;
  updatedAt: string;
}

export interface TeacherPlan {
  teacherPlanId: number;
  name: string;
  price: number;
  durationDays: number;
  durationMonths: number | null;
  maxStudents: number | null;
  maxOfflineStudents: number | null;
  maxOnlineStudents: number | null;
  onlineStudentFee: number;
  onlineStudentFeeType: 'Fixed' | 'Percentage';
  maxVideos: number | null;
  maxStorageGB: number | null;
  maxCourses: number | null;
  isActive: boolean;
}

export interface TeacherPlanDiscount {
  teacherPlanDiscountId: number;
  teacherPlanId: number;
  name: string;
  discountType: 'Fixed' | 'Percentage';
  discountValue: number;
  usageMode: 'PerTeacherUses' | 'DateRange';
  maxUsesPerTeacher: number | null;
  startsAt: string | null;
  expiresAt: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface PlatformFeeSettings {
  platformFeeSettingsId: number;
  offlineCouponUnitPrice: number | null;
  onlineFeeType: 'Fixed' | 'Percentage' | null;
  onlineFeeValue: number | null;
  videoUploadFee: number | null;
  updatedByPersonId: number | null;
  updatedAt: string;
}

export interface TeacherSubscription {
  teacherSubscriptionId: number;
  teacherSpaceId: number;
  teacherPlanId: number;
  startedAt: string;
  endsAt: string;
  status: string;
}

export interface QuotaUsage {
  students: number;
  maxStudents: number | null;
  courses: number;
  maxCourses: number | null;
  videos: number;
  maxVideos: number | null;
  storageGB: number;
  maxStorageGB: number | null;
}

export interface SpaceBlockingReason {
  spaceBlockingReasonId: number;
  teacherSpaceId: number;
  reasonType: string;
  details: string | null;
  createdAt: string;
  resolvedAt: string | null;
}

export interface CourseCommissionSetting {
  courseCommissionSettingId: number;
  courseId: number;
  commissionType: 'Percentage' | 'FixedPerStudent';
  commissionValue: number;
  effectiveFrom: string;
}

export interface MonthlyCommissionStatement {
  monthlyCommissionStatementId: number;
  teacherSpaceId: number;
  billingYear: number;
  billingMonth: number;
  totalAmount: number;
  status: string;
  dueAt: string;
  generatedAt: string;
}

export interface MonthlyCourseDue {
  monthlyCourseDueId: number;
  monthlyCommissionStatementId: number;
  courseIdSnapshot: number;
  courseTitleSnapshot: string;
  countedStudentsCount: number;
  amountDue: number;
}

export interface SpacePreservationRecord {
  spacePreservationRecordId: number;
  teacherSpaceId: number;
  academicYearId: number;
  status: string;
  amountDue: number;
  graceEndsAt: string;
  preservedAt: string | null;
}

export interface StudentStudyYearHistory {
  studentStudyYearHistoryId: number;
  studentPersonId: number;
  academicYearId: number;
  fromStudyYearId: number;
  toStudyYearId: number | null;
  changeReason: string;
  changedAt: string;
}
