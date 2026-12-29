import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Loader2, UserPlus } from 'lucide-react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { PersonLookupResult, Role, SpaceMember, TeacherSpace } from '../../types/api';

const SPACE_PERMISSION_KEYS = [
  'courses.manage',
  'content.manage',
  'videos.manage',
  'enrollments.manage',
  'payments.review',
  'discounts.manage',
  'assessments.manage',
  'assessments.grade',
  'posts.manage',
  'members.manage',
];

interface Props {
  space: TeacherSpace | null;
}

export function TeacherMembersPage({ space }: Props) {
  const [members, setMembers] = useState<SpaceMember[]>([]);
  const [personId, setPersonId] = useState('');
  const [personSearch, setPersonSearch] = useState('');
  const [studentSuggestions, setStudentSuggestions] = useState<PersonLookupResult[]>([]);
  const [memberRoles, setMemberRoles] = useState<Role[]>([]);
  const [showStudentSuggestions, setShowStudentSuggestions] = useState(false);
  const [roleId, setRoleId] = useState('');
  const [overrideMemberId, setOverrideMemberId] = useState('');
  const [overridePermissionId, setOverridePermissionId] = useState('');
  const [overrideEffect, setOverrideEffect] = useState<'Allow' | 'Deny'>('Allow');
  const [assistantName, setAssistantName] = useState('');
  const [assistantPhone, setAssistantPhone] = useState('');
  const [assistantEmail, setAssistantEmail] = useState('');
  const [assistantPassword, setAssistantPassword] = useState('');
  const [assistantInviteLink, setAssistantInviteLink] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    if (!space) return;
    setLoading(true);
    try {
      const data = await apiRequest<SpaceMember[]>(
        `/api/teacher-spaces/${space.teacherSpaceId}/members`,
      );
      setMembers(data);
      const roles = await apiRequest<Role[]>(`/api/teacher-spaces/${space.teacherSpaceId}/members/roles`);
      const availableRoles = roles.filter((role) => role.name === 'Student' || role.name === 'Assistant');
      setMemberRoles(availableRoles);
      if (!roleId && availableRoles[0]) setRoleId(String(availableRoles[0].roleId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الأعضاء.');
    } finally {
      setLoading(false);
    }
  }, [roleId, space]);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    if (!space || !showStudentSuggestions || personSearch.trim().length === 0) {
      setStudentSuggestions([]);
      return;
    }

    const timer = window.setTimeout(() => {
      const query = encodeURIComponent(personSearch.trim());
      void apiRequest<PersonLookupResult[]>(
        `/api/teacher-spaces/${space.teacherSpaceId}/members/lookup-students?search=${query}`,
      ).then(setStudentSuggestions).catch(() => setStudentSuggestions([]));
    }, 250);

    return () => window.clearTimeout(timer);
  }, [personSearch, showStudentSuggestions, space]);

  async function handleAddMember(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    if (!personId) {
      setError('اختار الطالب من الاقتراحات عشان نستخدم رقمه الصحيح.');
      return;
    }
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/teacher-spaces/${space.teacherSpaceId}/members`, {
        method: 'POST',
        body: JSON.stringify({ personId: Number(personId), roleId: Number(roleId) }),
      });
      setPersonId('');
      setPersonSearch('');
      setStudentSuggestions([]);
      setRoleId('');
      setSuccess('تم إضافة العضو للمساحة.');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة العضو.');
    }
  }

  async function handleEndMember(spaceMemberId: number) {
    if (!space) return;
    setError('');
    try {
      await apiRequest(`/api/teacher-spaces/${space.teacherSpaceId}/members/${spaceMemberId}/end`, {
        method: 'POST',
        body: JSON.stringify({ newStatus: 'Removed' }),
      });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنهاء العضوية.');
    }
  }

  async function handleOverride(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(
        `/api/teacher-spaces/${space.teacherSpaceId}/members/${Number(overrideMemberId)}/permissions`,
        {
          method: 'POST',
          body: JSON.stringify({
            permissionId: Number(overridePermissionId),
            effect: overrideEffect,
          }),
        },
      );
      setSuccess('تم حفظ استثناء الصلاحية بنجاح.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ استثناء الصلاحية.');
    }
  }

  if (!space) {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-6 text-sm text-slate-600">
        أنشئ مساحتك التعليمية أولًا من تبويب «نظرة عامة».
      </div>
    );
  }

  async function handleCreateAssistant(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    setError('');
    setSuccess('');
    try {
      const created = await apiRequest<{ spaceMemberId: number; loginPhone: string }>(
        `/api/teacher-spaces/${space.teacherSpaceId}/members/assistant`,
        {
          method: 'POST',
          body: JSON.stringify({
            fullName: assistantName.trim(),
            phone: assistantPhone.trim(),
            email: assistantEmail.trim() ? assistantEmail.trim() : null,
            password: assistantPassword,
          }),
        },
      );
      setAssistantName('');
      setAssistantPhone('');
      setAssistantEmail('');
      setAssistantPassword('');
      setSuccess(
        `تم إنشاء حساب المساعد وإضافته للمساحة (هاتف: ${created.loginPhone} • SpaceMemberId: #${created.spaceMemberId}).`,
      );
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء حساب المساعد.');
    }
  }

  async function handleGenerateAssistantInvite() {
    if (!space) return;
    setError('');
    setSuccess('');
    try {
      const res = await apiRequest<{ invitePath: string }>(
        `/api/invites/assistant/${space.teacherSpaceId}`,
        {
          method: 'POST',
          body: JSON.stringify({ expiryHours: 72 }),
        },
      );
      const fullUrl = `${window.location.origin}${res.invitePath}`;
      setAssistantInviteLink(fullUrl);
      setSuccess('تم إنشاء رابط دعوة المساعد (صالح لمدة 72 ساعة ويُستخدم مرة واحدة).');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء رابط الدعوة.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h2 className="text-lg font-extrabold text-slate-900">دعوة مساعد عبر رابط خاص</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              أنشئ رابطًا لمرة واحدة وأرسله للمساعد لينشئ حسابه وينضم تلقائيًا لمساحتك (بدون صلاحيات افتراضية).
            </p>
          </div>
          <button
            type="button"
            onClick={() => void handleGenerateAssistantInvite()}
            className="rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            إنشاء رابط دعوة مساعد
          </button>
        </div>
        {assistantInviteLink && (
          <div className="flex flex-col sm:flex-row gap-2 pt-1">
            <input
              type="text"
              readOnly
              value={assistantInviteLink}
              dir="ltr"
              className="flex-1 rounded-xl border border-slate-300 bg-slate-50 px-3.5 py-2 text-xs font-mono"
            />
            <button
              type="button"
              onClick={() => {
                void navigator.clipboard.writeText(assistantInviteLink);
                setSuccess('تم نسخ رابط دعوة المساعد.');
              }}
              className="rounded-xl bg-slate-900 text-white px-4 py-2 text-xs font-bold hover:bg-slate-800 cursor-pointer"
            >
              نسخ الرابط
            </button>
          </div>
        )}
      </div>

      <form
        onSubmit={handleCreateAssistant}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900 flex items-center gap-2">
          <UserPlus className="h-5 w-5 text-teal-600" />
          إنشاء حساب مساعد جديد وإضافته للمساحة
        </h2>
        <p className="text-xs text-slate-500">
          يتم ربط المساعد بمساحتك بدون أي صلاحيات افتراضية، ويمكنك بعدها منحه أو منعه صلاحيات محددة بالأسفل.
        </p>
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          <input
            type="text"
            required
            value={assistantName}
            onChange={(e) => setAssistantName(e.target.value)}
            placeholder="الاسم الكامل للمساعد"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="tel"
            required
            value={assistantPhone}
            onChange={(e) => setAssistantPhone(e.target.value)}
            placeholder="رقم الهاتف"
            dir="ltr"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="email"
            value={assistantEmail}
            onChange={(e) => setAssistantEmail(e.target.value)}
            placeholder="البريد الإلكتروني (اختياري)"
            dir="ltr"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="password"
            required
            value={assistantPassword}
            onChange={(e) => setAssistantPassword(e.target.value)}
            placeholder="كلمة المرور"
            dir="ltr"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
        </div>
        <button
          type="submit"
          className="rounded-xl bg-teal-600 text-white px-5 py-2 text-sm font-bold hover:bg-teal-700 cursor-pointer"
        >
          إنشاء حساب المساعد
        </button>
      </form>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <form
          onSubmit={handleAddMember}
          className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
        >
          <h2 className="text-lg font-extrabold text-slate-900 flex items-center gap-2">
            <UserPlus className="h-5 w-5 text-blue-600" />
            إضافة طالب أو مساعد للمساحة
          </h2>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div className="relative">
              <input
                type="text"
                required
                value={personSearch}
                onFocus={() => setShowStudentSuggestions(true)}
                onChange={(e) => {
                  setPersonSearch(e.target.value);
                  setPersonId('');
                  setShowStudentSuggestions(true);
                }}
                placeholder="ابحث عن الطالب بالاسم أو PersonId"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
              />
              {showStudentSuggestions && studentSuggestions.length > 0 && (
                <div className="absolute z-20 mt-1 max-h-56 w-full overflow-auto rounded-xl border border-slate-200 bg-white shadow-lg">
                  {studentSuggestions.map((student) => (
                    <button
                      key={student.personId}
                      type="button"
                      onClick={() => {
                        setPersonId(String(student.personId));
                        setPersonSearch(student.fullName);
                        setShowStudentSuggestions(false);
                        setStudentSuggestions([]);
                      }}
                      className="flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-right text-sm hover:bg-blue-50"
                    >
                      <span className="font-semibold">{student.fullName}</span>
                      <span className="shrink-0 text-xs text-slate-500">ID: {student.personId}</span>
                    </button>
                  ))}
                </div>
              )}
              <input type="hidden" required value={personId} />
            </div>
            <select
              required
              value={roleId}
              onChange={(e) => setRoleId(e.target.value)}
              className="rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
            >
              <option value="">اختار نوع العضو</option>
              {memberRoles.map((role) => (
                <option key={role.roleId} value={role.roleId}>{role.name}</option>
              ))}
            </select>
          </div>
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            إضافة العضو
          </button>
        </form>

        <form
          onSubmit={handleOverride}
          className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
        >
          <h2 className="text-lg font-extrabold text-slate-900">صلاحيات المساعد (Allow / Deny)</h2>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <input
              type="number"
              required
              value={overrideMemberId}
              onChange={(e) => setOverrideMemberId(e.target.value)}
              placeholder="SpaceMemberId"
              className="rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-blue-600"
            />
            <input
              type="number"
              required
              value={overridePermissionId}
              onChange={(e) => setOverridePermissionId(e.target.value)}
              placeholder="PermissionId"
              className="rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-blue-600"
            />
            <select
              value={overrideEffect}
              onChange={(e) => setOverrideEffect(e.target.value as 'Allow' | 'Deny')}
              className="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
            >
              <option value="Allow">سماح (Allow)</option>
              <option value="Deny">منع (Deny)</option>
            </select>
          </div>
          <p className="text-xs text-slate-500">
            المفاتيح المتاحة: {SPACE_PERMISSION_KEYS.join(' • ')}
          </p>
          <button
            type="submit"
            className="rounded-xl bg-teal-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-teal-700 cursor-pointer"
          >
            حفظ الصلاحية
          </button>
        </form>
      </div>

      <div className="bg-white rounded-2xl border border-slate-200 p-6">
        <h3 className="text-base font-extrabold text-slate-900 mb-4">الأعضاء الحاليون والسابقون</h3>
        {loading ? (
          <div className="flex items-center justify-center py-6 gap-2 text-slate-500">
            <Loader2 className="h-5 w-5 animate-spin" />
            جارٍ التحميل...
          </div>
        ) : members.length === 0 ? (
          <p className="text-sm text-slate-500">لا يوجد أعضاء مسجلون بعد.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-right">
              <thead className="text-xs text-slate-500 border-b border-slate-200">
                <tr>
                  <th className="py-2.5 px-3">SpaceMemberId</th>
                  <th className="py-2.5 px-3">PersonId</th>
                  <th className="py-2.5 px-3">RoleId</th>
                  <th className="py-2.5 px-3">الحالة</th>
                  <th className="py-2.5 px-3">إجراء</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {members.map((m) => (
                  <tr key={m.spaceMemberId}>
                    <td className="py-3 px-3 font-bold">{m.spaceMemberId}</td>
                    <td className="py-3 px-3">{m.personId}</td>
                    <td className="py-3 px-3">{m.roleId}</td>
                    <td className="py-3 px-3">
                      <StatusBadge status={m.status} />
                    </td>
                    <td className="py-3 px-3">
                      {m.status === 'Active' && (
                        <button
                          type="button"
                          onClick={() => void handleEndMember(m.spaceMemberId)}
                          className="text-xs font-bold text-rose-600 hover:underline cursor-pointer"
                        >
                          إنهاء العضوية
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
