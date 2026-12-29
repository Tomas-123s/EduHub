import { useEffect, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import type { TeacherSpace } from '../../types/api';

type CreateBatchResponse = {
  offlineCouponBatchId: number;
  couponCount: number;
  totalAmount: number;
};

export function TeacherOfflineCouponsPage({ space }: { space: TeacherSpace | null }) {
  const [searchParams] = useSearchParams();
  const [count, setCount] = useState('50');
  const [codes, setCodes] = useState<string[]>([]);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [pendingBatchId, setPendingBatchId] = useState<number | null>(null);
  const batchId = Number(searchParams.get('batchId'));

  async function loadCodes() {
    if (!space || !Number.isSafeInteger(batchId) || batchId < 1) return;
    setLoading(true);
    setError('');
    try {
      const result = await apiRequest<{ codes: string[] }>(
        `/api/teacher-spaces/${space.teacherSpaceId}/offline-coupon-batches/${batchId}/codes`,
      );
      setCodes(result.codes);
      if (result.codes.length === 0) setError('لم يؤكد الدفع بعد. أعد تحميل الأكواد بعد اكتمال الدفع.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الأكواد.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadCodes();
    // This page loads once for the batch in the return URL; the reload button retries the callback race.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [space?.teacherSpaceId, batchId]);

  async function handlePurchase(event: FormEvent) {
    event.preventDefault();
    if (!space) return;
    setError('');
    setLoading(true);
    try {
      const result = await apiRequest<CreateBatchResponse>(
        `/api/teacher-spaces/${space.teacherSpaceId}/offline-coupon-batches`,
        { method: 'POST', body: JSON.stringify({ couponCount: Number(count) }) },
      );
      setPendingBatchId(result.offlineCouponBatchId);
      const checkout = await apiRequest<{ checkoutUrl: string }>(
        `/api/teacher-spaces/${space.teacherSpaceId}/offline-coupon-batches/${result.offlineCouponBatchId}/checkout`,
        { method: 'POST' },
      );
      window.location.assign(checkout.checkoutUrl);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر بدء دفع الكوبونات.');
      setLoading(false);
    }
  }

  async function retryCheckout() {
    if (!space || pendingBatchId === null) return;
    setLoading(true);
    setError('');
    try {
      const checkout = await apiRequest<{ checkoutUrl: string }>(
        `/api/teacher-spaces/${space.teacherSpaceId}/offline-coupon-batches/${pendingBatchId}/checkout`,
        { method: 'POST' },
      );
      window.location.assign(checkout.checkoutUrl);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر فتح صفحة الدفع؛ يمكنك إعادة المحاولة.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="space-y-5">
      <AlertBanner type="error" message={error} />
      <form onSubmit={handlePurchase} className="rounded-2xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-extrabold text-slate-900">شراء كوبونات أوفلاين</h2>
        <p className="mt-1 text-sm text-slate-500">كل كوبون يفعّل دخول الطالب لمساحتك لمدة شهر تقويمي بعد استرداده.</p>
        <div className="mt-4 flex flex-wrap items-end gap-3">
          <label className="space-y-1 text-sm font-bold text-slate-700">
            عدد الكوبونات
            <input className="block w-48 rounded-xl border border-slate-300 px-3 py-2" type="number" min="1" max="5000" required value={count} onChange={(event) => setCount(event.target.value)} />
          </label>
          <button disabled={loading || !space} className="rounded-xl bg-teal-600 px-5 py-2.5 text-sm font-bold text-white disabled:opacity-50">
            {loading ? 'جارٍ التنفيذ...' : 'المتابعة للدفع'}
          </button>
        </div>
      </form>

      {pendingBatchId !== null && (
        <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-950">
          <span>دفعة الكوبونات #{pendingBatchId} بانتظار الدفع.</span>
          <button type="button" onClick={() => void retryCheckout()} disabled={loading} className="mr-3 rounded-lg bg-amber-700 px-3 py-1.5 font-bold text-white disabled:opacity-50">إعادة فتح الدفع</button>
        </div>
      )}

      {Number.isSafeInteger(batchId) && batchId > 0 && (
        <section className="rounded-2xl border border-slate-200 bg-white p-5">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-extrabold text-slate-900">أكواد الدفعة #{batchId}</h2>
              <p className="mt-1 text-sm text-slate-500">احتفظ بالأكواد ووزّع كل كود على طالب واحد.</p>
            </div>
            <div className="flex gap-2">
              <button type="button" onClick={() => void loadCodes()} disabled={loading} className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-bold text-slate-700">تحديث الأكواد</button>
              <button type="button" onClick={() => window.print()} disabled={codes.length === 0} className="rounded-xl bg-slate-900 px-4 py-2 text-sm font-bold text-white disabled:opacity-50">طباعة</button>
            </div>
          </div>
          {codes.length > 0 && <ol className="mt-5 grid grid-cols-1 gap-2 sm:grid-cols-2 lg:grid-cols-3">{codes.map((code) => <li key={code} className="rounded-lg border border-slate-200 p-3 font-mono text-sm tracking-wide">{code}</li>)}</ol>}
        </section>
      )}
    </div>
  );
}
