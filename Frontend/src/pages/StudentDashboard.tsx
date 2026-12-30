import { useEffect, useState } from 'react';
import {
  ArrowLeft,
  ClipboardCheck,
  GraduationCap,
  Loader2,
  MessageSquare,
  Search,
  Star,
  Ticket,
  User,
  Users,
} from 'lucide-react';
import { Link, Route, Routes } from 'react-router-dom';
import { AppShell, type NavItem } from '../components/AppShell';
import { ProfilePage } from './ProfilePage';
import { StudentSpacesPage } from './student/StudentSpacesPage';
import { StudentSpaceDetailPage } from './student/StudentSpaceDetailPage';
import { StudentAssessmentPage } from './student/StudentAssessmentPage';
import { StudentOfflineCouponPage } from './student/StudentOfflineCouponPage';
import { API_BASE_URL, apiRequest } from '../api/client';
import { useAuth } from '../context/AuthContext';
import type { TeacherSpaceSummary } from '../types/api';

const navItems: NavItem[] = [
  { label: 'تفعيل كوبون أوفلاين', to: '/student/offline-coupon', icon: <Ticket className="h-4 w-4" /> },
  { label: 'نظرة عامة', to: '/student', icon: <GraduationCap className="h-4 w-4" />, end: true },
  { label: 'استكشاف مساحات المعلمين', to: '/student/spaces', icon: <Search className="h-4 w-4" /> },
  { label: 'الحساب الشخصي', to: '/student/profile', icon: <User className="h-4 w-4" /> },
];

function StudentOverview() {
  const { account } = useAuth();
  const [joinedSpaces, setJoinedSpaces] = useState<TeacherSpaceSummary[]>([]);
  const [loadingSpaces, setLoadingSpaces] = useState(true);

  useEffect(() => {
    let active = true;
    setLoadingSpaces(true);
    apiRequest<TeacherSpaceSummary[]>('/api/teacher-spaces/my-joined')
      .then((data) => {
        if (active) setJoinedSpaces(data);
      })
      .catch(() => {
        if (active) setJoinedSpaces([]);
      })
      .finally(() => {
        if (active) setLoadingSpaces(false);
      });

    return () => {
      active = false;
    };
  }, []);

  const cards = [
    {
      label: 'حالة الحساب',
      value: account?.accountStatus === 'Active' ? 'نشط' : account?.accountStatus ?? '-',
      icon: <GraduationCap className="h-5 w-5 text-blue-600" />,
      bg: 'bg-blue-50',
    },
    {
      label: 'المعلمون المنضم لهم',
      value: loadingSpaces ? '—' : `${joinedSpaces.length} ${joinedSpaces.length === 1 ? 'معلم' : 'معلمين'}`,
      icon: <Users className="h-5 w-5 text-teal-600" />,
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

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="text-base font-extrabold text-slate-900">المعلمون الذين أنت معهم</h3>
            <p className="text-xs text-slate-500 mt-0.5">
              اضغط على أي معلم للدخول إلى مساحته ومشاهدة الكورسات والبوستات.
            </p>
          </div>
          <Link
            to="/student/spaces"
            className="inline-flex items-center gap-1.5 rounded-xl bg-blue-50 text-blue-700 border border-blue-200 px-3.5 py-2 text-xs font-bold hover:bg-blue-100 transition-colors"
          >
            <Search className="h-3.5 w-3.5" />
            استكشاف المزيد
          </Link>
        </div>

        {loadingSpaces ? (
          <div className="flex items-center justify-center gap-2 py-10 text-slate-500 text-sm">
            <Loader2 className="h-5 w-5 animate-spin" />
            جارٍ تحميل قائمة معلميك...
          </div>
        ) : joinedSpaces.length === 0 ? (
          <div className="rounded-2xl border border-dashed border-slate-300 bg-slate-50/70 p-8 text-center space-y-3">
            <div className="mx-auto h-12 w-12 rounded-2xl bg-blue-50 text-blue-600 flex items-center justify-center">
              <Users className="h-6 w-6" />
            </div>
            <div className="text-sm font-bold text-slate-800">لم تنضم إلى أي معلم بعد</div>
            <p className="text-xs text-slate-500">
              استكشف مساحات المعلمين المتاحة أو فعّل كوبون أوفلاين للانضمام لمساحة معلمك.
            </p>
            <div className="pt-1 flex flex-wrap justify-center gap-2">
              <Link
                to="/student/spaces"
                className="rounded-xl bg-blue-600 text-white px-4 py-2 text-xs font-bold hover:bg-blue-700"
              >
                استكشاف مساحات المعلمين
              </Link>
              <Link
                to="/student/offline-coupon"
                className="rounded-xl bg-white text-slate-700 border border-slate-300 px-4 py-2 text-xs font-bold hover:bg-slate-100"
              >
                تفعيل كوبون أوفلاين
              </Link>
            </div>
          </div>
        ) : (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4">
            {joinedSpaces.map((sp) => (
              <Link
                key={sp.teacherSpaceId}
                to={`/student/spaces/${sp.teacherSpaceId}`}
                state={{ space: sp }}
                className="group rounded-2xl border border-slate-200 overflow-hidden bg-white hover:border-blue-300 hover:shadow-md transition-all flex flex-col"
              >
                <div className="aspect-square w-full bg-gradient-to-bl from-blue-600 to-teal-500 relative overflow-hidden flex items-center justify-center">
                  {sp.hasTeacherImage ? (
                    <img
                      src={`${API_BASE_URL}/api/teacher-spaces/${sp.teacherSpaceId}/image`}
                      alt={sp.teacherName}
                      className="h-full w-full object-cover group-hover:scale-105 transition-transform duration-300"
                    />
                  ) : (
                    <div className="flex flex-col items-center justify-center text-white/90 gap-2 p-4 text-center">
                      <div className="h-16 w-16 rounded-full bg-white/15 border border-white/30 flex items-center justify-center">
                        <GraduationCap className="h-8 w-8" />
                      </div>
                      <span className="text-xs font-bold opacity-85">مساحة تعليمية</span>
                    </div>
                  )}
                </div>

                <div className="p-4 flex flex-col gap-1.5 flex-1 justify-between">
                  <div>
                    <h4 className="font-extrabold text-slate-900 truncate group-hover:text-blue-600 transition-colors">
                      {sp.name}
                    </h4>
                    <p className="text-xs font-semibold text-slate-500 truncate mt-0.5">
                      المدرس: {sp.teacherName}
                    </p>
                    {sp.ratingCount > 0 && (
                      <div className="mt-1.5 inline-flex items-center gap-1 text-xs font-bold text-amber-600">
                        <Star className="h-3.5 w-3.5 fill-amber-400 text-amber-400" />
                        <span>{sp.averageRating.toFixed(1)}</span>
                        <span className="text-slate-400 font-normal">({sp.ratingCount})</span>
                      </div>
                    )}
                  </div>
                  <div className="pt-2 flex items-center justify-between text-xs font-bold text-blue-600">
                    <span>دخول للمساحة</span>
                    <ArrowLeft className="h-3.5 w-3.5 group-hover:-translate-x-0.5 transition-transform" />
                  </div>
                </div>
              </Link>
            ))}
          </div>
        )}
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
        <Route path="offline-coupon" element={<StudentOfflineCouponPage />} />
        <Route path="assessments/:assessmentId" element={<StudentAssessmentPage />} />
        <Route path="profile" element={<ProfilePage />} />
      </Routes>
    </AppShell>
  );
}
