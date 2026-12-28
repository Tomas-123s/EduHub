import { useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { ReceiptList } from '../../components/ReceiptList';
import type { ReceiptMetadataResponse } from '../../types/api';

export function TeacherPaymentsPage() {
  const [coursePaymentId, setCoursePaymentId] = useState('');
  const [cashNotes, setCashNotes] = useState('');
  const [receipts, setReceipts] = useState<ReceiptMetadataResponse[]>([]);
  const [reviewingId, setReviewingId] = useState<number | null>(null);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  async function handleLoadReceipts(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      const data = await apiRequest<ReceiptMetadataResponse[]>(
        `/api/course-payments/${Number(coursePaymentId)}/receipts`,
      );
      setReceipts(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل إيصالات الدفع.');
    }
  }

  async function handleConfirmCash() {
    if (!coursePaymentId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/course-payments/${Number(coursePaymentId)}/confirm-cash`, {
        method: 'POST',
        body: JSON.stringify({ notes: cashNotes.trim() || null }),
      });
      setSuccess('تم تأكيد الدفع النقدي (Offline Cash) وتفعيل التسجيل.');
      setCashNotes('');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تأكيد الدفع النقدي.');
    }
  }

  async function handleReview(receiptId: number, accept: boolean, reviewNotes: string) {
    setReviewingId(receiptId);
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/course-payments/receipts/${receiptId}/review`, {
        method: 'POST',
        body: JSON.stringify({ accept, reviewNotes }),
      });
      setSuccess(accept ? 'تم قبول الإيصال وتأكيد الدفع.' : 'تم رفض الإيصال.');
      const data = await apiRequest<ReceiptMetadataResponse[]>(
        `/api/course-payments/${Number(coursePaymentId)}/receipts`,
      );
      setReceipts(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر مراجعة الإيصال.');
    } finally {
      setReviewingId(null);
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleLoadReceipts}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">مراجعة مدفوعات الطلاب وإيصالاتهم</h2>
        <div className="flex flex-col sm:flex-row gap-3">
          <input
            type="number"
            required
            value={coursePaymentId}
            onChange={(e) => setCoursePaymentId(e.target.value)}
            placeholder="رقم الدفع (CoursePaymentId)"
            className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            عرض الإيصالات
          </button>
        </div>

        <div className="flex flex-col sm:flex-row gap-3 pt-2 border-t border-slate-100">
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
            تأكيد دفع نقدي (أوفلاين)
          </button>
        </div>
      </form>

      <div className="bg-white rounded-2xl border border-slate-200 p-6">
        <h3 className="text-base font-extrabold text-slate-900 mb-4">محاولات رفع الإيصال</h3>
        <ReceiptList receipts={receipts} onReview={handleReview} reviewingId={reviewingId} />
      </div>
    </div>
  );
}
