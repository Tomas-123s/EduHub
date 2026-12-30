import { useCallback, useEffect, useState } from 'react';
import { Activity, Database, RefreshCw, ShieldAlert } from 'lucide-react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';

interface HealthStatus {
  status: string;
  database: string;
  dbLatencyMs: number;
  timestampUtc: string;
}

interface MonitoringSnapshot {
  startedAtUtc: string;
  uptimeSeconds: number;
  inFlightRequests: number;
  totalRequests: number;
  averageLatencyMs: number;
  clientErrors4xx: number;
  authFailures: number;
  rateLimited429: number;
  serverErrors5xx: number;
  processMemoryMb: number;
}

interface AuditEntry {
  timestampUtc: string;
  eventType: string;
  outcome: string;
  actorPersonId: string | null;
  target: string | null;
  clientIp: string | null;
  correlationId: string | null;
  details: string | null;
}

const OUTCOME_BADGE: Record<string, string> = {
  succeeded: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  failed: 'bg-rose-50 text-rose-700 border-rose-200',
  locked_out: 'bg-amber-50 text-amber-800 border-amber-200',
};

const EVENT_LABELS: Record<string, string> = {
  login: 'تسجيل دخول',
  register_student: 'تسجيل طالب جديد',
  password_reset: 'إعادة تعيين كلمة المرور',
  admin_created_teacher: 'إنشاء حساب معلم',
};

function formatUptime(totalSeconds: number): string {
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  if (hours > 0) return `${hours}س ${minutes}د`;
  if (minutes > 0) return `${minutes}د ${seconds}ث`;
  return `${seconds}ث`;
}

export function AdminMonitoringPage() {
  const [health, setHealth] = useState<HealthStatus | null>(null);
  const [metrics, setMetrics] = useState<MonitoringSnapshot | null>(null);
  const [auditLogs, setAuditLogs] = useState<AuditEntry[]>([]);
  const [autoRefresh, setAutoRefresh] = useState(true);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadData = useCallback(async () => {
    try {
      const [h, m, a] = await Promise.all([
        apiRequest<HealthStatus>('/health'),
        apiRequest<MonitoringSnapshot>('/api/admin/monitoring/metrics'),
        apiRequest<AuditEntry[]>('/api/admin/monitoring/audit-logs?count=50'),
      ]);
      setHealth(h);
      setMetrics(m);
      setAuditLogs(a);
      setError('');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل بيانات المراقبة.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  useEffect(() => {
    if (!autoRefresh) return;
    const timer = window.setInterval(() => void loadData(), 10000);
    return () => window.clearInterval(timer);
  }, [autoRefresh, loadData]);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-xl font-extrabold text-slate-900 flex items-center gap-2">
            <Activity className="h-5 w-5 text-blue-600" />
            المراقبة وسجل الأحداث الأمنية
          </h2>
          <p className="text-xs text-slate-500 mt-0.5">
            حالة السيرفر وقاعدة البيانات ومؤشرات الأداء والـ Rate Limiting وآخر أحداث التدقيق.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <label className="flex items-center gap-2 text-xs font-bold text-slate-600 cursor-pointer">
            <input
              type="checkbox"
              checked={autoRefresh}
              onChange={(e) => setAutoRefresh(e.target.checked)}
              className="accent-blue-600"
            />
            تحديث تلقائي (10 ثوانٍ)
          </label>
          <button
            type="button"
            onClick={() => void loadData()}
            className="inline-flex items-center gap-1.5 rounded-xl bg-blue-600 px-4 py-2 text-xs font-bold text-white hover:bg-blue-700 cursor-pointer"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin' : ''}`} />
            تحديث الآن
          </button>
        </div>
      </div>

      <AlertBanner type="error" message={error} />

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="flex items-center gap-2 text-xs font-semibold text-slate-500">
            <Database className="h-4 w-4 text-emerald-600" />
            حالة النظام وقاعدة البيانات
          </div>
          <div className="mt-2 flex items-center justify-between gap-2">
            <span
              className={`rounded-full border px-2.5 py-0.5 text-xs font-extrabold ${
                health?.status === 'ok'
                  ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                  : 'bg-rose-50 text-rose-700 border-rose-200'
              }`}
            >
              {health?.status === 'ok' ? 'يعمل بشكل طبيعي' : 'غير متاح'}
            </span>
            <span className="text-xs font-bold text-slate-500">
              {health ? `${health.dbLatencyMs} ms` : '—'}
            </span>
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="text-xs font-semibold text-slate-500">إجمالي الطلبات / النشطة الآن</div>
          <div className="text-2xl font-extrabold text-slate-900 mt-1">
            {metrics?.totalRequests ?? 0}
            <span className="text-sm font-bold text-blue-600 mr-2">
              ({metrics?.inFlightRequests ?? 0} نشط)
            </span>
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="text-xs font-semibold text-slate-500">متوسط زمن الاستجابة</div>
          <div className="text-2xl font-extrabold text-slate-900 mt-1">
            {metrics ? `${metrics.averageLatencyMs} ms` : '—'}
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          <div className="text-xs font-semibold text-slate-500">الذاكرة / مدة التشغيل</div>
          <div className="text-lg font-extrabold text-slate-900 mt-1">
            {metrics ? `${metrics.processMemoryMb} MB` : '—'}
          </div>
          <div className="text-xs text-slate-500 mt-0.5">
            التشغيل: {metrics ? formatUptime(metrics.uptimeSeconds) : '—'}
          </div>
        </div>
      </div>

      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="bg-white rounded-2xl border border-slate-200 p-4">
          <div className="text-xs font-semibold text-slate-500">أخطاء العميل (4xx)</div>
          <div className="text-xl font-extrabold text-slate-800 mt-1">
            {metrics?.clientErrors4xx ?? 0}
          </div>
        </div>
        <div className="bg-white rounded-2xl border border-slate-200 p-4">
          <div className="text-xs font-semibold text-slate-500">رفض صلاحيات (401/403)</div>
          <div className="text-xl font-extrabold text-amber-700 mt-1">
            {metrics?.authFailures ?? 0}
          </div>
        </div>
        <div className="bg-white rounded-2xl border border-slate-200 p-4">
          <div className="text-xs font-semibold text-slate-500">حظر Rate Limit / Lockout (429)</div>
          <div className="text-xl font-extrabold text-orange-700 mt-1">
            {metrics?.rateLimited429 ?? 0}
          </div>
        </div>
        <div className="bg-white rounded-2xl border border-slate-200 p-4">
          <div className="text-xs font-semibold text-slate-500">أخطاء السيرفر (5xx)</div>
          <div className="text-xl font-extrabold text-rose-700 mt-1">
            {metrics?.serverErrors5xx ?? 0}
          </div>
        </div>
      </div>

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <div className="flex items-center justify-between gap-2">
          <h3 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
            <ShieldAlert className="h-5 w-5 text-indigo-600" />
            سجل الأحداث الأمنية والإدارية (آخر {auditLogs.length} حدث)
          </h3>
        </div>

        {auditLogs.length === 0 ? (
          <p className="text-sm text-slate-500 py-6 text-center">لا توجد أحداث مسجلة بعد.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-xs text-right">
              <thead className="text-slate-500 border-b border-slate-200">
                <tr>
                  <th className="py-2.5 px-3">الوقت</th>
                  <th className="py-2.5 px-3">الحدث</th>
                  <th className="py-2.5 px-3">النتيجة</th>
                  <th className="py-2.5 px-3">المنفّذ</th>
                  <th className="py-2.5 px-3">الهدف</th>
                  <th className="py-2.5 px-3">IP</th>
                  <th className="py-2.5 px-3">Correlation ID</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {auditLogs.map((entry, idx) => (
                  <tr key={`${entry.correlationId ?? idx}-${entry.timestampUtc}`}>
                    <td className="py-2.5 px-3 whitespace-nowrap text-slate-600">
                      {new Date(entry.timestampUtc).toLocaleString('ar-EG')}
                    </td>
                    <td className="py-2.5 px-3 font-bold text-slate-800 whitespace-nowrap">
                      {EVENT_LABELS[entry.eventType] ?? entry.eventType}
                    </td>
                    <td className="py-2.5 px-3">
                      <span
                        className={`inline-block rounded-full border px-2.5 py-0.5 font-bold ${
                          OUTCOME_BADGE[entry.outcome] ?? 'bg-slate-100 text-slate-700 border-slate-200'
                        }`}
                      >
                        {entry.outcome}
                      </span>
                    </td>
                    <td className="py-2.5 px-3 text-slate-700">
                      {entry.actorPersonId ? `#${entry.actorPersonId}` : 'غير مسجل'}
                    </td>
                    <td className="py-2.5 px-3 text-slate-700" dir="ltr">
                      {entry.target ?? '—'}
                    </td>
                    <td className="py-2.5 px-3 text-slate-500 font-mono" dir="ltr">
                      {entry.clientIp ?? '—'}
                    </td>
                    <td className="py-2.5 px-3 text-slate-400 font-mono" dir="ltr">
                      {entry.correlationId ? entry.correlationId.slice(0, 10) : '—'}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
