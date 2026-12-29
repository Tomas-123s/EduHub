import { useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { AcademicYear, PagedResult, SpacePreservationRecord, TeacherSpace } from '../../types/api';

export function AdminPreservationPage() {
  const [teacherSpaceId, setTeacherSpaceId] = useState('');
  const [teacherSearch, setTeacherSearch] = useState('');
  const [teacherSuggestions, setTeacherSuggestions] = useState<TeacherSpace[]>([]);
  const [showTeacherSuggestions, setShowTeacherSuggestions] = useState(false);
  const [academicYearId, setAcademicYearId] = useState('');
  const [academicYears, setAcademicYears] = useState<AcademicYear[]>([]);
  const [records, setRecords] = useState<SpacePreservationRecord[]>([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    void apiRequest<AcademicYear[]>('/api/academic-years')
      .then(setAcademicYears)
      .catch(() => setAcademicYears([]));
  }, []);

  useEffect(() => {
    if (!showTeacherSuggestions || !teacherSearch.trim()) {
      setTeacherSuggestions([]);
      return;
    }
    const timer = window.setTimeout(() => {
      const query = new URLSearchParams({ pageNumber: '1', pageSize: '10', search: teacherSearch.trim() });
      void apiRequest<PagedResult<TeacherSpace>>(`/api/teacher-spaces?${query.toString()}`)
        .then((result) => setTeacherSuggestions(result.items))
        .catch(() => setTeacherSuggestions([]));
    }, 250);
    return () => window.clearTimeout(timer);
  }, [showTeacherSuggestions, teacherSearch]);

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
          <div className="relative">
            <input
              type="text"
              required
              value={teacherSearch}
              onFocus={() => setShowTeacherSuggestions(true)}
              onChange={(event) => {
                setTeacherSearch(event.target.value);
                setTeacherSpaceId('');
                setShowTeacherSuggestions(true);
              }}
              placeholder="ابحث عن المدرس أو المساحة بالاسم أو ID"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
            />
            {showTeacherSuggestions && teacherSuggestions.length > 0 && (
              <div className="absolute z-20 mt-1 max-h-60 w-full overflow-auto rounded-xl border border-slate-200 bg-white shadow-lg">
                {teacherSuggestions.map((space) => (
                  <button
                    key={space.teacherSpaceId}
                    type="button"
                    onClick={() => {
                      setTeacherSpaceId(String(space.teacherSpaceId));
                      setTeacherSearch(`${space.ownerFullName ?? 'مدرس'} — ${space.name}`);
                      setTeacherSuggestions([]);
                      setShowTeacherSuggestions(false);
                    }}
                    className="flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-right text-sm hover:bg-blue-50"
                  >
                    <span><span className="font-semibold">{space.ownerFullName ?? 'مدرس'}</span><span className="block text-xs text-slate-500">{space.name}</span></span>
                    <span className="shrink-0 text-xs text-slate-500">Space #{space.teacherSpaceId} · Person #{space.ownerPersonId}</span>
                  </button>
                ))}
              </div>
            )}
            <input type="hidden" required value={teacherSpaceId} />
          </div>
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-4 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            عرض السجلات
          </button>
          <select
            value={academicYearId}
            onChange={(event) => setAcademicYearId(event.target.value)}
            className="rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
          >
            <option value="">اختار السنة الأكاديمية</option>
            {academicYears.map((year) => (
              <option key={year.academicYearId} value={year.academicYearId}>{year.name} (#{year.academicYearId})</option>
            ))}
          </select>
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
