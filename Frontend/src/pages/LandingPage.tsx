import { Link } from 'react-router-dom';
import {
  BookOpen,
  ClipboardCheck,
  CreditCard,
  GraduationCap,
  ShieldCheck,
  Users,
  ArrowLeft,
} from 'lucide-react';
import { EduHubLogo } from '../components/EduHubLogo';
import { ThemeToggle } from '../components/ThemeToggle';
import { getDefaultRouteForSession, useAuth } from '../context/AuthContext';

const features = [
  {
    icon: <GraduationCap className="h-6 w-6 text-blue-600" />,
    bg: 'bg-blue-50',
    title: 'مساحة مستقلة لكل معلم',
    desc: 'كل معلم يمتلك مساحته التعليمية الخاصة لإدارة طلابه وكورساته ودروسه بسهولة.',
  },
  {
    icon: <BookOpen className="h-6 w-6 text-teal-600" />,
    bg: 'bg-teal-50',
    title: 'محتوى منظم لكل الصفوف',
    desc: 'دعم كامل لـ 12 صفًا دراسيًا (ابتدائي، إعدادي، ثانوي) مع أقسام ودروس وفيديوهات.',
  },
  {
    icon: <CreditCard className="h-6 w-6 text-amber-600" />,
    bg: 'bg-amber-50',
    title: 'دفع واضح ومباشر',
    desc: 'فوري وفودافون كاش للأونلاين مع رفع ومراجعة الإيصالات، ونقدي للأوفلاين.',
  },
  {
    icon: <ClipboardCheck className="h-6 w-6 text-indigo-600" />,
    bg: 'bg-indigo-50',
    title: 'امتحانات وواجبات ذكية',
    desc: 'تصحيح تلقائي للاختيار من متعدد وصح/خطأ، وتصحيح يدوي للأسئلة المقالية.',
  },
  {
    icon: <Users className="h-6 w-6 text-emerald-600" />,
    bg: 'bg-emerald-50',
    title: 'إدارة المساعدين بالصلاحيات',
    desc: 'صلاحيات دقيقة لكل مساعد داخل مساحة المعلم (سماح أو منع لكل إجراء).',
  },
  {
    icon: <ShieldCheck className="h-6 w-6 text-rose-600" />,
    bg: 'bg-rose-50',
    title: 'أمان عالٍ وحماية كاملة',
    desc: 'تسجيل دخول محمي بـ JWT وتجديد تلقائي للجلسات والتحقق الكامل من السيرفر.',
  },
];

export function LandingPage() {
  const { isAuthenticated, session } = useAuth();
  const dashboardRoute = session ? getDefaultRouteForSession(session) : '/login';

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col">
      {/* Header */}
      <header className="bg-white/90 backdrop-blur border-b border-slate-200/80 sticky top-0 z-20">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-18 flex items-center justify-between gap-4">
          <EduHubLogo size="md" subtitle="منصة التعليم المصرية" />
          <div className="flex items-center gap-2.5">
            <ThemeToggle />
            {isAuthenticated ? (
              <Link
                to={dashboardRoute}
                className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-blue-600 text-white text-sm font-bold hover:bg-blue-700 transition-colors shadow-sm"
              >
                <span>لوحة التحكم</span>
                <ArrowLeft className="h-4 w-4" />
              </Link>
            ) : (
              <>
                <Link
                  to="/login"
                  className="px-4 py-2 rounded-xl text-sm font-bold text-slate-700 hover:bg-slate-100 transition-colors"
                >
                  تسجيل الدخول
                </Link>
                <Link
                  to="/register"
                  className="px-5 py-2.5 rounded-xl bg-blue-600 text-white text-sm font-bold hover:bg-blue-700 transition-colors shadow-sm shadow-blue-600/20"
                >
                  إنشاء حساب
                </Link>
              </>
            )}
          </div>
        </div>
      </header>

      {/* Hero */}
      <section className="relative overflow-hidden bg-gradient-to-bl from-blue-700 via-blue-600 to-teal-600 text-white">
        <div className="absolute inset-0 bg-[radial-gradient(circle_at_20%_20%,rgba(255,255,255,0.16),transparent_45%)]" />
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-18 sm:py-24 relative">
          <div className="max-w-3xl">
            <span className="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full bg-white/15 border border-white/25 text-xs font-bold mb-6">
              مصممة لنظام التعليم المدرسي المصري
            </span>
            <h1 className="text-3xl sm:text-5xl font-extrabold leading-tight mb-6">
              منصة واحدة تجمع <span className="text-amber-300">المعلمين والطلاب</span> في تجربة تعليمية حديثة
            </h1>
            <p className="text-base sm:text-lg text-blue-50/95 leading-relaxed mb-8">
              أنشئ مساحتك التعليمية الخاصة، نظّم كورساتك ودروسك، تابع المدفوعات وإيصالات الطلاب،
              وأنشئ امتحانات وواجبات بتصحيح تلقائي ويدوي — في مكان واحد آمن وسهل الاستخدام.
            </p>
            <div className="flex flex-wrap items-center gap-3">
              <Link
                to={isAuthenticated ? dashboardRoute : '/register'}
                className="inline-flex items-center gap-2 px-6 py-3.5 rounded-xl bg-white text-blue-700 text-sm sm:text-base font-extrabold hover:bg-blue-50 transition-colors shadow-lg shadow-blue-900/20"
              >
                <span>{isAuthenticated ? 'الانتقال للوحة التحكم' : 'ابدأ الآن مجانًا'}</span>
                <ArrowLeft className="h-4 w-4" />
              </Link>
              {!isAuthenticated && (
                <Link
                  to="/login"
                  className="inline-flex items-center gap-2 px-6 py-3.5 rounded-xl bg-white/10 text-white border border-white/30 text-sm sm:text-base font-bold hover:bg-white/20 transition-colors"
                >
                  لدي حساب بالفعل
                </Link>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* Features */}
      <section className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16 sm:py-20 flex-1">
        <div className="text-center max-w-2xl mx-auto mb-12">
          <h2 className="text-2xl sm:text-3xl font-extrabold text-slate-900 mb-3">
            كل ما تحتاجه لإدارة التعليم في مكان واحد
          </h2>
          <p className="text-slate-600">
            واجهة عربية واضحة ومريحة للطلاب والمعلمين والمساعدين وإدارة المنصة.
          </p>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
          {features.map((feature) => (
            <div
              key={feature.title}
              className="bg-white rounded-2xl border border-slate-200 p-6 hover:border-blue-200 hover:shadow-md transition-all"
            >
              <div className={`h-12 w-12 rounded-xl ${feature.bg} flex items-center justify-center mb-4`}>
                {feature.icon}
              </div>
              <h3 className="text-lg font-extrabold text-slate-900 mb-2">{feature.title}</h3>
              <p className="text-sm text-slate-600 leading-relaxed">{feature.desc}</p>
            </div>
          ))}
        </div>
      </section>

      {/* Footer */}
      <footer className="bg-white border-t border-slate-200 py-6">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col sm:flex-row items-center justify-between gap-3 text-sm text-slate-500">
          <EduHubLogo size="sm" />
          <p>© {new Date().getFullYear()} EduHub — جميع الحقوق محفوظة.</p>
        </div>
      </footer>
    </div>
  );
}
