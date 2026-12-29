import { useEffect, useState } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import type { TeacherSpace } from '../../types/api';

type UsageStatement = {
  teacherUsageStatementId: number;
  billingYear: number;
  billingMonth: number;
  totalVideoFeeAmount: number;
  status: string;
};

const monthNames = ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'];

export function TeacherUsageStatementsPage({ space }: { space: TeacherSpace | null }) {
  const [items, setItems] = useState<UsageStatement[]>([]);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [payingId, setPayingId] = useState<number | null>(null);

  useEffect(() => {
    if (!space) {
      setLoading(false);
      return;
    }
    apiRequest<UsageStatement[]>(`/api/teacher-spaces/${space.teacherSpaceId}/usage-statements`)
      .then(setItems)
      .catch((err) => setError(err instanceof ApiError ? err.message : 'تعذر تحميل كشوف رسوم الفيديو.'))
      .finally(() => setLoading(false));
  }, [space]);

  async function pay(statementId: number) {
    if (!space) return;
    setPayingId(statementId);
    setError('');
    try {
      const result = await apiRequest<{ checkoutUrl: string }>(
        `/api/teacher-spaces/${space.teacherSpaceId}/usage-statements/${statementId}/checkout`,
        { method: 'POST' },
      );
      window.location.assign(result.checkoutUrl);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر بدء دفع الكشف.');
      setPayingId(null);
    }
  }

  return (
    <div className="space-y-4">
      <AlertBanner type="error" message={error} />
      <div className="rounded-2xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-extrabold text-slate-900">كشوف رسوم الفيديو</h2>
        <p className="mt-1 text-sm text-slate-500">رسوم الفيديوهات التي تم رفعها بنجاح، مجمعة حسب الشهر.</p>
        {loading ? <p className="mt-5 text-sm text-slate-500">جارٍ التحميل...</p> : items.length === 0 ? (
          <p className="mt-5 text-sm text-slate-500">لا توجد كشوف حتى الآن.</p>
        ) : (
          <div className="mt-5 overflow-x-auto">
            <table className="w-full text-right text-sm">
              <thead className="border-b border-slate-200 text-slate-500"><tr><th className="px-3 py-2">الفترة</th><th className="px-3 py-2">المبلغ</th><th className="px-3 py-2">الحالة</th><th className="px-3 py-2">إجراء</th></tr></thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((item) => <tr key={item.teacherUsageStatementId}>
                  <td className="px-3 py-3 font-semibold">{monthNames[item.billingMonth - 1]} {item.billingYear}</td>
                  <td className="px-3 py-3 font-bold">{item.totalVideoFeeAmount.toFixed(2)} جنيه</td>
                  <td className="px-3 py-3">{item.status === 'Confirmed' ? 'مدفوع' : 'مستحق'}</td>
                  <td className="px-3 py-3">
                    {item.status !== 'Confirmed' && item.totalVideoFeeAmount > 0 && (
                      <button type="button" onClick={() => void pay(item.teacherUsageStatementId)} disabled={payingId !== null} className="rounded-lg bg-teal-600 px-3 py-1.5 text-xs font-bold text-white disabled:opacity-50">
                        {payingId === item.teacherUsageStatementId ? 'جارٍ فتح الدفع...' : 'ادفع الآن'}
                      </button>
                    )}
                  </td>
                </tr>)}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
