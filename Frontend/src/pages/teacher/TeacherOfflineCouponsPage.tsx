import { useEffect, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Download, RefreshCw } from 'lucide-react';
import { jsPDF } from 'jspdf';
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
  const [demoCodes, setDemoCodes] = useState<string[] | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [pendingBatchId, setPendingBatchId] = useState<number | null>(null);
  const [pdfLoading, setPdfLoading] = useState(false);
  const [success, setSuccess] = useState('');
  const batchId = Number(searchParams.get('batchId'));
  const visibleCodes = demoCodes ?? codes;

  async function loadCodes() {
    if (!space || !Number.isSafeInteger(batchId) || batchId < 1) return;
    setLoading(true);
    setError('');
    try {
      const result = await apiRequest<{ codes: string[] }>(
        `/api/teacher-spaces/${space.teacherSpaceId}/offline-coupon-batches/${batchId}/codes`,
      );
      setDemoCodes(null);
      setCodes(result.codes);
      if (result.codes.length === 0) setError('لا توجد كوبونات متاحة في هذه الدفعة. تأكد من تأكيد الدفع أو أن الأكواد لم تُستخدم كلها.');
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
    setDemoCodes(null);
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

  function startFreeDemo() {
    const couponCount = Number(count);
    if (!Number.isInteger(couponCount) || couponCount < 1 || couponCount > 5000) {
      setError('اختار عددًا من 1 إلى 5000 كوبون للتجربة.');
      return;
    }

    const generatedCodes = Array.from({ length: couponCount }, () => {
      const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
      const randomBytes = crypto.getRandomValues(new Uint8Array(12));
      return Array.from(randomBytes, (byte) => alphabet[byte & 31]).join('');
    });

    setError('');
    setCodes([]);
    setDemoCodes(generatedCodes);
    setSuccess(`دي تجربة مجانية: اتجهز ${couponCount} كوبونًا للمعاينة. الأكواد مش محفوظة ومش صالحة لتفعيل الطلاب.`);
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

  async function downloadCouponPdf() {
    if (!space || visibleCodes.length === 0) return;

    setPdfLoading(true);
    setError('');
    setSuccess('');
    try {
      await document.fonts.ready;
      const template = await loadCouponTemplate();
      const pdf = new jsPDF({ orientation: 'landscape', unit: 'mm', format: [297, 198], compress: true });
      const academyName = space.name.trim() || space.ownerFullName || 'EduHub';
      const teacherName = space.ownerFullName?.trim();

      for (let index = 0; index < visibleCodes.length; index += 1) {
        if (index > 0) pdf.addPage([297, 198], 'landscape');

        const overlay = document.createElement('canvas');
        overlay.width = template.naturalWidth;
        overlay.height = template.naturalHeight;
        const context = overlay.getContext('2d');
        if (!context) throw new Error('تعذر تجهيز تصميم الكوبون.');

        // Cover the English placeholder in the teacher bar while keeping the supplied artwork.
        context.fillStyle = '#102d61';
        context.beginPath();
        context.roundRect(245, 313, 590, 101, 14);
        context.fill();

        context.direction = 'rtl';
        context.textAlign = 'center';
        context.textBaseline = 'middle';
        context.fillStyle = '#ffffff';
        let titleSize = 36;
        context.font = `800 ${titleSize}px Cairo, sans-serif`;
        while (context.measureText(academyName).width > 545 && titleSize > 22) {
          titleSize -= 1;
          context.font = `800 ${titleSize}px Cairo, sans-serif`;
        }
        context.fillText(academyName, 540, teacherName ? 352 : 365, 545);
        if (teacherName) {
          context.font = '600 20px Cairo, sans-serif';
          context.fillStyle = '#dbeafe';
          context.fillText(`المدرس: ${teacherName}`, 540, 384, 545);
        }

        context.direction = 'ltr';
        context.textAlign = 'center';
        context.fillStyle = '#0e2d63';
        let codeSize = 31;
        context.font = `700 ${codeSize}px ui-monospace, Consolas, monospace`;
        while (context.measureText(visibleCodes[index]).width > 570 && codeSize > 17) {
          codeSize -= 1;
          context.font = `700 ${codeSize}px ui-monospace, Consolas, monospace`;
        }
        context.fillText(visibleCodes[index], 580, 585, 570);

        context.direction = 'rtl';
        context.font = '600 15px Cairo, sans-serif';
        context.fillStyle = '#516889';
        context.fillText('كوبون دخول لطالب واحد · يستخدم مرة واحدة', 580, 625, 570);

        pdf.addImage(template, 'JPEG', 0, 0, 297, 198, 'coupon-template', 'FAST');
        pdf.addImage(overlay.toDataURL('image/png'), 'PNG', 0, 0, 297, 198);
      }

      pdf.save(`EduHub-coupons-${demoCodes ? 'demo' : batchId}.pdf`);
      setSuccess(`تم تجهيز ملف PDF وفيه ${visibleCodes.length} كوبونًا، كل كوبون في صفحة.${demoCodes ? ' الملف تجريبي.' : ''}`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'تعذر إنشاء ملف PDF للكوبونات.');
    } finally {
      setPdfLoading(false);
    }
  }

  return (
    <div className="space-y-5">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />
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
          {import.meta.env.DEV && (
            <button
              type="button"
              onClick={startFreeDemo}
              disabled={loading || !space}
              className="rounded-xl border border-amber-300 bg-amber-50 px-5 py-2.5 text-sm font-bold text-amber-900 hover:bg-amber-100 disabled:opacity-50"
            >
              تجربة مجانية بدون دفع
            </button>
          )}
        </div>
      </form>

      {pendingBatchId !== null && (
        <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-950">
          <span>دفعة الكوبونات #{pendingBatchId} بانتظار الدفع.</span>
          <button type="button" onClick={() => void retryCheckout()} disabled={loading} className="mr-3 rounded-lg bg-amber-700 px-3 py-1.5 font-bold text-white disabled:opacity-50">إعادة فتح الدفع</button>
        </div>
      )}

      {(Number.isSafeInteger(batchId) && batchId > 0 || demoCodes !== null) && (
        <section className="rounded-2xl border border-slate-200 bg-white p-5">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-extrabold text-slate-900">{demoCodes ? 'أكواد تجربة مجانية' : `أكواد الدفعة #${batchId}`}</h2>
              <p className="mt-1 text-sm text-slate-500">احتفظ بالأكواد ووزّع كل كود على طالب واحد.</p>
            </div>
            <div className="flex gap-2">
              <button type="button" onClick={() => void loadCodes()} disabled={loading || pdfLoading} className="inline-flex items-center gap-2 rounded-xl border border-slate-300 px-4 py-2 text-sm font-bold text-slate-700 disabled:opacity-50">
                <RefreshCw className="h-4 w-4" /> تحديث الأكواد
              </button>
              <button type="button" onClick={() => void downloadCouponPdf()} disabled={visibleCodes.length === 0 || pdfLoading} className="inline-flex items-center gap-2 rounded-xl bg-blue-600 px-4 py-2 text-sm font-bold text-white hover:bg-blue-700 disabled:opacity-50">
                <Download className="h-4 w-4" /> {pdfLoading ? 'جارٍ تجهيز الملف...' : 'تحميل PDF'}
              </button>
            </div>
          </div>
          {visibleCodes.length > 0 ? (
            <>
              <p className="mt-4 text-xs text-slate-500">الكوبونات المتاحة: {visibleCodes.length}. ملف PDF يحتوي على صفحة مستقلة لكل كوبون.</p>
              <ol className="mt-3 grid grid-cols-1 gap-2 sm:grid-cols-2 lg:grid-cols-3">{visibleCodes.map((code) => <li key={code} className="rounded-lg border border-slate-200 p-3 font-mono text-sm tracking-wide">{code}</li>)}</ol>
            </>
          ) : !loading && !error ? (
            <p className="mt-4 rounded-xl bg-slate-50 p-4 text-sm text-slate-500">ستظهر الأكواد ويتاح تحميل ملف PDF بعد تأكيد دفع هذه الدفعة.</p>
          ) : null}
        </section>
      )}
    </div>
  );
}

async function loadCouponTemplate(): Promise<HTMLImageElement> {
  const image = new Image();
  image.src = '/offline-coupon-template.jpeg';
  await new Promise<void>((resolve, reject) => {
    image.onload = () => resolve();
    image.onerror = () => reject(new Error('تعذر تحميل تصميم الكوبون.'));
  });
  return image;
}
