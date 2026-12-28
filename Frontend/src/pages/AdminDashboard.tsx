import { useEffect, useState } from 'react';
import {
  Archive,
  Building2,
  Calendar,
  CreditCard,
  LayoutDashboard,
  Percent,
  Shield,
  User,
} from 'lucide-react';
import { Route, Routes } from 'react-router-dom';
import { AppShell, type NavItem } from '../components/AppShell';
import { ProfilePage } from './ProfilePage';
import { AdminSpacesPage } from './admin/AdminSpacesPage';
import { AdminPlansPage } from './admin/AdminPlansPage';
import { AdminRolesPage } from './admin/AdminRolesPage';
import { AdminAcademicPage } from './admin/AdminAcademicPage';
import { AdminCommissionsPage } from './admin/AdminCommissionsPage';
import { AdminPreservationPage } from './admin/AdminPreservationPage';
import { apiRequest } from '../api/client';
import type { PagedResult, TeacherPlan, TeacherSpace } from '../types/api';

const navItems: NavItem[] = [
  { label: 'نظرة عامة', to: '/admin', icon: <LayoutDashboard className="h-4 w-4" />, end: true },
  { label: 'المساحات والحظر', to: '/admin/spaces', icon: <Building2 className="h-4 w-4" /> },
  { label: 'الخطط والاشتراكات', to: '/admin/plans', icon: <CreditCard className="h-4 w-4" /> },
  { label: 'العمولات الشهرية', to: '/admin/commissions', icon: <Percent className="h-4 w-4" /> },
  { label: 'الحفظ السنوي', to: '/admin/preservation', icon: <Archive className="h-4 w-4" /> },
  { label: 'السنوات الأكاديمية', to: '/admin/academic', icon: <Calendar className="h-4 w-4" /> },
  { label: 'الأدوار والصلاحيات', to: '/admin/roles', icon: <Shield className="h-4 w-4" /> },
  { label: 'الحساب الشخصي', to: '/admin/profile', icon: <User className="h-4 w-4" /> },
];

function AdminOverview() {
  const [spaces, setSpaces] = useState<PagedResult<TeacherSpace> | null>(null);
  const [plans, setPlans] = useState<TeacherPlan[]>([]);

  useEffect(() => {
    apiRequest<PagedResult<TeacherSpace>>('/api/teacher-spaces?pageNumber=1&pageSize=20')
      .then(setSpaces)
      .catch(() => setSpaces(null));
    apiRequest<TeacherPlan[]>('/api/plans')
      .then(setPlans)
      .catch(() => setPlans([]));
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
            {spaces?.totalCount ?? 0}
          </div>
        </div>
        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="h-10 w-10 rounded-xl bg-teal-50 flex items-center justify-center mb-3">
            <CreditCard className="h-5 w-5 text-teal-600" />
          </div>
          <div className="text-xs font-semibold text-slate-500">خطط الاشتراك</div>
          <div className="text-2xl font-extrabold text-slate-900 mt-1">{plans.length}</div>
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
        {spaces && spaces.items.length > 0 ? (
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-right">
              <thead className="text-xs text-slate-500 border-b border-slate-200">
                <tr>
                  <th className="py-2.5 px-3">#</th>
                  <th className="py-2.5 px-3">الاسم</th>
                  <th className="py-2.5 px-3">الحالة</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {spaces.items.map((s) => (
                  <tr key={s.teacherSpaceId}>
                    <td className="py-3 px-3 font-bold text-slate-600">{s.teacherSpaceId}</td>
                    <td className="py-3 px-3 font-bold text-slate-900">{s.name}</td>
                    <td className="py-3 px-3">
                      <span className="px-2.5 py-0.5 rounded-full text-xs font-bold bg-emerald-50 text-emerald-700">
                        {s.status}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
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
    <AppShell title="لوحة إدارة المنصة" subtitle="إدارة المعلمين والخطط والعمولات" navItems={navItems}>
      <Routes>
        <Route index element={<AdminOverview />} />
        <Route path="spaces" element={<AdminSpacesPage />} />
        <Route path="plans" element={<AdminPlansPage />} />
        <Route path="commissions" element={<AdminCommissionsPage />} />
        <Route path="preservation" element={<AdminPreservationPage />} />
        <Route path="academic" element={<AdminAcademicPage />} />
        <Route path="roles" element={<AdminRolesPage />} />
        <Route path="profile" element={<ProfilePage />} />
      </Routes>
    </AppShell>
  );
}
