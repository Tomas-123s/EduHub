import { useEffect, useState } from 'react';
import {
  Activity,
  Archive,
  Building2,
  Calendar,
  LayoutDashboard,
  Shield,
  Star,
  User,
  Wallet,
  GraduationCap,
  Users,
} from 'lucide-react';
import { Link, Route, Routes } from 'react-router-dom';
import { AppShell, type NavItem } from '../components/AppShell';
import { ProfilePage } from './ProfilePage';
import { AdminSpacesPage } from './admin/AdminSpacesPage';
import { AdminSpaceDetailsPage } from './admin/AdminSpaceDetailsPage';
import { AdminRolesPage } from './admin/AdminRolesPage';
import { AdminAcademicPage } from './admin/AdminAcademicPage';
import { AdminUsageFeesPage } from './admin/AdminUsageFeesPage';
import { AdminPreservationPage } from './admin/AdminPreservationPage';
import { AdminMonitoringPage } from './admin/AdminMonitoringPage';
import { StudentTrackingPage } from './StudentTrackingPage';
import { API_BASE_URL, apiRequest } from '../api/client';
import type { TeacherSpaceSummary } from '../types/api';

const navItems: NavItem[] = [
  { label: 'نظرة عامة', to: '/admin', icon: <LayoutDashboard className="h-4 w-4" />, end: true },
  { label: 'المساحات والحظر', to: '/admin/spaces', icon: <Building2 className="h-4 w-4" /> },
  { label: 'رسوم المنصة', to: '/admin/fees', icon: <Wallet className="h-4 w-4" /> },
  { label: 'الحفظ السنوي', to: '/admin/preservation', icon: <Archive className="h-4 w-4" /> },
  { label: 'السنوات الأكاديمية', to: '/admin/academic', icon: <Calendar className="h-4 w-4" /> },
  { label: 'الأدوار والصلاحيات', to: '/admin/roles', icon: <Shield className="h-4 w-4" /> },
  { label: 'المراقبة والأحداث', to: '/admin/monitoring', icon: <Activity className="h-4 w-4" /> },
  { label: 'الحساب الشخصي', to: '/admin/profile', icon: <User className="h-4 w-4" /> },
  { label: 'الطلاب', to: '/admin/students', icon: <Users className="h-4 w-4" /> },
];

function AdminOverview() {
  const [spaces, setSpaces] = useState<TeacherSpaceSummary[]>([]);

  useEffect(() => {
    apiRequest<TeacherSpaceSummary[]>('/api/teacher-spaces/browse')
      .then(setSpaces)
      .catch(() => setSpaces([]));
  }, []);

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="h-10 w-10 rounded-xl bg-blue-50 flex items-center justify-center mb-3">
            <Building2 className="h-5 w-5 text-blue-600" />
          </div>
          <div className="text-xs font-semibold text-slate-500">مساحات المعلمين</div>
          <div className="text-2xl font-extrabold text-slate-900 mt-1">
            {spaces.length}
          </div>
        </div>
        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="h-10 w-10 rounded-xl bg-teal-50 flex items-center justify-center mb-3">
            <Wallet className="h-5 w-5 text-teal-600" />
          </div>
          <div className="text-xs font-semibold text-slate-500">رسوم استخدام المنصة</div>
          <div className="text-sm font-extrabold text-slate-900 mt-2">طلاب وفيديوهات</div>
        </div>
        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="h-10 w-10 rounded-xl bg-indigo-50 flex items-center justify-center mb-3">
            <Shield className="h-5 w-5 text-indigo-600" />
          </div>
          <div className="text-xs font-semibold text-slate-500">الصلاحيات</div>
          <div className="text-lg font-extrabold text-slate-900 mt-1">PlatformAdmin</div>
        </div>
      </div>

      <div className="bg-white rounded-2xl border border-slate-200 p-6">
        <h2 className="text-base font-extrabold text-slate-900 mb-4">أحدث مساحات المعلمين</h2>
        {spaces.length > 0 ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-5">
            {spaces.map((s) => (
              <Link to={`/admin/spaces/${s.teacherSpaceId}`} key={s.teacherSpaceId} className="group overflow-hidden rounded-2xl border border-slate-200 bg-white transition hover:border-blue-300 hover:shadow-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600">
                <div className="aspect-square bg-gradient-to-bl from-blue-600 to-teal-500 flex items-center justify-center overflow-hidden">
                  {s.hasTeacherImage ? <img src={`${API_BASE_URL}/api/teacher-spaces/${s.teacherSpaceId}/image`} alt={s.teacherName} className="h-full w-full object-cover" /> : <GraduationCap className="h-16 w-16 text-white" />}
                </div>
                <div className="space-y-2 p-4">
                  <h3 className="truncate font-extrabold text-slate-900">{s.name}</h3>
                  <p className="text-sm text-slate-600">{s.teacherName}</p>
                  <p className="min-h-10 text-xs text-slate-500 line-clamp-2">{s.description || 'لم يضف المدرس وصفًا لمساحته بعد.'}</p>
                  <div className="flex items-center gap-1 text-amber-500" aria-label={`التقييم ${s.averageRating.toFixed(1)} من 5`}>
                    {[1, 2, 3, 4, 5].map((star) => <Star key={star} className={`h-4 w-4 ${star <= Math.round(s.averageRating) ? 'fill-current' : ''}`} />)}
                    <span className="mr-1 text-xs font-bold text-slate-600">{s.ratingCount ? `${s.averageRating.toFixed(1)} (${s.ratingCount})` : 'لا توجد تقييمات'}</span>
                  </div>
                </div>
              </Link>
            ))}
          </div>
        ) : (
          <p className="text-sm text-slate-500">لا توجد مساحات معلمين مسجلة بعد.</p>
        )}
      </div>
    </div>
  );
}

export function AdminDashboard() {
  return (
    <AppShell title="لوحة إدارة المنصة" subtitle="إدارة المعلمين ورسوم استخدام المنصة" navItems={navItems}>
      <Routes>
        <Route index element={<AdminOverview />} />
        <Route path="spaces" element={<AdminSpacesPage />} />
        <Route path="spaces/:teacherSpaceId" element={<AdminSpaceDetailsPage />} />
        <Route path="students" element={<StudentTrackingPage />} />
        <Route path="fees" element={<AdminUsageFeesPage />} />
        <Route path="preservation" element={<AdminPreservationPage />} />
        <Route path="academic" element={<AdminAcademicPage />} />
        <Route path="roles" element={<AdminRolesPage />} />
        <Route path="monitoring" element={<AdminMonitoringPage />} />
        <Route path="profile" element={<ProfilePage />} />
      </Routes>
    </AppShell>
  );
}
