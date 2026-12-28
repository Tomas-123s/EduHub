import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { AlertCircle, Loader2 } from 'lucide-react';
import { EduHubLogo } from '../components/EduHubLogo';
import { ThemeToggle } from '../components/ThemeToggle';
import { apiRequest, ApiError } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { getStudyYearArabicName } from '../utils/studyYears';
import type { StudyYear } from '../types/api';

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();

  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [studyYears, setStudyYears] = useState<StudyYear[]>([]);
  const [studyYearId, setStudyYearId] = useState<string>('');
  const [loadingYears, setLoadingYears] = useState(true);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    let active = true;
    setLoadingYears(true);
    apiRequest<StudyYear[]>('/api/study-years', { skipAuth: true })
      .then((data) => {
        if (!active) return;
        setStudyYears(data);
        if (data.length > 0) {
          setStudyYearId(String(data[0].studyYearId));
        }
      })
      .catch(() => {
        if (active) setError('تعذر تحميل الصفوف الدراسية من الخادم.');
      })
      .finally(() => {
        if (active) setLoadingYears(false);
      });

    return () => {
      active = false;
    };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setError('');
    setSubmitting(true);

    try {
      const response = await register({
        fullName: fullName.trim(),
        phone: phone.trim(),
        email: email.trim(),
        password,
        accountType: 'Student',
        studentStudyYearId: Number(studyYearId),
      });
      navigate('/verify-email', { replace: true, state: { email: response.email } });
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError('تعذر الاتصال بالخادم. تأكد من تشغيل الـ API.');
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="min-h-screen bg-slate-50 flex items-center justify-center p-6 sm:p-10">
      <div className="w-full max-w-xl">
        <div className="flex items-center justify-between gap-3 mb-6">
          <Link to="/" className="inline-block">
            <EduHubLogo size="lg" subtitle="منصة التعليم المصرية" />
          </Link>
          <ThemeToggle />
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-6 sm:p-8 shadow-sm">
          <h1 className="text-2xl font-extrabold text-slate-900 mb-1.5">إنشاء حساب طالب جديد</h1>
          <p className="text-sm text-slate-500 mb-6">
            التسجيل العام مخصص لحسابات الطلاب فقط. يتم إنشاء حسابات المعلمين عن طريق إدارة المنصة،
            وحسابات المساعدين عن طريق المعلم صاحب المساحة.
          </p>

          {error && (
            <div className="mb-5 flex items-start gap-2.5 rounded-xl bg-rose-50 border border-rose-200 p-3.5 text-sm text-rose-700">
              <AlertCircle className="h-5 w-5 shrink-0 mt-0.5" />
              <span>{error}</span>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="fullName">
                  الاسم الكامل
                </label>
                <input
                  id="fullName"
                  type="text"
                  required
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  placeholder="أحمد محمد علي"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
                />
              </div>

              <div>
                <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="phone">
                  رقم الهاتف (للدخول)
                </label>
                <input
                  id="phone"
                  type="tel"
                  required
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  placeholder="01000000000"
                  dir="ltr"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="email">
                  البريد الإلكتروني (للتفعيل واستعادة كلمة المرور)
                </label>
                <input
                  id="email"
                  type="email"
                  required
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="name@example.com"
                  dir="ltr"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
                />
              </div>

              <div>
                <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="password">
                  كلمة المرور
                </label>
                <input
                  id="password"
                  type="password"
                  required
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="••••••••"
                  dir="ltr"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-bold text-slate-700 mb-1.5" htmlFor="studyYear">
                الصف الدراسي
              </label>
              <select
                id="studyYear"
                required
                disabled={loadingYears || studyYears.length === 0}
                value={studyYearId}
                onChange={(e) => setStudyYearId(e.target.value)}
                className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none disabled:bg-slate-100"
              >
                {loadingYears && <option>جارٍ التحميل...</option>}
                {studyYears.map((y) => (
                  <option key={y.studyYearId} value={y.studyYearId}>
                    {getStudyYearArabicName(y)}
                  </option>
                ))}
              </select>
            </div>

            <button
              type="submit"
              disabled={submitting || !studyYearId}
              className="w-full flex items-center justify-center gap-2 rounded-xl bg-blue-600 text-white py-3 text-sm font-extrabold hover:bg-blue-700 disabled:opacity-60 transition-colors cursor-pointer mt-2"
            >
              {submitting && <Loader2 className="h-4 w-4 animate-spin" />}
              <span>{submitting ? 'جارٍ إنشاء الحساب...' : 'إنشاء حساب طالب'}</span>
            </button>
          </form>

          <p className="mt-6 text-center text-sm text-slate-600">
            لديك حساب بالفعل؟{' '}
            <Link to="/login" className="font-bold text-blue-600 hover:underline">
              تسجيل الدخول
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
