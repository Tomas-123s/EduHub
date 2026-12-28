import { AlertCircle, CheckCircle2 } from 'lucide-react';

interface AlertBannerProps {
  type: 'success' | 'error';
  message: string;
}

export function AlertBanner({ type, message }: AlertBannerProps) {
  if (!message) return null;

  const isError = type === 'error';
  return (
    <div
      className={`flex items-start gap-2.5 rounded-xl border p-3.5 text-sm ${
        isError
          ? 'bg-rose-50 border-rose-200 text-rose-700'
          : 'bg-emerald-50 border-emerald-200 text-emerald-700'
      }`}
    >
      {isError ? (
        <AlertCircle className="h-4 w-4 shrink-0 mt-0.5" />
      ) : (
        <CheckCircle2 className="h-4 w-4 shrink-0 mt-0.5" />
      )}
      <span>{message}</span>
    </div>
  );
}
