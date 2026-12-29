import { useEffect, useState } from 'react';
import { BookOpen, ClipboardCheck, GraduationCap, MessageSquare, Search, Ticket, User } from 'lucide-react';
import { Route, Routes } from 'react-router-dom';
import { AppShell, type NavItem } from '../components/AppShell';
import { ProfilePage } from './ProfilePage';
import { StudentSpacesPage } from './student/StudentSpacesPage';
import { StudentSpaceDetailPage } from './student/StudentSpaceDetailPage';
import { StudentEnrollmentsPage } from './student/StudentEnrollmentsPage';
import { StudentAssessmentPage } from './student/StudentAssessmentPage';
import { StudentOfflineCouponPage } from './student/StudentOfflineCouponPage';
import { apiRequest } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { getStudyYearArabicName } from '../utils/studyYears';
import type { StudyYear } from '../types/api';

const navItems: NavItem[] = [
  { label: 'تفعيل كوبون أوفلاين', to: '/student/offline-coupon', icon: <Ticket className="h-4 w-4" /> },
  { label: 'نظرة عامة', to: '/student', icon: <GraduationCap className="h-4 w-4" />, end: true },
  { label: 'استكشاف مساحات المعلمين', to: '/student/spaces', icon: <Search className="h-4 w-4" /> },
  { label: 'كورساتي وامتحاناتي', to: '/student/enrollments', icon: <BookOpen className="h-4 w-4" /> },
  { label: 'الحساب الشخصي', to: '/student/profile', icon: <User className="h-4 w-4" /> },
];

function StudentOverview() {
  const { account } = useAuth();
  const [studyYears, setStudyYears] = useState<StudyYear[]>([]);

  useEffect(() => {
    apiRequest<StudyYear[]>('/api/study-years', { skipAuth: true })
      .then(setStudyYears)
      .catch(() => setStudyYears([]));
  }, []);

  const cards = [
    {
      label: 'حالة الحساب',
      value: account?.accountStatus === 'Active' ? 'نشط' : account?.accountStatus ?? '-',
      icon: <GraduationCap className="h-5 w-5 text-blue-600" />,
      bg: 'bg-blue-50',
    },
    {
      label: 'الصفوف المتاحة بالمنصة',
      value: studyYears.length > 0 ? `${studyYears.length} صفوف` : '—',
      icon: <BookOpen className="h-5 w-5 text-teal-600" />,
      bg: 'bg-teal-50',
    },
    {
      label: 'الامتحانات والواجبات',
      value: 'حسب كورساتك',
      icon: <ClipboardCheck className="h-5 w-5 text-indigo-600" />,
      bg: 'bg-indigo-50',
    },
    {
      label: 'بوستات المعلمين',
      value: 'حسب اشتراكاتك',
      icon: <MessageSquare className="h-5 w-5 text-amber-600" />,
      bg: 'bg-amber-50',
    },
  ];

  return (
    <div className="space-y-6">
      <div className="rounded-2xl bg-gradient-to-l from-blue-600 to-teal-600 text-white p-6 sm:p-8 shadow-sm">
        <h2 className="text-xl sm:text-2xl font-extrabold mb-1.5">أهلاً بك في مساحة الطالب</h2>
        <p className="text-sm text-blue-50/95">
          استكشف مساحات المعلمين، سجّل في الكورسات (أونلاين / أوفلاين)، ارفع إيصال الدفع، وحل
          امتحاناتك وواجباتك بسهولة.
        </p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {cards.map((card) => (
          <div key={card.label} className="bg-white rounded-2xl border border-slate-200 p-5">
            <div className={`h-10 w-10 rounded-xl ${card.bg} flex items-center justify-center mb-3`}>
              {card.icon}
            </div>
            <div className="text-xs font-semibold text-slate-500">{card.label}</div>
            <div className="text-lg font-extrabold text-slate-900 mt-1">{card.value}</div>
          </div>
        ))}
      </div>

      <div className="bg-white rounded-2xl border border-slate-200 p-6">
        <h3 className="text-base font-extrabold text-slate-900 mb-2">الصفوف الدراسية المدعومة</h3>
        <div className="flex flex-wrap gap-2 mt-3">
          {studyYears.map((y) => (
            <span
              key={y.studyYearId}
              className="px-3 py-1.5 rounded-full text-xs font-bold bg-slate-100 text-slate-700 border border-slate-200"
            >
              {getStudyYearArabicName(y)}
            </span>
          ))}
        </div>
      </div>
    </div>
  );
}

export function StudentDashboard() {
  return (
    <AppShell title="لوحة الطالب" subtitle="متابعة الكورسات والامتحانات" navItems={navItems}>
      <Routes>
        <Route index element={<StudentOverview />} />
        <Route path="spaces" element={<StudentSpacesPage />} />
        <Route path="spaces/:teacherSpaceId" element={<StudentSpaceDetailPage />} />
        <Route path="enrollments" element={<StudentEnrollmentsPage />} />
        <Route path="offline-coupon" element={<StudentOfflineCouponPage />} />
        <Route path="assessments/:assessmentId" element={<StudentAssessmentPage />} />
        <Route path="profile" element={<ProfilePage />} />
      </Routes>
    </AppShell>
  );
}
