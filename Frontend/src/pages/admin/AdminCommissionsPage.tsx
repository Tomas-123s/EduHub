import { useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import type { MonthlyCommissionStatement, MonthlyCourseDue } from '../../types/api';

export function AdminCommissionsPage() {
  const [courseId, setCourseId] = useState('');
  const [commissionType, setCommissionType] = useState<'Percentage' | 'FixedPerStudent'>('Percentage');
  const [commissionValue, setCommissionValue] = useState('10');

  const [teacherSpaceId, setTeacherSpaceId] = useState('');
  const [billingYear, setBillingYear] = useState(String(new Date().getFullYear()));
  const [billingMonth, setBillingMonth] = useState(String(new Date().getMonth() + 1));
  const [statementId, setStatementId] = useState('');
  const [statement, setStatement] = useState<MonthlyCommissionStatement | null>(null);
  const [dues, setDues] = useState<MonthlyCourseDue[]>([]);

  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  async function handleConfigure(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/admin/commissions/courses/${Number(courseId)}/setting`, {
        method: 'POST',
        body: JSON.stringify({
          commissionType,
          commissionValue: Number(commissionValue),
          effectiveFrom: new Date().toISOString(),
        }),
      });
      setSuccess('تم حفظ إعداد العمولة للكورس.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ إعداد العمولة.');
    }
  }

  async function handleGenerate(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      const res = await apiRequest<{ monthlyCommissionStatementId: number }>(
        '/api/admin/commissions/statements',
        {
          method: 'POST',
          body: JSON.stringify({
            teacherSpaceId: Number(teacherSpaceId),
            billingYear: Number(billingYear),
            billingMonth: Number(billingMonth),
          }),
        },
      );
      setStatementId(String(res.monthlyCommissionStatementId));
      setSuccess(`تم إنشاء الكشف الشهري رقم #${res.monthlyCommissionStatementId}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الكشف.');
    }
  }

  async function handleLoadStatement() {
    if (!statementId) return;
    setError('');
    try {
      const [s, d] = await Promise.all([
        apiRequest<MonthlyCommissionStatement>(
          `/api/admin/commissions/statements/${Number(statementId)}`,
        ),
        apiRequest<MonthlyCourseDue[]>(
          `/api/admin/commissions/statements/${Number(statementId)}/course-dues`,
        ),
      ]);
      setStatement(s);
      setDues(d);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الكشف.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleConfigure}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <div>
          <h2 className="text-lg font-extrabold text-slate-900">تخصيص عمولة كورس (اختياري)</h2>
          <p className="text-xs text-slate-500 mt-0.5">
            تُحسب رسوم الطالب الأونلاين تلقائيًا من باقة المعلم النشطة. الطلاب الأوفلاين بدون رسوم.
            استخدم هذا القسم فقط إذا أردت تخصيص عمولة استثنائية لكورس معين.
          </p>
        </div>
        <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
          <input
            type="number"
            required
            value={courseId}
            onChange={(e) => setCourseId(e.target.value)}
            placeholder="CourseId"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <select
            value={commissionType}
            onChange={(e) =>
              setCommissionType(e.target.value as 'Percentage' | 'FixedPerStudent')
            }
            className="rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
          >
            <option value="Percentage">نسبة مئوية (%)</option>
            <option value="FixedPerStudent">مبلغ ثابت لكل طالب</option>
          </select>
          <input
            type="number"
            min="0"
            step="0.01"
            required
            value={commissionValue}
            onChange={(e) => setCommissionValue(e.target.value)}
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-4 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            حفظ الإعداد
          </button>
        </div>
      </form>

      <form
        onSubmit={handleGenerate}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">إنشاء كشف عمولة شهري</h2>
        <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
          <input
            type="number"
            required
            value={teacherSpaceId}
            onChange={(e) => setTeacherSpaceId(e.target.value)}
            placeholder="TeacherSpaceId"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="number"
            required
            value={billingYear}
            onChange={(e) => setBillingYear(e.target.value)}
            placeholder="السنة"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <input
            type="number"
            min="1"
            max="12"
            required
            value={billingMonth}
            onChange={(e) => setBillingMonth(e.target.value)}
            placeholder="الشهر"
            className="rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="submit"
            className="rounded-xl bg-teal-600 text-white px-4 py-2 text-sm font-bold hover:bg-teal-700 cursor-pointer"
          >
            إنشاء الكشف
          </button>
        </div>
      </form>

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <div className="flex flex-col sm:flex-row gap-3">
          <input
            type="number"
            value={statementId}
            onChange={(e) => setStatementId(e.target.value)}
            placeholder="رقم الكشف (StatementId)"
            className="sm:w-64 rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
          />
          <button
            type="button"
            onClick={() => void handleLoadStatement()}
            className="rounded-xl bg-slate-900 text-white px-5 py-2 text-sm font-bold hover:bg-slate-800 cursor-pointer"
          >
            عرض التفاصيل
          </button>
        </div>
        {statement && (
          <div className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm space-y-2">
            <div className="font-extrabold">
              الكشف #{statement.monthlyCommissionStatementId} — الإجمالي: {statement.totalAmount} ج.م ({statement.status})
            </div>
            {dues.map((d) => (
              <div key={d.monthlyCourseDueId} className="text-xs text-slate-700">
                • {d.courseTitleSnapshot}: {d.countedStudentsCount} طالب — {d.amountDue} ج.م
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
