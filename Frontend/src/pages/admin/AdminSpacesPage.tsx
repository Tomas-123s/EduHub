import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { Course, PagedResult, SpaceBlockingReason, TeacherSpace, TeacherSpaceAdminOverview, TeacherUsageStatement } from '../../types/api';

export function AdminSpacesPage() {
  const [searchParams] = useSearchParams();
  const requestedSpaceId = Number(searchParams.get('spaceId'));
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
  const [teacherStages, setTeacherStages] = useState<string[]>([]);
  const [teacherAvailableSubjects, setTeacherAvailableSubjects] = useState<string[]>([]);
  const [teacherSubjectName, setTeacherSubjectName] = useState('');
  const [teacherInviteLink, setTeacherInviteLink] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [spaceOverview, setSpaceOverview] = useState<TeacherSpaceAdminOverview | null>(null);
  const [spaceCourses, setSpaceCourses] = useState<Course[]>([]);
  const [usageStatements, setUsageStatements] = useState<TeacherUsageStatement[]>([]);
  const [overviewLoading, setOverviewLoading] = useState(false);
  const [overviewError, setOverviewError] = useState('');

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

  useEffect(() => {
    if (teacherStages.length === 0) {
      setTeacherAvailableSubjects([]);
      setTeacherSubjectName('');
      return;
    }
    const query = teacherStages.map((s) => `stages=${encodeURIComponent(s)}`).join('&');
    let active = true;
    void apiRequest<string[]>(`/api/teaching-subjects?${query}`)
      .then((list) => {
        if (!active) return;
        setTeacherAvailableSubjects(list);
        setTeacherSubjectName((prev) => (list.includes(prev) ? prev : ''));
      })
      .catch(() => {
        if (!active) return;
        setTeacherAvailableSubjects([]);
        setTeacherSubjectName('');
      });
    return () => {
      active = false;
    };
  }, [teacherStages]);

  async function handleSelect(spaceId: number) {
    setSelectedSpaceId(spaceId);
    setOverviewLoading(true);
    setOverviewError('');
    const [reasonResult, accountResult, overviewResult, coursesResult, statementsResult] = await Promise.allSettled([
      apiRequest<SpaceBlockingReason[]>(`/api/teacher-spaces/${spaceId}/blocking-reasons`),
      apiRequest<{ merchantAccountId: string; isActive: boolean }>(`/api/admin/teacher-spaces/${spaceId}/payment-account`),
      apiRequest<TeacherSpaceAdminOverview>(`/api/teacher-spaces/${spaceId}/admin-overview`),
      apiRequest<PagedResult<Course>>(`/api/teacher-spaces/${spaceId}/courses?pageNumber=1&pageSize=100`),
      apiRequest<TeacherUsageStatement[]>(`/api/teacher-spaces/${spaceId}/usage-statements`),
    ]);
    setReasons(reasonResult.status === 'fulfilled' ? reasonResult.value : []);
    setSpaceOverview(overviewResult.status === 'fulfilled' ? overviewResult.value : null);
    setSpaceCourses(coursesResult.status === 'fulfilled' ? coursesResult.value.items : []);
    setUsageStatements(statementsResult.status === 'fulfilled' ? statementsResult.value : []);
    if (overviewResult.status === 'rejected' || coursesResult.status === 'rejected' || statementsResult.status === 'rejected') {
      setOverviewError('تعذر تحميل بعض بيانات المساحة. تحقق من اتصال الـ API وصلاحيات المدير.');
    }
    setOverviewLoading(false);
    if (accountResult.status === 'fulfilled') {
      setPaymobMerchantId(accountResult.value.merchantAccountId);
      setPaymobAccountActive(accountResult.value.isActive);
    } else {
      setPaymobMerchantId('');
      setPaymobAccountActive(true);
    }
  }

  useEffect(() => {
    if (Number.isSafeInteger(requestedSpaceId) && requestedSpaceId > 0 && selectedSpaceId !== requestedSpaceId) {
      void handleSelect(requestedSpaceId);
    }
  }, [requestedSpaceId, selectedSpaceId]);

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
    if (teacherStages.length === 0 || !teacherSubjectName.trim()) {
      setError('يجب اختيار مرحلة دراسية واحدة على الأقل ومادة واحدة.');
      return;
    }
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
            subjectName: teacherSubjectName.trim(),
            stages: teacherStages,
          }),
        },
      );
      setTeacherName('');
      setTeacherPhone('');
      setTeacherEmail('');
      setTeacherPassword('');
      setTeacherStages([]);
      setTeacherAvailableSubjects([]);
      setTeacherSubjectName('');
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
        <div className="space-y-2 rounded-xl border border-slate-200 bg-slate-50/70 p-4">
          <div className="text-xs font-bold text-slate-700">المراحل التي يدرّسها المعلم (تُحدد عند إنشاء الحساب فقط)</div>
          <div className="flex flex-wrap gap-2">
            {[
              { value: 'Primary', label: 'ابتدائي' },
              { value: 'Preparatory', label: 'إعدادي' },
              { value: 'Secondary', label: 'ثانوي' },
            ].map((stage) => {
              const checked = teacherStages.includes(stage.value);
              return (
                <label
                  key={stage.value}
                  className={`flex cursor-pointer items-center gap-2 rounded-xl border px-3.5 py-1.5 text-sm font-bold ${
                    checked
                      ? 'border-blue-500 bg-blue-50 text-blue-700'
                      : 'border-slate-300 bg-white text-slate-600'
                  }`}
                >
                  <input
                    type="checkbox"
                    checked={checked}
                    onChange={() =>
                      setTeacherStages((prev) =>
                        prev.includes(stage.value)
                          ? prev.filter((item) => item !== stage.value)
                          : [...prev, stage.value],
                      )
                    }
                  />
                  {stage.label}
                </label>
              );
            })}
          </div>
          <div className="pt-2">
            <label className="block text-xs font-bold text-slate-700 mb-1">المادة الدراسية</label>
            <select
              required
              disabled={teacherStages.length === 0 || teacherAvailableSubjects.length === 0}
              value={teacherSubjectName}
              onChange={(e) => setTeacherSubjectName(e.target.value)}
              className="w-full sm:w-80 rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm disabled:opacity-60"
            >
              <option value="">
                {teacherStages.length === 0 ? 'اختر المرحلة الدراسية أولًا' : 'اختر المادة'}
              </option>
              {teacherAvailableSubjects.map((subject) => (
                <option key={subject} value={subject}>
                  {subject}
                </option>
              ))}
            </select>
          </div>
        </div>
        <button
          type="submit"
          disabled={teacherStages.length === 0 || !teacherSubjectName.trim()}
          className="rounded-xl bg-blue-600 text-white px-5 py-2 text-sm font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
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
                    <Link to={`/admin/spaces/${s.teacherSpaceId}`} className="ml-3 text-xs font-bold text-blue-600 hover:underline">
                      فتح المساحة
                    </Link>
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
          <section className="lg:col-span-2 rounded-2xl border border-slate-200 bg-white p-6 space-y-5">
            <div>
              <h2 className="text-lg font-extrabold text-slate-900">ملخص المساحة #{selectedSpaceId}</h2>
              <p className="mt-1 text-xs text-slate-500">الأعداد للعضويات والتسجيلات النشطة. المستحقات تجمع رسوم الفيديو غير المفوترة وكشوف الفيديو غير المسددة.</p>
            </div>
            {overviewError && <p className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{overviewError}</p>}
            {overviewLoading ? <p className="py-8 text-center text-sm text-slate-500">جارٍ تحميل تفاصيل المساحة...</p> : spaceOverview && <>
              <div className="grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-6">
                <div className="rounded-xl bg-blue-50 p-4"><div className="text-xs text-slate-600">طلاب المساحة النشطون</div><strong className="mt-1 block text-2xl text-blue-700">{spaceOverview.activeStudentMembers}</strong></div>
                <div className="rounded-xl bg-emerald-50 p-4"><div className="text-xs text-slate-600">تسجيلات أونلاين نشطة</div><strong className="mt-1 block text-2xl text-emerald-700">{spaceOverview.activeOnlineEnrollments}</strong></div>
                <div className="rounded-xl bg-amber-50 p-4"><div className="text-xs text-slate-600">تسجيلات أوفلاين نشطة</div><strong className="mt-1 block text-2xl text-amber-700">{spaceOverview.activeOfflineEnrollments}</strong></div>
                <div className="rounded-xl bg-indigo-50 p-4"><div className="text-xs text-slate-600">الكورسات المنشورة</div><strong className="mt-1 block text-2xl text-indigo-700">{spaceOverview.publishedCourseCount} / {spaceOverview.courseCount}</strong></div>
                <div className="rounded-xl bg-rose-50 p-4"><div className="text-xs text-slate-600">رسوم فيديو غير مفوترة</div><strong className="mt-1 block text-lg text-rose-700">{spaceOverview.unbilledVideoFeesAmount.toFixed(2)} ج.م</strong></div>
                <div className="rounded-xl bg-rose-50 p-4"><div className="text-xs text-slate-600">كشوف فيديو غير مسددة</div><strong className="mt-1 block text-lg text-rose-700">{spaceOverview.outstandingUsageStatementAmount.toFixed(2)} ج.م</strong><span className="text-xs text-slate-500">{spaceOverview.outstandingUsageStatementCount} كشف</span></div>
              </div>
              <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm font-extrabold text-rose-800">
                إجمالي رسوم الفيديو المستحقة أو غير المفوترة: {(spaceOverview.unbilledVideoFeesAmount + spaceOverview.outstandingUsageStatementAmount).toFixed(2)} جنيه
              </div>
            </>}
            <div className="grid gap-5 lg:grid-cols-2">
              <div>
                <h3 className="mb-3 font-extrabold text-slate-900">كورسات المساحة ({spaceCourses.length})</h3>
                {spaceCourses.length ? <div className="space-y-2">{spaceCourses.map((course) => <div key={course.courseId} className="flex items-center justify-between gap-3 rounded-xl border border-slate-200 p-3">
                  <div className="min-w-0"><div className="truncate text-sm font-bold text-slate-800">{course.title}</div><div className="text-xs text-slate-500">#{course.courseId} · {course.isPublished ? 'منشور' : 'مسودة'}</div></div>
                  <span className="shrink-0 text-sm font-bold text-blue-700">{course.originalPrice.toFixed(2)} ج.م</span>
                </div>)}</div> : <p className="text-sm text-slate-500">لا توجد كورسات في المساحة.</p>}
              </div>
              <div>
                <h3 className="mb-3 font-extrabold text-slate-900">كشوف رسوم الفيديو</h3>
                {usageStatements.length ? <div className="space-y-2">{usageStatements.map((statement) => <div key={statement.teacherUsageStatementId} className="flex items-center justify-between gap-3 rounded-xl border border-slate-200 p-3 text-sm">
                  <div><div className="font-bold text-slate-800">كشف {statement.billingMonth}/{statement.billingYear}</div><div className="text-xs text-slate-500">الحالة: {statement.status}</div></div>
                  <span className="font-bold text-slate-700">{statement.totalVideoFeeAmount.toFixed(2)} ج.م</span>
                </div>)}</div> : <p className="text-sm text-slate-500">لا توجد كشوف رسوم فيديو بعد.</p>}
              </div>
            </div>
          </section>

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
