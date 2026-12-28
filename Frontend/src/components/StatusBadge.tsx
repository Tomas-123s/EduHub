interface StatusBadgeProps {
  status: string;
}

const styles: Record<string, string> = {
  Active: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Confirmed: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Accepted: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Approved: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Ready: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Complete: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Preserved: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Paid: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Pending: 'bg-amber-50 text-amber-700 border-amber-200',
  Processing: 'bg-blue-50 text-blue-700 border-blue-200',
  PartiallyGraded: 'bg-amber-50 text-amber-700 border-amber-200',
  Submitted: 'bg-blue-50 text-blue-700 border-blue-200',
  Rejected: 'bg-rose-50 text-rose-700 border-rose-200',
  Suspended: 'bg-rose-50 text-rose-700 border-rose-200',
  Blocked: 'bg-rose-50 text-rose-700 border-rose-200',
  Overdue: 'bg-rose-50 text-rose-700 border-rose-200',
  Failed: 'bg-rose-50 text-rose-700 border-rose-200',
  Cancelled: 'bg-slate-100 text-slate-600 border-slate-200',
  Deleted: 'bg-slate-100 text-slate-600 border-slate-200',
  Expired: 'bg-slate-100 text-slate-600 border-slate-200',
  Waived: 'bg-indigo-50 text-indigo-700 border-indigo-200',
};

export function StatusBadge({ status }: StatusBadgeProps) {
  const cls = styles[status] ?? 'bg-slate-100 text-slate-700 border-slate-200';
  return (
    <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-bold border ${cls}`}>
      {status}
    </span>
  );
}
