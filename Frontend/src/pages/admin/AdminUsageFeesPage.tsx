import { useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import type { PlatformFeeSettings } from '../../types/api';

export function AdminUsageFeesPage() {
  const [offlinePrice, setOfflinePrice] = useState('');
  const [onlineType, setOnlineType] = useState<'Fixed' | 'Percentage'>('Fixed');
  const [onlineValue, setOnlineValue] = useState('');
  const [videoPrice, setVideoPrice] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    apiRequest<PlatformFeeSettings>('/api/admin/usage-fees')
      .then((settings) => {
        setOfflinePrice(settings.offlineCouponUnitPrice?.toString() ?? '');
        setOnlineType(settings.onlineFeeType ?? 'Fixed');
        setOnlineValue(settings.onlineFeeValue?.toString() ?? '');
        setVideoPrice(settings.videoUploadFee?.toString() ?? '');
      })
      .catch((err) => setError(err instanceof ApiError ? err.message : 'تعذر تحميل إعدادات الرسوم.'))
      .finally(() => setLoading(false));
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setError('');
    setSuccess('');

    try {
      await apiRequest('/api/admin/usage-fees', {
        method: 'PUT',
        body: JSON.stringify({
          offlineCouponUnitPrice: Number(offlinePrice),
          onlineFeeType: onlineType,
          onlineFeeValue: Number(onlineValue),
          videoUploadFee: Number(videoPrice),
        }),
      });
      setSuccess('تم حفظ رسوم المنصة. الرسوم الجديدة تُطبق على العمليات القادمة فقط.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ إعدادات الرسوم.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleSubmit}
        className="rounded-2xl border border-slate-200 bg-white p-6 space-y-5"
      >
        <div>
          <h2 className="text-lg font-extrabold text-slate-900">رسوم استخدام المنصة</h2>
          <p className="mt-1 text-sm text-slate-500">
            حدد سعر كوبون الأوفلاين، ورسوم اشتراك الأونلاين، ورسوم رفع الفيديو.
          </p>
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
          <label className="space-y-2 text-sm font-bold text-slate-700">
            سعر كوبون الأوفلاين (جنيه)
            <input
              type="number"
              min="0"
              step="0.01"
              required
              value={offlinePrice}
              onChange={(event) => setOfflinePrice(event.target.value)}
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 font-normal"
              placeholder="10"
            />
          </label>

          <label className="space-y-2 text-sm font-bold text-slate-700">
            نوع رسوم الأونلاين
            <select
              value={onlineType}
              onChange={(event) => setOnlineType(event.target.value as 'Fixed' | 'Percentage')}
              className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 font-normal"
            >
              <option value="Fixed">مبلغ ثابت (جنيه)</option>
              <option value="Percentage">نسبة مئوية (%)</option>
            </select>
          </label>

          <label className="space-y-2 text-sm font-bold text-slate-700">
            قيمة رسوم الأونلاين
            <input
              type="number"
              min="0"
              max={onlineType === 'Percentage' ? '100' : undefined}
              step="0.01"
              required
              value={onlineValue}
              onChange={(event) => setOnlineValue(event.target.value)}
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 font-normal"
              placeholder={onlineType === 'Percentage' ? 'مثال: 10' : 'مثال: 20'}
            />
          </label>

          <label className="space-y-2 text-sm font-bold text-slate-700">
            رسوم كل فيديو ناجح (جنيه)
            <input
              type="number"
              min="0"
              step="0.01"
              required
              value={videoPrice}
              onChange={(event) => setVideoPrice(event.target.value)}
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 font-normal"
              placeholder="1"
            />
          </label>
        </div>

        <button
          type="submit"
          disabled={loading}
          className="rounded-xl bg-blue-600 px-6 py-2.5 text-sm font-bold text-white hover:bg-blue-700 disabled:opacity-50"
        >
          حفظ الرسوم
        </button>
      </form>

      <div className="rounded-2xl border border-blue-100 bg-blue-50 p-5 text-sm leading-7 text-blue-950">
        رسوم الأونلاين تخصمها بوابة الدفع من عملية الطالب وتحوّل الباقي للمدرس. رسوم الكوبونات
        تُدفع مقدمًا، ورسوم الفيديو تظهر للمدرس ضمن مستحقاته.
      </div>
    </div>
  );
}
