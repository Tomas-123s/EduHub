import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { AcademicYear } from '../../types/api';

export function AdminAcademicPage() {
  const [years, setYears] = useState<AcademicYear[]>([]);
  const [name, setName] = useState('');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [graceDays, setGraceDays] = useState('30');
  const [preservationPrice, setPreservationPrice] = useState('200');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    try {
      const data = await apiRequest<AcademicYear[]>('/api/academic-years');
      setYears(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل السنوات الأكاديمية.');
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
      await apiRequest('/api/academic-years', {
        method: 'POST',
        body: JSON.stringify({
          name: name.trim(),
          startDate,
          endDate,
          preservationGracePeriodDays: Number(graceDays),
          preservationPrice: preservationPrice ? Number(preservationPrice) : null,
          isPreservationActive: true,
          isActive: true,
        }),
      });
      setName('');
      setSuccess('تم إنشاء السنة الأكاديمية بنجاح.');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء السنة الأكاديمية.');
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
        <h2 className="text-lg font-extrabold text-slate-900">إضافة سنة أكاديمية</h2>
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <input
            type="text"
            required
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="مثال: 2026/2027"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="date"
            required
            value={startDate}
            onChange={(e) => setStartDate(e.target.value)}
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="date"
            required
            value={endDate}
            onChange={(e) => setEndDate(e.target.value)}
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
        </div>
        <div className="flex flex-wrap gap-3">
          <input
            type="number"
            min="0"
            value={graceDays}
            onChange={(e) => setGraceDays(e.target.value)}
            placeholder="فترة السماح بالأيام"
            className="w-48 rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="number"
            min="0"
            value={preservationPrice}
            onChange={(e) => setPreservationPrice(e.target.value)}
            placeholder="سعر الحفظ السنوي"
            className="w-48 rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-5 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            إضافة السنة
          </button>
        </div>
      </form>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        {years.map((y) => (
          <div key={y.academicYearId} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-1.5">
            <div className="flex items-center justify-between">
              <h3 className="font-extrabold text-slate-900">{y.name}</h3>
              <StatusBadge status={y.isActive ? 'Active' : 'Expired'} />
            </div>
            <p className="text-xs text-slate-500">
              من {y.startDate.slice(0, 10)} إلى {y.endDate.slice(0, 10)}
            </p>
            <p className="text-xs text-slate-600">
              فترة السماح: {y.preservationGracePeriodDays} يوم • سعر الحفظ: {y.preservationPrice ?? 'غير محدد'}
            </p>
          </div>
        ))}
      </div>
    </div>
  );
}
