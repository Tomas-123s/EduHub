import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { Loader2, UserPlus } from 'lucide-react';
import { EduHubLogo } from '../components/EduHubLogo';
import { ThemeToggle } from '../components/ThemeToggle';
import { AlertBanner } from '../components/AlertBanner';
import { apiRequest, ApiError } from '../api/client';
import { getDefaultRouteForSession, useAuth } from '../context/AuthContext';
import type { AuthResponse } from '../types/api';

interface InviteInfo {
  accountType: 'Teacher' | 'Assistant';
  teacherSpaceName: string | null;
  expiresAtUtc: string;
}

export function AcceptInvitePage() {
  const { token } = useParams<{ token: string }>();
  const navigate = useNavigate();
  const { applySession } = useAuth();

  const [inviteInfo, setInviteInfo] = useState<InviteInfo | null>(null);
  const [checking, setChecking] = useState(true);
  const [loadError, setLoadError] = useState('');

  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!token) {
      setLoadError('رابط الدعوة غير صالح.');
      setChecking(false);
      return;
    }

    let active = true;
    apiRequest<InviteInfo>(`/api/invites/${encodeURIComponent(token)}`, { skipAuth: true })
      .then((info) => {
        if (active) setInviteInfo(info);
      })
      .catch((err) => {
        if (active) {
          setLoadError(
            err instanceof ApiError
              ? err.message
              : 'رابط الدعوة غير صالح أو منتهي الصلاحية أو مستخدم بالفعل.',
          );
        }
      })
      .finally(() => {
        if (active) setChecking(false);
      });

    return () => {
      active = false;
    };
  }, [token]);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!token) return;
    setError('');
    setSubmitting(true);
    try {
      const auth = await apiRequest<AuthResponse>('/api/invites/accept', {
        method: 'POST',
        skipAuth: true,
        skipRefresh: true,
        body: JSON.stringify({
          token,
          fullName: fullName.trim(),
          phone: phone.trim(),
          email: email.trim() ? email.trim() : null,
          password,
        }),
      });
      applySession(auth);
      navigate(getDefaultRouteForSession(auth), { replace: true });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الحساب.');
    } finally {
      setSubmitting(false);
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
          {checking ? (
            <div className="flex items-center justify-center gap-2 py-8 text-slate-500 text-sm">
              <Loader2 className="h-5 w-5 animate-spin" />
              جارٍ التحقق من رابط الدعوة...
            </div>
          ) : loadError || !inviteInfo ? (
            <div className="space-y-4">
              <AlertBanner type="error" message={loadError || 'رابط الدعوة غير صالح.'} />
              <Link
                to="/login"
                className="block text-center rounded-xl bg-blue-600 text-white py-2.5 text-sm font-bold hover:bg-blue-700"
              >
                العودة لتسجيل الدخول
              </Link>
            </div>
          ) : (
            <>
              <div className="flex items-center gap-3">
                <div className="h-11 w-11 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center shrink-0">
                  <UserPlus className="h-6 w-6" />
                </div>
                <div>
                  <h1 className="text-xl font-extrabold text-slate-900">
                    {inviteInfo.accountType === 'Teacher'
                      ? 'دعوة إنشاء حساب معلم'
                      : 'دعوة إنشاء حساب مساعد'}
                  </h1>
                  <p className="text-xs text-slate-500">
                    {inviteInfo.accountType === 'Assistant' && inviteInfo.teacherSpaceName
                      ? `للانضمام إلى مساحة: ${inviteInfo.teacherSpaceName}`
                      : 'أكمل بياناتك لإنشاء حسابك (الرابط يعمل مرة واحدة فقط).'}
                  </p>
                </div>
              </div>

              <AlertBanner type="error" message={error} />

              <form onSubmit={handleSubmit} className="space-y-4">
                <div>
                  <label className="block text-sm font-bold text-slate-700 mb-1.5">
                    الاسم الكامل
                  </label>
                  <input
                    type="text"
                    required
                    value={fullName}
                    onChange={(e) => setFullName(e.target.value)}
                    placeholder="اكتب اسمك الكامل"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
                  />
                </div>

                <div>
                  <label className="block text-sm font-bold text-slate-700 mb-1.5">
                    رقم الهاتف (للدخول)
                  </label>
                  <input
                    type="tel"
                    required
                    value={phone}
                    onChange={(e) => setPhone(e.target.value)}
                    placeholder="01000000000"
                    dir="ltr"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
                  />
                </div>

                <div>
                  <label className="block text-sm font-bold text-slate-700 mb-1.5">
                    البريد الإلكتروني (اختياري)
                  </label>
                  <input
                    type="email"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    placeholder="name@example.com"
                    dir="ltr"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
                  />
                </div>

                <div>
                  <label className="block text-sm font-bold text-slate-700 mb-1.5">
                    كلمة المرور
                  </label>
                  <input
                    type="password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder="••••••••"
                    dir="ltr"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
                  />
                </div>

                <button
                  type="submit"
                  disabled={submitting}
                  className="w-full flex items-center justify-center gap-2 rounded-xl bg-blue-600 text-white py-3 text-sm font-extrabold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
                >
                  {submitting && <Loader2 className="h-4 w-4 animate-spin" />}
                  إنشاء الحساب والدخول
                </button>
              </form>
            </>
          )}
        </div>
      </div>
    </div>
  );
}
