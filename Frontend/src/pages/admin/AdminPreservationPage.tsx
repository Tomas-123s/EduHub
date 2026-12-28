import { useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { SpacePreservationRecord } from '../../types/api';

export function AdminPreservationPage() {
  const [teacherSpaceId, setTeacherSpaceId] = useState('');
  const [academicYearId, setAcademicYearId] = useState('');
  const [records, setRecords] = useState<SpacePreservationRecord[]>([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  async function handleLoad(e: FormEvent) {
    e.preventDefault();
    if (!teacherSpaceId) return;
    setError('');
    try {
      const data = await apiRequest<SpacePreservationRecord[]>(
        `/api/teacher-spaces/${Number(teacherSpaceId)}/preservation`,
      );
      setRecords(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل سجلات الحفظ.');
    }
  }

  async function handleCreate() {
    if (!teacherSpaceId || !academicYearId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest('/api/preservation', {
        method: 'POST',
        body: JSON.stringify({
          teacherSpaceId: Number(teacherSpaceId),
          academicYearId: Number(academicYearId),
        }),
      });
      setSuccess('تم إنشاء سجل الحفظ السنوي.');
      const data = await apiRequest<SpacePreservationRecord[]>(
        `/api/teacher-spaces/${Number(teacherSpaceId)}/preservation`,
      );
      setRecords(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء السجل.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleLoad}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">الحفظ السنوي لبيانات المساحات</h2>
        <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
          <input
            type="number"
            required
            value={teacherSpaceId}
            onChange={(e) => setTeacherSpaceId(e.target.value)}
            placeholder="TeacherSpaceId"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-4 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            عرض السجلات
          </button>
          <input
            type="number"
            value={academicYearId}
            onChange={(e) => setAcademicYearId(e.target.value)}
            placeholder="AcademicYearId"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="button"
            onClick={() => void handleCreate()}
            className="rounded-xl bg-teal-600 text-white px-4 py-2 text-sm font-bold hover:bg-teal-700 cursor-pointer"
          >
            إنشاء سجل
          </button>
        </div>
      </form>

      <div className="space-y-3">
        {records.map((r) => (
          <div key={r.spacePreservationRecordId} className="bg-white rounded-2xl border border-slate-200 p-5 flex items-center justify-between">
            <div>
              <div className="font-extrabold text-slate-900">
                سجل #{r.spacePreservationRecordId} — سنة أكاديمية #{r.academicYearId}
              </div>
              <div className="text-xs text-slate-500 mt-0.5">
                المبلغ: {r.amountDue} ج.م • نهاية فترة السماح: {r.graceEndsAt?.slice(0, 10)}
              </div>
            </div>
            <StatusBadge status={r.status} />
          </div>
        ))}
      </div>
    </div>
  );
}
