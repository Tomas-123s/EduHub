import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { TeacherPlan, TeacherPlanDiscount } from '../../types/api';

export function AdminPlansPage() {
  const [plans, setPlans] = useState<TeacherPlan[]>([]);
  const [name, setName] = useState('');
  const [price, setPrice] = useState('500');
  const [durationMonths, setDurationMonths] = useState('1');
  const [maxOfflineStudents, setMaxOfflineStudents] = useState('');
  const [maxOnlineStudents, setMaxOnlineStudents] = useState('');
  const [onlineStudentFee, setOnlineStudentFee] = useState('0');
  const [onlineStudentFeeType, setOnlineStudentFeeType] = useState<'Fixed' | 'Percentage'>('Fixed');
  const [maxStorageGB, setMaxStorageGB] = useState('');
  const [maxCourses, setMaxCourses] = useState('');
  const [expandedPlanId, setExpandedPlanId] = useState<number | null>(null);
  const [discountsByPlan, setDiscountsByPlan] = useState<Record<number, TeacherPlanDiscount[]>>({});
  const [discountName, setDiscountName] = useState('');
  const [discountType, setDiscountType] = useState<'Fixed' | 'Percentage'>('Percentage');
  const [discountValue, setDiscountValue] = useState('10');
  const [usageMode, setUsageMode] = useState<'PerTeacherUses' | 'DateRange'>('PerTeacherUses');
  const [maxUsesPerTeacher, setMaxUsesPerTeacher] = useState('3');
  const [startsAt, setStartsAt] = useState('');
  const [expiresAt, setExpiresAt] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    try {
      const data = await apiRequest<TeacherPlan[]>('/api/plans');
      setPlans(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الخطط.');
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');

    const months = Number(durationMonths);
    const offline = maxOfflineStudents.trim() === '' ? null : Number(maxOfflineStudents);
    const online = maxOnlineStudents.trim() === '' ? null : Number(maxOnlineStudents);
    const totalStudents =
      offline !== null && online !== null ? offline + online : null;

    try {
      await apiRequest('/api/admin/plans', {
        method: 'POST',
        body: JSON.stringify({
          name: name.trim(),
          price: Number(price),
          durationDays: months * 30,
          durationMonths: months,
          maxStudents: totalStudents,
          maxOfflineStudents: offline,
          maxOnlineStudents: online,
          onlineStudentFee: Number(onlineStudentFee) || 0,
          onlineStudentFeeType,
          maxVideos: null,
          maxStorageGB: maxStorageGB.trim() === '' ? null : Number(maxStorageGB),
          maxCourses: maxCourses.trim() === '' ? null : Number(maxCourses),
          isActive: true,
        }),
      });
      setName('');
      setMaxOfflineStudents('');
      setMaxOnlineStudents('');
      setOnlineStudentFee('0');
      setOnlineStudentFeeType('Fixed');
      setMaxStorageGB('');
      setMaxCourses('');
      setSuccess('تم إنشاء الباقة بنجاح.');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الباقة.');
    }
  }

  async function handleToggle(plan: TeacherPlan) {
    setError('');
    try {
      await apiRequest(`/api/admin/plans/${plan.teacherPlanId}/active`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: !plan.isActive }),
      });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة الباقة.');
    }
  }

  async function toggleDiscounts(planId: number) {
    if (expandedPlanId === planId) {
      setExpandedPlanId(null);
      return;
    }

    setExpandedPlanId(planId);
    setError('');
    try {
      const data = await apiRequest<TeacherPlanDiscount[]>(`/api/admin/plans/${planId}/discounts`);
      setDiscountsByPlan((current) => ({ ...current, [planId]: data }));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل خصومات الباقة.');
    }
  }

  async function handleCreateDiscount(e: FormEvent) {
    e.preventDefault();
    if (expandedPlanId === null) return;
    setError('');
    setSuccess('');

    try {
      await apiRequest(`/api/admin/plans/${expandedPlanId}/discounts`, {
        method: 'POST',
        body: JSON.stringify({
          name: discountName.trim(),
          discountType,
          discountValue: Number(discountValue),
          usageMode,
          maxUsesPerTeacher: usageMode === 'PerTeacherUses' ? Number(maxUsesPerTeacher) : null,
          startsAt: usageMode === 'DateRange' ? new Date(startsAt).toISOString() : null,
          expiresAt: usageMode === 'DateRange' ? new Date(expiresAt).toISOString() : null,
          isActive: true,
        }),
      });
      setDiscountName('');
      setSuccess('تم إنشاء الخصم بنجاح.');
      const data = await apiRequest<TeacherPlanDiscount[]>(`/api/admin/plans/${expandedPlanId}/discounts`);
      setDiscountsByPlan((current) => ({ ...current, [expandedPlanId]: data }));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الخصم.');
    }
  }

  async function toggleDiscount(discount: TeacherPlanDiscount) {
    setError('');
    try {
      await apiRequest(`/api/admin/plan-discounts/${discount.teacherPlanDiscountId}`, {
        method: 'PUT',
        body: JSON.stringify({
          name: discount.name,
          discountType: discount.discountType,
          discountValue: discount.discountValue,
          usageMode: discount.usageMode,
          maxUsesPerTeacher: discount.maxUsesPerTeacher,
          startsAt: discount.startsAt,
          expiresAt: discount.expiresAt,
          isActive: !discount.isActive,
        }),
      });
      if (expandedPlanId !== null) {
        const data = await apiRequest<TeacherPlanDiscount[]>(`/api/admin/plans/${expandedPlanId}/discounts`);
        setDiscountsByPlan((current) => ({ ...current, [expandedPlanId]: data }));
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة الخصم.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleCreate}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-5"
      >
        <div>
          <h2 className="text-lg font-extrabold text-slate-900">إضافة باقة اشتراك جديدة</h2>
          <p className="text-xs text-slate-500 mt-0.5">
            الطلاب الأوفلاين بدون رسوم. اترك أي حد أقصى فارغًا ليكون غير محدود.
          </p>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <div className="lg:col-span-2">
            <label className="block text-xs font-bold text-slate-700 mb-1.5">اسم الباقة</label>
            <input
              type="text"
              required
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="مثال: الباقة الذهبية"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">سعر الباقة (ج.م)</label>
            <input
              type="number"
              min="0"
              step="0.01"
              required
              value={price}
              onChange={(e) => setPrice(e.target.value)}
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">المدة (بالشهور)</label>
            <input
              type="number"
              min="1"
              required
              value={durationMonths}
              onChange={(e) => setDurationMonths(e.target.value)}
              placeholder="عدد الشهور"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">
              طلاب أوفلاين (بدون رسوم)
            </label>
            <input
              type="number"
              min="0"
              value={maxOfflineStudents}
              onChange={(e) => setMaxOfflineStudents(e.target.value)}
              placeholder="فارغ = غير محدود"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">
              طلاب أونلاين مسموح بهم
            </label>
            <input
              type="number"
              min="0"
              value={maxOnlineStudents}
              onChange={(e) => setMaxOnlineStudents(e.target.value)}
              placeholder="فارغ = غير محدود"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">
              نوع رسوم الطالب الأونلاين
            </label>
            <select
              value={onlineStudentFeeType}
              onChange={(e) => setOnlineStudentFeeType(e.target.value as 'Fixed' | 'Percentage')}
              className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            >
              <option value="Fixed">مبلغ ثابت (ج.م)</option>
              <option value="Percentage">نسبة مئوية (%)</option>
            </select>
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">
              {onlineStudentFeeType === 'Percentage'
                ? 'نسبة رسوم كل طالب أونلاين (%)'
                : 'رسوم كل طالب أونلاين (ج.م)'}
            </label>
            <input
              type="number"
              min="0"
              max={onlineStudentFeeType === 'Percentage' ? '100' : undefined}
              step="0.01"
              required
              value={onlineStudentFee}
              onChange={(e) => setOnlineStudentFee(e.target.value)}
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">
              مساحة رفع الفيديوهات (GB)
            </label>
            <input
              type="number"
              min="0"
              step="0.01"
              value={maxStorageGB}
              onChange={(e) => setMaxStorageGB(e.target.value)}
              placeholder="مثال: 50"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1.5">
              الحد الأقصى للكورسات
            </label>
            <input
              type="number"
              min="0"
              value={maxCourses}
              onChange={(e) => setMaxCourses(e.target.value)}
              placeholder="فارغ = غير محدود"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
          </div>
        </div>

        <button
          type="submit"
          className="rounded-xl bg-blue-600 text-white px-6 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
        >
          حفظ الباقة
        </button>
      </form>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {plans.map((p) => {
          const months = p.durationMonths ?? Math.max(1, Math.ceil(p.durationDays / 30));
          return (
            <div
              key={p.teacherPlanId}
              className="bg-white rounded-2xl border border-slate-200 p-5 space-y-2.5"
            >
              <div className="flex items-center justify-between gap-2">
                <h3 className="font-extrabold text-slate-900">{p.name}</h3>
                <StatusBadge status={p.isActive ? 'Active' : 'Cancelled'} />
              </div>
              <p className="text-sm font-extrabold text-blue-600">
                {p.price} ج.م / {months} {months === 1 ? 'شهر' : 'شهور'}
              </p>
              <div className="text-xs text-slate-600 space-y-1 pt-1">
                <div>
                  • طلاب أوفلاين (مجاني):{' '}
                  <span className="font-bold text-slate-900">{p.maxOfflineStudents ?? '∞'}</span>
                </div>
                <div>
                  • طلاب أونلاين:{' '}
                  <span className="font-bold text-slate-900">{p.maxOnlineStudents ?? '∞'}</span>{' '}
                  (رسوم الطالب:{' '}
                  <span className="font-bold text-teal-600">
                    {p.onlineStudentFeeType === 'Percentage'
                      ? `${p.onlineStudentFee}%`
                      : `${p.onlineStudentFee} ج.م`}
                  </span>
                  )
                </div>
                <div>
                  • مساحة الفيديوهات:{' '}
                  <span className="font-bold text-slate-900">
                    {p.maxStorageGB !== null ? `${p.maxStorageGB} GB` : 'غير محدود'}
                  </span>
                </div>
                <div>
                  • الكورسات:{' '}
                  <span className="font-bold text-slate-900">{p.maxCourses ?? '∞'}</span>
                </div>
              </div>
              <button
                type="button"
                onClick={() => void handleToggle(p)}
                className="mt-2 px-3.5 py-1.5 rounded-lg bg-slate-100 text-slate-700 text-xs font-bold hover:bg-slate-200 cursor-pointer"
              >
                {p.isActive ? 'تعطيل الباقة' : 'تفعيل الباقة'}
              </button>
              <button
                type="button"
                onClick={() => void toggleDiscounts(p.teacherPlanId)}
                className="mt-2 mr-2 px-3.5 py-1.5 rounded-lg bg-blue-50 text-blue-700 text-xs font-bold hover:bg-blue-100 cursor-pointer"
              >
                {expandedPlanId === p.teacherPlanId ? 'إخفاء الخصومات' : 'إدارة الخصومات'}
              </button>

              {expandedPlanId === p.teacherPlanId && (
                <section className="mt-4 border-t border-slate-200 pt-4 space-y-4">
                  <h4 className="text-sm font-extrabold text-slate-900">خصومات هذه الباقة</h4>
                  <div className="space-y-2">
                    {(discountsByPlan[p.teacherPlanId] ?? []).map((discount) => (
                      <div key={discount.teacherPlanDiscountId} className="rounded-xl bg-slate-50 p-3 text-xs">
                        <div className="flex items-center justify-between gap-2">
                          <span className="font-bold text-slate-900">{discount.name}</span>
                          <button
                            type="button"
                            onClick={() => void toggleDiscount(discount)}
                            className="font-bold text-blue-700 hover:text-blue-900 cursor-pointer"
                          >
                            {discount.isActive ? 'تعطيل' : 'تفعيل'}
                          </button>
                        </div>
                        <p className="mt-1 text-slate-600">
                          {discount.discountType === 'Percentage'
                            ? `${discount.discountValue}% خصم`
                            : `${discount.discountValue} ج.م خصم`}
                          {' · '}
                          {discount.usageMode === 'PerTeacherUses'
                            ? `${discount.maxUsesPerTeacher} مرات لكل مدرس`
                            : `${new Date(discount.startsAt ?? '').toLocaleDateString('ar-EG')} حتى ${new Date(discount.expiresAt ?? '').toLocaleDateString('ar-EG')}`}
                        </p>
                      </div>
                    ))}
                    {(discountsByPlan[p.teacherPlanId] ?? []).length === 0 && (
                      <p className="text-xs text-slate-500">لا توجد خصومات مسجلة لهذه الباقة.</p>
                    )}
                  </div>

                  <form onSubmit={handleCreateDiscount} className="space-y-3 rounded-xl bg-blue-50/60 p-3">
                    <h5 className="text-xs font-extrabold text-slate-800">إضافة خصم</h5>
                    <input
                      required
                      value={discountName}
                      onChange={(e) => setDiscountName(e.target.value)}
                      placeholder="اسم العرض، مثل خصم رأس السنة"
                      className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-xs outline-none focus:border-blue-600"
                    />
                    <div className="grid grid-cols-2 gap-2">
                      <select
                        value={discountType}
                        onChange={(e) => setDiscountType(e.target.value as 'Fixed' | 'Percentage')}
                        className="rounded-lg border border-slate-300 bg-white px-2 py-2 text-xs"
                      >
                        <option value="Percentage">نسبة مئوية</option>
                        <option value="Fixed">مبلغ ثابت</option>
                      </select>
                      <input
                        required
                        type="number"
                        min="0"
                        max={discountType === 'Percentage' ? '100' : undefined}
                        step="0.01"
                        value={discountValue}
                        onChange={(e) => setDiscountValue(e.target.value)}
                        aria-label="قيمة الخصم"
                        className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-xs"
                      />
                    </div>
                    <select
                      value={usageMode}
                      onChange={(e) => setUsageMode(e.target.value as 'PerTeacherUses' | 'DateRange')}
                      className="w-full rounded-lg border border-slate-300 bg-white px-2 py-2 text-xs"
                    >
                      <option value="PerTeacherUses">عدد مرات لكل مدرس</option>
                      <option value="DateRange">فترة زمنية محددة</option>
                    </select>
                    {usageMode === 'PerTeacherUses' ? (
                      <label className="block text-xs font-semibold text-slate-700">
                        الحد لكل مدرس
                        <input
                          required
                          type="number"
                          min="1"
                          value={maxUsesPerTeacher}
                          onChange={(e) => setMaxUsesPerTeacher(e.target.value)}
                          className="mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2"
                        />
                      </label>
                    ) : (
                      <div className="grid grid-cols-1 gap-2">
                        <label className="text-xs font-semibold text-slate-700">
                          يبدأ
                          <input
                            required
                            type="datetime-local"
                            value={startsAt}
                            onChange={(e) => setStartsAt(e.target.value)}
                            className="mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2"
                          />
                        </label>
                        <label className="text-xs font-semibold text-slate-700">
                          ينتهي
                          <input
                            required
                            type="datetime-local"
                            value={expiresAt}
                            onChange={(e) => setExpiresAt(e.target.value)}
                            className="mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2"
                          />
                        </label>
                      </div>
                    )}
                    <button
                      type="submit"
                      className="rounded-lg bg-blue-600 px-4 py-2 text-xs font-bold text-white hover:bg-blue-700 cursor-pointer"
                    >
                      حفظ الخصم
                    </button>
                  </form>
                </section>
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}
