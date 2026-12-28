import { useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { Loader2, MailCheck } from 'lucide-react';
import { EduHubLogo } from '../components/EduHubLogo';
import { ThemeToggle } from '../components/ThemeToggle';
import { AlertBanner } from '../components/AlertBanner';
import { ApiError } from '../api/client';
import { getDefaultRouteForSession, useAuth } from '../context/AuthContext';

export function VerifyEmailPage() {
  const { verifyEmail, resendVerification } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const initialEmail = (location.state as { email?: string } | null)?.email ?? '';

  const [email, setEmail] = useState(initialEmail);
  const [code, setCode] = useState('');
  const [loading, setLoading] = useState(false);
  const [resending, setResending] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    setLoading(true);
    try {
      const session = await verifyEmail(email.trim(), code.trim());
      navigate(getDefaultRouteForSession(session), { replace: true });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'كود التحقق غير صحيح أو منتهي الصلاحية.');
    } finally {
      setLoading(false);
    }
  }

  async function handleResend() {
    if (!email.trim()) return;
    setError('');
    setSuccess('');
    setResending(true);
    try {
      const res = await resendVerification(email.trim());
      setSuccess(res.message);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إعادة إرسال الكود.');
    } finally {
      setResending(false);
    }
  }

  return (
    <div className="min-h-screen bg-slate-50 flex items-center justify-center p-6">
      <div className="w-full max-w-md">
        <div className="flex items-center justify-between gap-3 mb-6">
          <Link to="/">
            <EduHubLogo size="lg" subtitle="منصة التعليم المصرية" />
          </Link>
          <ThemeToggle />
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-6 sm:p-8 shadow-sm space-y-5">
          <div className="flex items-center gap-3">
            <div className="h-11 w-11 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center shrink-0">
              <MailCheck className="h-6 w-6" />
            </div>
            <div>
              <h1 className="text-xl font-extrabold text-slate-900">تفعيل الحساب</h1>
              <p className="text-xs text-slate-500">أدخل الكود المكوّن من 6 أرقام المرسل لبريدك.</p>
            </div>
          </div>

          <AlertBanner type="error" message={error} />
          <AlertBanner type="success" message={success} />

          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label className="block text-sm font-bold text-slate-700 mb-1.5">
                البريد الإلكتروني
              </label>
              <input
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                dir="ltr"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
              />
            </div>

            <div>
              <label className="block text-sm font-bold text-slate-700 mb-1.5">
                كود التحقق (6 أرقام)
              </label>
              <input
                type="text"
                required
                maxLength={6}
                value={code}
                onChange={(e) => setCode(e.target.value.replace(/\D/g, ''))}
                placeholder="123456"
                dir="ltr"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-3 text-center text-lg font-extrabold tracking-[0.4em] outline-none focus:border-blue-600"
              />
            </div>

            <button
              type="submit"
              disabled={loading || code.length !== 6}
              className="w-full flex items-center justify-center gap-2 rounded-xl bg-blue-600 text-white py-3 text-sm font-extrabold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
            >
              {loading && <Loader2 className="h-4 w-4 animate-spin" />}
              تأكيد وتفعيل الحساب
            </button>
          </form>

          <div className="flex items-center justify-between text-xs pt-1">
            <button
              type="button"
              disabled={resending || !email.trim()}
              onClick={() => void handleResend()}
              className="font-bold text-blue-600 hover:underline disabled:opacity-50 cursor-pointer"
            >
              {resending ? 'جارٍ الإرسال...' : 'إعادة إرسال الكود'}
            </button>
            <Link to="/login" className="text-slate-500 hover:underline">
              العودة لتسجيل الدخول
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
