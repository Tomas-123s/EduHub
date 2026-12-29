import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { PagedResult, SpaceBlockingReason, TeacherSpace } from '../../types/api';

export function AdminSpacesPage() {
  const [spaces, setSpaces] = useState<PagedResult<TeacherSpace> | null>(null);
  const [spaceSearch, setSpaceSearch] = useState('');
  const [selectedSpaceId, setSelectedSpaceId] = useState<number | null>(null);
  const [reasons, setReasons] = useState<SpaceBlockingReason[]>([]);
  const [reasonType, setReasonType] = useState('UnpaidCommission');
  const [details, setDetails] = useState('');
  const [limitType, setLimitType] = useState('MaxStudents');
  const [overrideMode, setOverrideMode] = useState<'Limit' | 'Unlimited'>('Limit');
  const [overrideValue, setOverrideValue] = useState('500');
  const [paymobMerchantId, setPaymobMerchantId] = useState('');
  const [paymobAccountActive, setPaymobAccountActive] = useState(true);
  const [teacherName, setTeacherName] = useState('');
  const [teacherPhone, setTeacherPhone] = useState('');
  const [teacherEmail, setTeacherEmail] = useState('');
  const [teacherPassword, setTeacherPassword] = useState('');
  const [teacherInviteLink, setTeacherInviteLink] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const loadSpaces = useCallback(async (search: string) => {
    try {
      const query = new URLSearchParams({ pageNumber: '1', pageSize: '50' });
      if (search.trim()) query.set('search', search.trim());
      const data = await apiRequest<PagedResult<TeacherSpace>>(
        `/api/teacher-spaces?${query.toString()}`,
      );
      setSpaces(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل المساحات.');
    }
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadSpaces(spaceSearch), 250);
    return () => window.clearTimeout(timer);
  }, [loadSpaces, spaceSearch]);

  async function handleSelect(spaceId: number) {
    setSelectedSpaceId(spaceId);
    const [reasonResult, accountResult] = await Promise.allSettled([
      apiRequest<SpaceBlockingReason[]>(`/api/teacher-spaces/${spaceId}/blocking-reasons`),
      apiRequest<{ merchantAccountId: string; isActive: boolean }>(`/api/admin/teacher-spaces/${spaceId}/payment-account`),
    ]);
    setReasons(reasonResult.status === 'fulfilled' ? reasonResult.value : []);
    if (accountResult.status === 'fulfilled') {
      setPaymobMerchantId(accountResult.value.merchantAccountId);
      setPaymobAccountActive(accountResult.value.isActive);
    } else {
      setPaymobMerchantId('');
      setPaymobAccountActive(true);
    }
  }

  async function handleSavePaymobAccount(e: FormEvent) {
    e.preventDefault();
    if (!selectedSpaceId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/admin/teacher-spaces/${selectedSpaceId}/payment-account`, {
        method: 'PUT',
        body: JSON.stringify({ merchantAccountId: paymobMerchantId.trim(), isActive: paymobAccountActive }),
      });
      setSuccess('تم حفظ حساب Paymob المرتبط بالمدرس.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ حساب Paymob.');
    }
  }

  async function handleAddReason(e: FormEvent) {
    e.preventDefault();
    if (!selectedSpaceId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/teacher-spaces/${selectedSpaceId}/blocking-reasons`, {
        method: 'POST',
        body: JSON.stringify({
          reasonType,
          details: details.trim() || null,
        }),
      });
      setDetails('');
      setSuccess('تم إضافة سبب حظر للمساحة.');
      await handleSelect(selectedSpaceId);
      await loadSpaces(spaceSearch);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة سبب الحظر.');
    }
  }

  async function handleResolve(reasonId: number) {
    if (!selectedSpaceId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/teacher-spaces/blocking-reasons/${reasonId}/resolve`, {
        method: 'POST',
        body: JSON.stringify({ newStatus: 'Resolved', resolutionNote: 'تم الحل بواسطة الإدارة' }),
      });
      setSuccess('تم حل سبب الحظر.');
      await handleSelect(selectedSpaceId);
      await loadSpaces(spaceSearch);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حل سبب الحظر.');
    }
  }

  async function handleQuotaOverride(e: FormEvent) {
    e.preventDefault();
    if (!selectedSpaceId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/admin/teacher-spaces/${selectedSpaceId}/quota-override`, {
        method: 'PUT',
        body: JSON.stringify({
          limitType,
          overrideMode,
          overrideValue: overrideMode === 'Unlimited' ? null : Number(overrideValue),
        }),
      });
      setSuccess('تم حفظ تعديل الحصة (Quota Override).');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ تعديل الحصة.');
    }
  }

  async function handleCreateTeacher(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      const created = await apiRequest<{ personId: number; loginPhone: string }>(
        '/api/auth/admin/teachers',
        {
          method: 'POST',
          body: JSON.stringify({
            fullName: teacherName.trim(),
            phone: teacherPhone.trim(),
            email: teacherEmail.trim() ? teacherEmail.trim() : null,
            password: teacherPassword,
          }),
        },
      );
      setTeacherName('');
      setTeacherPhone('');
      setTeacherEmail('');
      setTeacherPassword('');
      setSuccess(`تم إنشاء حساب المعلم بنجاح (هاتف: ${created.loginPhone} • PersonId: #${created.personId}).`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء حساب المعلم.');
    }
  }

  async function handleGenerateTeacherInvite() {
    setError('');
    setSuccess('');
    try {
      const res = await apiRequest<{ invitePath: string }>('/api/invites/teacher', {
        method: 'POST',
        body: JSON.stringify({ expiryHours: 72 }),
      });
      const fullUrl = `${window.location.origin}${res.invitePath}`;
      setTeacherInviteLink(fullUrl);
      setSuccess('تم إنشاء رابط دعوة المعلم (صالح لمدة 72 ساعة ويُستخدم مرة واحدة).');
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
            <h2 className="text-lg font-extrabold text-slate-900">دعوة معلم عبر رابط خاص</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              أنشئ رابطًا لمرة واحدة وأرسله للمعلم ليقوم بإنشاء حسابه بنفسه.
            </p>
          </div>
          <button
            type="button"
            onClick={() => void handleGenerateTeacherInvite()}
            className="rounded-xl bg-teal-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-teal-700 cursor-pointer"
          >
            إنشاء رابط دعوة معلم
          </button>
        </div>
        {teacherInviteLink && (
          <div className="flex flex-col sm:flex-row gap-2 pt-1">
            <input
              type="text"
              readOnly
              value={teacherInviteLink}
              dir="ltr"
              className="flex-1 rounded-xl border border-slate-300 bg-slate-50 px-3.5 py-2 text-xs font-mono"
            />
            <button
              type="button"
              onClick={() => {
                void navigator.clipboard.writeText(teacherInviteLink);
                setSuccess('تم نسخ رابط دعوة المعلم.');
              }}
              className="rounded-xl bg-slate-900 text-white px-4 py-2 text-xs font-bold hover:bg-slate-800 cursor-pointer"
            >
              نسخ الرابط
            </button>
          </div>
        )}
      </div>

      <form
        onSubmit={handleCreateTeacher}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">إنشاء حساب معلم جديد (للأدمن فقط)</h2>
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          <input
            type="text"
            required
            value={teacherName}
            onChange={(e) => setTeacherName(e.target.value)}
            placeholder="الاسم الكامل للمعلم"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="tel"
            required
            value={teacherPhone}
            onChange={(e) => setTeacherPhone(e.target.value)}
            placeholder="رقم الهاتف"
            dir="ltr"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="email"
            value={teacherEmail}
            onChange={(e) => setTeacherEmail(e.target.value)}
            placeholder="البريد الإلكتروني (اختياري)"
            dir="ltr"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="password"
            required
            value={teacherPassword}
            onChange={(e) => setTeacherPassword(e.target.value)}
            placeholder="كلمة المرور"
            dir="ltr"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
        </div>
        <button
          type="submit"
          className="rounded-xl bg-blue-600 text-white px-5 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
        >
          إنشاء حساب المعلم
        </button>
      </form>

      <div className="bg-white rounded-2xl border border-slate-200 p-6">
        <h2 className="text-lg font-extrabold text-slate-900 mb-4">مساحات المعلمين</h2>
        <input
          type="search"
          value={spaceSearch}
          onChange={(event) => setSpaceSearch(event.target.value)}
          placeholder="ابحث باسم المدرس أو المساحة أو بالـ ID"
          className="mb-4 w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
        />
        <div className="overflow-x-auto">
          <table className="w-full text-sm text-right">
            <thead className="text-xs text-slate-500 border-b border-slate-200">
              <tr>
                <th className="py-2.5 px-3">#</th>
                <th className="py-2.5 px-3">الاسم</th>
                <th className="py-2.5 px-3">المالك</th>
                <th className="py-2.5 px-3">الحالة</th>
                <th className="py-2.5 px-3">إدارة</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {(spaces?.items ?? []).map((s) => (
                <tr key={s.teacherSpaceId}>
                  <td className="py-3 px-3 font-bold">{s.teacherSpaceId}</td>
                  <td className="py-3 px-3 font-bold text-slate-900">{s.name}</td>
                  <td className="py-3 px-3">
                    <span className="block">{s.ownerFullName ?? '—'}</span>
                    <span className="text-xs text-slate-500">PersonId: {s.ownerPersonId}</span>
                  </td>
                  <td className="py-3 px-3">
                    <StatusBadge status={s.status} />
                  </td>
                  <td className="py-3 px-3">
                    <button
                      type="button"
                      onClick={() => void handleSelect(s.teacherSpaceId)}
                      className="text-xs font-bold text-blue-600 hover:underline cursor-pointer"
                    >
                      تفاصيل / حظر / حصص
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {selectedSpaceId && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
            <h3 className="text-base font-extrabold text-slate-900">
              أسباب حظر المساحة #{selectedSpaceId}
            </h3>
            <form onSubmit={handleAddReason} className="space-y-3">
              <select
                value={reasonType}
                onChange={(e) => setReasonType(e.target.value)}
                className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
              >
                <option value="UnpaidCommission">عمولة غير مدفوعة</option>
                <option value="ExpiredSubscription">اشتراك منتهٍ</option>
                <option value="UnpaidPreservation">رسوم حفظ سنوي غير مدفوعة</option>
                <option value="ManualAdminBlock">حظر إداري يدوي</option>
              </select>
              <input
                type="text"
                value={details}
                onChange={(e) => setDetails(e.target.value)}
                placeholder="تفاصيل إضافية"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
              />
              <button
                type="submit"
                className="rounded-xl bg-rose-600 text-white px-4 py-2 text-sm font-bold hover:bg-rose-700 cursor-pointer"
              >
                إضافة سبب حظر
              </button>
            </form>

            <div className="space-y-2 pt-2">
              {reasons.map((r) => (
                <div
                  key={r.spaceBlockingReasonId}
                  className="rounded-xl border border-rose-200 bg-rose-50/60 p-3 flex items-center justify-between gap-2 text-xs"
                >
                  <div>
                    <div className="font-bold text-rose-800">{r.reasonType}</div>
                    {r.details && <div className="text-rose-700">{r.details}</div>}
                  </div>
                  <button
                    type="button"
                    onClick={() => void handleResolve(r.spaceBlockingReasonId)}
                    className="px-3 py-1 rounded-lg bg-emerald-600 text-white font-bold cursor-pointer"
                  >
                    حل السبب
                  </button>
                </div>
              ))}
            </div>
          </div>

          <form
            onSubmit={handleQuotaOverride}
            className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
          >
            <h3 className="text-base font-extrabold text-slate-900">
              تعديل الحصص (Quota Override) للمساحة #{selectedSpaceId}
            </h3>
            <select
              value={limitType}
              onChange={(e) => setLimitType(e.target.value)}
              className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
            >
              <option value="MaxStudents">MaxStudents</option>
              <option value="MaxCourses">MaxCourses</option>
              <option value="MaxVideos">MaxVideos</option>
              <option value="MaxStorageGB">MaxStorageGB</option>
            </select>
            <select
              value={overrideMode}
              onChange={(e) => setOverrideMode(e.target.value as 'Limit' | 'Unlimited')}
              className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
            >
              <option value="Limit">حد رقمي</option>
              <option value="Unlimited">غير محدود</option>
            </select>
            {overrideMode === 'Limit' && (
              <input
                type="number"
                min="0"
                value={overrideValue}
                onChange={(e) => setOverrideValue(e.target.value)}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            )}
            <button
              type="submit"
              className="rounded-xl bg-blue-600 text-white px-5 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
            >
              حفظ التعديل
            </button>
          </form>

          <form onSubmit={handleSavePaymobAccount} className="rounded-2xl border border-slate-200 bg-white p-6 space-y-4 lg:col-span-2">
            <h3 className="text-base font-extrabold text-slate-900">حساب تحصيل المدرس على Paymob</h3>
            <p className="text-sm text-slate-500">اكتب connected merchant ID الذي زودك به Paymob بعد ربط حساب المدرس.</p>
            <input
              required
              value={paymobMerchantId}
              onChange={(event) => setPaymobMerchantId(event.target.value)}
              dir="ltr"
              placeholder="Connected merchant ID"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm"
            />
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" checked={paymobAccountActive} onChange={(event) => setPaymobAccountActive(event.target.checked)} />
              الحساب نشط لاستقبال مدفوعات الطلاب
            </label>
            <button type="submit" className="rounded-xl bg-teal-600 px-5 py-2 text-sm font-bold text-white hover:bg-teal-700">
              حفظ حساب Paymob
            </button>
          </form>
        </div>
      )}
    </div>
  );
}
