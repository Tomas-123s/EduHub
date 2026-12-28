import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { TeacherPlan } from '../../types/api';

export function AdminPlansPage() {
  const [plans, setPlans] = useState<TeacherPlan[]>([]);
  const [name, setName] = useState('');
  const [price, setPrice] = useState('500');
  const [durationDays, setDurationDays] = useState('30');
  const [maxStudents, setMaxStudents] = useState('');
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
    try {
      await apiRequest('/api/admin/plans', {
        method: 'POST',
        body: JSON.stringify({
          name: name.trim(),
          price: Number(price),
          durationDays: Number(durationDays),
          maxStudents: maxStudents ? Number(maxStudents) : null,
          maxVideos: null,
          maxStorageGB: null,
          maxCourses: maxCourses ? Number(maxCourses) : null,
          isActive: true,
        }),
      });
      setName('');
      setSuccess('تم إنشاء خطة الاشتراك بنجاح.');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الخطة.');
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
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة الخطة.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleCreate}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">إضافة خطة اشتراك جديدة</h2>
        <div className="grid grid-cols-1 sm:grid-cols-5 gap-3">
          <input
            type="text"
            required
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="اسم الخطة"
            className="sm:col-span-2 rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="number"
            min="0"
            required
            value={price}
            onChange={(e) => setPrice(e.target.value)}
            placeholder="السعر"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="number"
            min="1"
            required
            value={durationDays}
            onChange={(e) => setDurationDays(e.target.value)}
            placeholder="الأيام"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="number"
            min="1"
            value={maxStudents}
            onChange={(e) => setMaxStudents(e.target.value)}
            placeholder="الحد الأقصى للطلاب"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <input
            type="number"
            min="1"
            value={maxCourses}
            onChange={(e) => setMaxCourses(e.target.value)}
            placeholder="الحد الأقصى للكورسات (فارغ = غير محدود)"
            className="w-72 rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-5 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            حفظ الخطة
          </button>
        </div>
      </form>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {plans.map((p) => (
          <div key={p.teacherPlanId} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-2">
            <div className="flex items-center justify-between gap-2">
              <h3 className="font-extrabold text-slate-900">{p.name}</h3>
              <StatusBadge status={p.isActive ? 'Active' : 'Cancelled'} />
            </div>
            <p className="text-sm font-bold text-blue-600">
              {p.price} ج.م / {p.durationDays} يوم
            </p>
            <p className="text-xs text-slate-500">
              طلاب: {p.maxStudents ?? '∞'} • كورسات: {p.maxCourses ?? '∞'} • فيديوهات:{' '}
              {p.maxVideos ?? '∞'}
            </p>
            <button
              type="button"
              onClick={() => void handleToggle(p)}
              className="mt-2 px-3 py-1.5 rounded-lg bg-slate-100 text-slate-700 text-xs font-bold hover:bg-slate-200 cursor-pointer"
            >
              {p.isActive ? 'تعطيل الخطة' : 'تفعيل الخطة'}
            </button>
          </div>
        ))}
      </div>
    </div>
  );
}
