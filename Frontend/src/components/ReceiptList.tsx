import { ReceiptMetadataResponse } from '../types/api';
import { StatusBadge } from './StatusBadge';

interface ReceiptListProps {
  receipts: ReceiptMetadataResponse[];
  onReview?: (receiptId: number, accept: boolean, notes: string) => Promise<void>;
  reviewingId?: number | null;
}

export function ReceiptList({ receipts, onReview, reviewingId }: ReceiptListProps) {
  if (receipts.length === 0) {
    return (
      <p className="text-sm text-slate-500 py-4 text-center">لا توجد إيصالات مرفوعة بعد.</p>
    );
  }

  return (
    <div className="space-y-3">
      {receipts.map((receipt) => (
        <div
          key={receipt.receiptId}
          className="rounded-xl border border-slate-200 bg-slate-50/70 p-4 flex flex-col gap-3"
        >
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <div className="text-sm font-extrabold text-slate-900">
                إيصال #{receipt.receiptId}{' '}
                {receipt.originalFileName && (
                  <span className="font-normal text-slate-500">({receipt.originalFileName})</span>
                )}
              </div>
              <div className="text-xs text-slate-500 mt-0.5">
                رُفع في: {new Date(receipt.submittedAt).toLocaleString('ar-EG')}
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

          {onReview && receipt.status === 'Pending' && (
            <div className="flex flex-wrap items-center gap-2 pt-1">
              <button
                type="button"
                disabled={reviewingId === receipt.receiptId}
                onClick={() => void onReview(receipt.receiptId, true, 'تمت الموافقة')}
                className="px-3.5 py-1.5 rounded-lg bg-emerald-600 text-white text-xs font-bold hover:bg-emerald-700 disabled:opacity-60 cursor-pointer"
              >
                قبول الإيصال
              </button>
              <button
                type="button"
                disabled={reviewingId === receipt.receiptId}
                onClick={() => void onReview(receipt.receiptId, false, 'تم الرفض، برجاء رفع إيصال واضح')}
                className="px-3.5 py-1.5 rounded-lg bg-rose-600 text-white text-xs font-bold hover:bg-rose-700 disabled:opacity-60 cursor-pointer"
              >
                رفض الإيصال
              </button>
            </div>
          )}
        </div>
      ))}
    </div>
  );
}
