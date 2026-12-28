import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { AlertCircle, Loader2, Lock, Phone } from 'lucide-react';
import { EduHubLogo } from '../components/EduHubLogo';
import { ThemeToggle } from '../components/ThemeToggle';
import { getDefaultRouteForSession, useAuth } from '../context/AuthContext';
import { ApiError } from '../api/client';

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();

  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setError('');
    setLoading(true);

    try {
      const session = await login(phone.trim(), password);
      navigate(getDefaultRouteForSession(session), { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.status === 401 ? 'رقم الهاتف أو كلمة المرور غير صحيحة.' : err.message);
      } else {
        setError('تعذر الاتصال بالخادم. تأكد من تشغيل الـ API.');
      }
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col lg:flex-row">
      {/* Right panel (Form) */}
      <div className="flex-1 flex items-center justify-center p-6 sm:p-10">
        <div className="w-full max-w-md">
          <div className="flex items-center justify-between gap-3 mb-8">
            <Link to="/" className="inline-block">
              <EduHubLogo size="lg" subtitle="منصة التعليم المصرية" />
            </Link>
            <ThemeToggle />
          </div>

          <div className="bg-white rounded-2xl border border-slate-200 p-6 sm:p-8 shadow-sm">
            <h1 className="text-2xl font-extrabold text-slate-900 mb-1.5">تسجيل الدخول</h1>
            <p className="text-sm text-slate-500 mb-6">
              أدخل رقم هاتفك وكلمة المرور للوصول إلى حسابك.
            </p>

            {error && (
              <div className="mb-5 flex items-start gap-2.5 rounded-xl bg-rose-50 border border-rose-200 p-3.5 text-sm text-rose-700">
                <AlertCircle className="h-5 w-5 shrink-0 mt-0.5" />
                <span>{error}</span>
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-4">
              <div>
                <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="phone">
                  رقم الهاتف
                </label>
                <div className="relative">
                  <Phone className="h-4 w-4 text-slate-400 absolute right-3.5 top-1/2 -translate-y-1/2" />
                  <input
                    id="phone"
                    type="tel"
                    required
                    value={phone}
                    onChange={(e) => setPhone(e.target.value)}
                    placeholder="01000000000"
                    className="w-full rounded-xl border border-slate-300 bg-white pr-10 pl-4 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
                    dir="ltr"
                  />
                </div>
              </div>

              <div>
                <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="password">
                  كلمة المرور
                </label>
                <div className="relative">
                  <Lock className="h-4 w-4 text-slate-400 absolute right-3.5 top-1/2 -translate-y-1/2" />
                  <input
                    id="password"
                    type="password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder="••••••••"
                    className="w-full rounded-xl border border-slate-300 bg-white pr-10 pl-4 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
                    dir="ltr"
                  />
                </div>
              </div>

              <button
                type="submit"
                disabled={loading}
                className="w-full flex items-center justify-center gap-2 rounded-xl bg-blue-600 text-white py-3 text-sm font-extrabold hover:bg-blue-700 disabled:opacity-60 transition-colors cursor-pointer"
              >
                {loading && <Loader2 className="h-4 w-4 animate-spin" />}
                <span>{loading ? 'جارٍ تسجيل الدخول...' : 'دخول'}</span>
              </button>

              <div className="text-left">
                <Link to="/forgot-password" className="text-xs font-bold text-blue-600 hover:underline">
                  نسيت كلمة المرور؟
                </Link>
              </div>
            </form>

            <p className="mt-6 text-center text-sm text-slate-600">
              ليس لديك حساب؟{' '}
              <Link to="/register" className="font-bold text-blue-600 hover:underline">
                إنشاء حساب جديد
              </Link>
            </p>
          </div>
        </div>
      </div>

      {/* Left visual panel */}
      <div className="hidden lg:flex lg:w-1/2 bg-gradient-to-bl from-blue-700 via-blue-600 to-teal-600 text-white p-14 flex-col justify-between">
        <EduHubLogo size="md" light subtitle="تعلّم بوضوح وتنظيم" />
        <div className="max-w-lg space-y-4">
          <h2 className="text-3xl font-extrabold leading-snug">
            أهلاً بك مجددًا في EduHub
          </h2>
          <p className="text-blue-50/90 leading-relaxed">
            تابع كورساتك، ارفع إيصالات الدفع، حل امتحاناتك، وتابع كل جديد من معلميك في واجهة سريعة وآمنة.
          </p>
        </div>
        <div />
      </div>
    </div>
  );
}
