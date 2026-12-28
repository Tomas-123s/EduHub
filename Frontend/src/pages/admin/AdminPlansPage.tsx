import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { TeacherPlan } from '../../types/api';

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
            </div>
          );
        })}
      </div>
    </div>
  );
}
