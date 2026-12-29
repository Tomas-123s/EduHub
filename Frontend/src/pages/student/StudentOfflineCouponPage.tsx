import { useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';

export function StudentOfflineCouponPage() {
  const [couponCode, setCouponCode] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [loading, setLoading] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setError('');
    setSuccess('');
    setLoading(true);
    try {
      await apiRequest('/api/offline-coupons/redeem', {
        method: 'POST',
        body: JSON.stringify({ couponCode: couponCode.trim() }),
      });
      setSuccess('تم تفعيل دخولك لمساحة المدرس لمدة شهر.');
      setCouponCode('');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تفعيل الكوبون.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="max-w-xl space-y-4">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />
      <form onSubmit={handleSubmit} className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6">
        <div>
          <h2 className="text-lg font-extrabold text-slate-900">تفعيل كوبون أوفلاين</h2>
          <p className="mt-1 text-sm text-slate-500">اكتب الكود الذي استلمته من المدرس لتفعيل دخولك لمدة شهر تقويمي.</p>
        </div>
        <label className="block space-y-2 text-sm font-bold text-slate-700">
          كود الكوبون
          <input
            required
            maxLength={100}
            autoComplete="off"
            value={couponCode}
            onChange={(event) => setCouponCode(event.target.value)}
            className="w-full rounded-xl border border-slate-300 px-3.5 py-3 font-mono font-normal tracking-wide"
            placeholder="أدخل الكود"
          />
        </label>
        <button disabled={loading || couponCode.trim().length === 0} className="rounded-xl bg-blue-600 px-5 py-2.5 text-sm font-bold text-white disabled:opacity-50">
          {loading ? 'جارٍ التفعيل...' : 'تفعيل الكوبون'}
        </button>
      </form>
    </div>
  );
}
