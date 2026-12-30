import { useCallback, useEffect, useState } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { TeacherReceiptSummary, TeacherSpace } from '../../types/api';

const STATUS_FILTERS: { value: '' | 'Pending' | 'Accepted' | 'Rejected'; label: string }[] = [
  { value: '', label: 'الكل' },
  { value: 'Pending', label: 'قيد المراجعة' },
  { value: 'Accepted', label: 'مقبولة' },
  { value: 'Rejected', label: 'مرفوضة' },
];

export function TeacherPaymentsPage() {
  const [spaceId, setSpaceId] = useState<number | null>(null);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<'' | 'Pending' | 'Accepted' | 'Rejected'>('');
  const [receipts, setReceipts] = useState<TeacherReceiptSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [reviewingId, setReviewingId] = useState<number | null>(null);

  const [cashPaymentId, setCashPaymentId] = useState('');
  const [cashNotes, setCashNotes] = useState('');

  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    let active = true;
    void apiRequest<TeacherSpace>('/api/teacher-spaces/mine')
      .then((space) => {
        if (active) setSpaceId(space.teacherSpaceId);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof ApiError ? err.message : 'تعذر تحميل بيانات مساحة المعلم.');
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const loadReceipts = useCallback(
    async (targetSpaceId: number, queryText: string, status: string) => {
      setLoading(true);
      try {
        const params = new URLSearchParams();
        if (queryText.trim()) params.set('search', queryText.trim());
        if (status) params.set('status', status);
        const query = params.toString();
        const url = query
          ? `/api/teacher-spaces/${targetSpaceId}/receipts?${query}`
          : `/api/teacher-spaces/${targetSpaceId}/receipts`;
        const data = await apiRequest<TeacherReceiptSummary[]>(url);
        setReceipts(data);
      } catch (err) {
        setError(err instanceof ApiError ? err.message : 'تعذر تحميل الإيصالات.');
      } finally {
        setLoading(false);
      }
    },
    [],
  );

  useEffect(() => {
    if (!spaceId) return;
    const timer = window.setTimeout(() => {
      void loadReceipts(spaceId, search, statusFilter);
    }, 250);
    return () => window.clearTimeout(timer);
  }, [spaceId, search, statusFilter, loadReceipts]);

  async function handleReview(receiptId: number, accept: boolean, reviewNotes: string) {
    if (!spaceId) return;
    setReviewingId(receiptId);
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/course-payments/receipts/${receiptId}/review`, {
        method: 'POST',
        body: JSON.stringify({ accept, reviewNotes }),
      });
      setSuccess(accept ? 'تم قبول الإيصال وتأكيد الدفع.' : 'تم رفض الإيصال.');
      await loadReceipts(spaceId, search, statusFilter);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر مراجعة الإيصال.');
    } finally {
      setReviewingId(null);
    }
  }

  async function handleConfirmCash() {
    const id = Number(cashPaymentId);
    if (!id || id <= 0) {
      setError('أدخل رقم الدفع الصحيح لتأكيد الدفع النقدي.');
      return;
    }
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/course-payments/${id}/confirm-cash`, {
        method: 'POST',
        body: JSON.stringify({ notes: cashNotes.trim() || null }),
      });
      setSuccess('تم تأكيد الدفع النقدي (Offline Cash) وتفعيل التسجيل.');
      setCashPaymentId('');
      setCashNotes('');
      if (spaceId) await loadReceipts(spaceId, search, statusFilter);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تأكيد الدفع النقدي.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 className="text-lg font-extrabold text-slate-900">إيصالات ومدفوعات الطلاب</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              تظهر جميع الإيصالات الخاصة بمساحتك تلقائيًا ويمكنك البحث باسم الطالب أو رقم الإيصال.
            </p>
          </div>
          <span className="text-xs font-bold text-slate-500">{receipts.length} إيصال</span>
        </div>

        <input
          type="search"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          placeholder="ابحث باسم الطالب أو رقم الهاتف أو رقم الإيصال أو رقم الدفع أو اسم الكورس..."
          className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
        />

        <div className="flex flex-wrap gap-2">
          {STATUS_FILTERS.map((filter) => (
            <button
              key={filter.label}
              type="button"
              onClick={() => setStatusFilter(filter.value)}
              className={`rounded-full px-4 py-1.5 text-xs font-bold transition cursor-pointer ${
                statusFilter === filter.value
                  ? 'bg-blue-600 text-white'
                  : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
              }`}
            >
              {filter.label}
            </button>
          ))}
        </div>
      </div>

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <h3 className="text-base font-extrabold text-slate-900">قائمة الإيصالات</h3>

        {loading ? (
          <p className="text-sm text-slate-500 py-8 text-center">جارٍ تحميل الإيصالات...</p>
        ) : receipts.length === 0 ? (
          <p className="text-sm text-slate-500 py-8 text-center">
            {search.trim() || statusFilter
              ? 'لا توجد إيصالات مطابقة للبحث أو الفلتر المحدد.'
              : 'لا توجد إيصالات مرفوعة في مساحتك بعد.'}
          </p>
        ) : (
          <div className="space-y-3">
            {receipts.map((receipt) => (
              <div
                key={receipt.receiptId}
                className="rounded-xl border border-slate-200 bg-slate-50/70 p-4 flex flex-col gap-3"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="space-y-1">
                    <div className="text-sm font-extrabold text-slate-900">
                      إيصال #{receipt.receiptId} — {receipt.studentName}
                    </div>
                    <div className="flex flex-wrap gap-x-4 gap-y-1 text-xs text-slate-600">
                      <span>الهاتف: {receipt.studentPhone}</span>
                      <span>الكورس: {receipt.courseTitle}</span>
                      <span>المبلغ: {receipt.finalAmount.toFixed(2)} ج.م</span>
                      <span>رقم الدفع: #{receipt.coursePaymentId}</span>
                      <span>طريقة الدفع: {receipt.paymentMethod}</span>
                    </div>
                    <div className="text-xs text-slate-500">
                      رُفع في: {new Date(receipt.submittedAt).toLocaleString('ar-EG')}
                      {receipt.originalFileName ? ` • ${receipt.originalFileName}` : ''}
                      {receipt.hasImageData ? ' • الصورة محفوظة' : ' • حُذفت الصورة بعد المدة المحددة'}
                    </div>
                  </div>
                  <StatusBadge status={receipt.status} />
                </div>

                {receipt.reviewNotes && (
                  <p className="text-xs text-slate-700 bg-white rounded-lg border border-slate-200 px-3 py-2">
                    ملاحظات المراجعة: {receipt.reviewNotes}
                  </p>
                )}

                {receipt.status === 'Pending' && (
                  <div className="flex flex-wrap items-center gap-2 pt-1">
                    <button
                      type="button"
                      disabled={reviewingId === receipt.receiptId}
                      onClick={() => void handleReview(receipt.receiptId, true, 'تمت الموافقة')}
                      className="px-3.5 py-1.5 rounded-lg bg-emerald-600 text-white text-xs font-bold hover:bg-emerald-700 disabled:opacity-60 cursor-pointer"
                    >
                      قبول الإيصال
                    </button>
                    <button
                      type="button"
                      disabled={reviewingId === receipt.receiptId}
                      onClick={() =>
                        void handleReview(
                          receipt.receiptId,
                          false,
                          'تم الرفض، برجاء رفع إيصال واضح',
                        )
                      }
                      className="px-3.5 py-1.5 rounded-lg bg-rose-600 text-white text-xs font-bold hover:bg-rose-700 disabled:opacity-60 cursor-pointer"
                    >
                      رفض الإيصال
                    </button>
                  </div>
                )}
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-3">
        <h3 className="text-sm font-extrabold text-slate-900">تأكيد دفع نقدي (أوفلاين) يدويًا</h3>
        <div className="flex flex-col sm:flex-row gap-3">
          <input
            type="number"
            value={cashPaymentId}
            onChange={(e) => setCashPaymentId(e.target.value)}
            placeholder="رقم الدفع (CoursePaymentId)"
            className="sm:w-56 rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
          />
          <input
            type="text"
            value={cashNotes}
            onChange={(e) => setCashNotes(e.target.value)}
            placeholder="ملاحظات تأكيد الدفع النقدي (اختياري)"
            className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
          />
          <button
            type="button"
            onClick={() => void handleConfirmCash()}
            className="rounded-xl bg-emerald-600 text-white px-5 py-2 text-sm font-bold hover:bg-emerald-700 cursor-pointer"
          >
            تأكيد دفع نقدي
          </button>
        </div>
      </div>
    </div>
  );
}
