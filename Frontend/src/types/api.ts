export type AccountType = 'Teacher' | 'Student' | 'Assistant';

export interface AccountResponse {
  userAccountId: number;
  personId: number;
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

export interface TeacherSpace {
  teacherSpaceId: number;
  ownerPersonId: number;
  name: string;
  status: string;
  createdAt: string;
  updatedAt: string;
}

export interface Course {
  courseId: number;
  teacherSpaceId: number;
  title: string;
  description: string | null;
  originalPrice: number;
  isPublished: boolean;
  isDeleted: boolean;
  createdAt: string;
  updatedAt: string;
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
  maxStudents: number | null;
  maxVideos: number | null;
  maxStorageGB: number | null;
  maxCourses: number | null;
  isActive: boolean;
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
