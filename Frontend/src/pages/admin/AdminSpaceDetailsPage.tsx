import { useEffect, useState, type ReactNode } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowRight, BookOpen, GraduationCap, Star, Users, Wallet } from 'lucide-react';
import { API_BASE_URL, apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { Course, PagedResult, TeacherSpaceAdminOverview, TeacherUsageStatement } from '../../types/api';

const money = (value: number) => `${value.toLocaleString('ar-EG', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} جنيه`;

export function AdminSpaceDetailsPage() {
  const { teacherSpaceId } = useParams<{ teacherSpaceId: string }>();
  const spaceId = Number(teacherSpaceId);
  const [overview, setOverview] = useState<TeacherSpaceAdminOverview | null>(null);
  const [courses, setCourses] = useState<Course[]>([]);
  const [statements, setStatements] = useState<TeacherUsageStatement[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!Number.isSafeInteger(spaceId) || spaceId <= 0) {
      setError('رقم المساحة غير صحيح.');
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    Promise.all([
      apiRequest<TeacherSpaceAdminOverview>(`/api/teacher-spaces/${spaceId}/admin-overview`),
      apiRequest<PagedResult<Course>>(`/api/teacher-spaces/${spaceId}/courses?pageNumber=1&pageSize=200`),
      apiRequest<TeacherUsageStatement[]>(`/api/teacher-spaces/${spaceId}/usage-statements`),
    ])
      .then(([spaceOverview, coursePage, spaceStatements]) => {
        if (cancelled) return;
        setOverview(spaceOverview);
        setCourses(coursePage.items);
        setStatements(spaceStatements);
        setError('');
      })
      .catch((err: unknown) => {
        if (!cancelled) setError(err instanceof ApiError ? err.message : 'تعذر تحميل بيانات المساحة.');
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => { cancelled = true; };
  }, [spaceId]);

  const totalOutstanding = overview
    ? overview.unbilledVideoFeesAmount + overview.outstandingUsageStatementAmount
    : 0;

  return (
    <div className="space-y-6">
      <Link to="/admin/spaces" className="inline-flex items-center gap-2 text-sm font-bold text-blue-700 hover:text-blue-900">
        <ArrowRight className="h-4 w-4" /> العودة لقائمة المساحات
      </Link>

      <AlertBanner type="error" message={error} />
      {loading ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-12 text-center text-sm text-slate-500">جارٍ تحميل بيانات المساحة...</div>
      ) : overview && <>
        <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
          <div className="grid md:grid-cols-[220px_1fr]">
            <div className="aspect-square bg-gradient-to-bl from-blue-600 to-teal-500 flex items-center justify-center overflow-hidden">
              {overview.hasTeacherImage ? (
                <img src={`${API_BASE_URL}/api/teacher-spaces/${spaceId}/image`} alt={overview.teacherName} className="h-full w-full object-cover" />
              ) : <GraduationCap className="h-20 w-20 text-white" />}
            </div>
            <div className="flex flex-col justify-center gap-3 p-6 sm:p-8">
              <div className="flex flex-wrap items-center gap-3">
                <h1 className="text-2xl font-extrabold text-slate-900">{overview.spaceName}</h1>
                <StatusBadge status={overview.status} />
              </div>
              <p className="font-bold text-slate-700">المدرس: {overview.teacherName}</p>
              <p className="text-xs text-slate-500">رقم المساحة: #{overview.teacherSpaceId}</p>
              <p className="whitespace-pre-wrap text-sm leading-7 text-slate-600">
                {overview.description?.trim() || 'لم يضف المدرس وصفًا لمساحته حتى الآن.'}
              </p>
              <div className="flex flex-wrap items-center gap-1 text-amber-500" aria-label={`التقييم ${overview.averageRating.toFixed(1)} من 5`}>
                {[1, 2, 3, 4, 5].map((star) => <Star key={star} className={`h-4 w-4 ${star <= Math.round(overview.averageRating) ? 'fill-current' : ''}`} />)}
                <span className="mr-1 text-xs font-bold text-slate-600">
                  {overview.ratingCount ? `${overview.averageRating.toFixed(1)} من 5 · ${overview.ratingCount} تقييم` : 'لا توجد تقييمات بعد'}
                </span>
              </div>
            </div>
          </div>
        </section>

        <section className="grid grid-cols-2 gap-4 lg:grid-cols-4">
          <MetricCard icon={<Users className="h-5 w-5 text-blue-600" />} label="طلاب المساحة النشطون" value={String(overview.activeStudentMembers)} />
          <MetricCard icon={<Users className="h-5 w-5 text-emerald-600" />} label="تسجيلات أونلاين نشطة" value={String(overview.activeOnlineEnrollments)} />
          <MetricCard icon={<Users className="h-5 w-5 text-amber-600" />} label="تسجيلات أوفلاين نشطة" value={String(overview.activeOfflineEnrollments)} />
          <MetricCard icon={<BookOpen className="h-5 w-5 text-indigo-600" />} label="الكورسات المنشورة / الكل" value={`${overview.publishedCourseCount} / ${overview.courseCount}`} />
        </section>

        <section className="rounded-2xl border border-rose-200 bg-white p-6 space-y-4">
          <div className="flex items-center gap-2">
            <Wallet className="h-5 w-5 text-rose-600" />
            <h2 className="text-lg font-extrabold text-slate-900">المستحقات على المساحة</h2>
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <div className="rounded-xl bg-rose-50 p-4"><p className="text-xs text-slate-600">رسوم فيديو غير مفوترة</p><strong className="mt-1 block text-lg text-rose-700">{money(overview.unbilledVideoFeesAmount)}</strong></div>
            <div className="rounded-xl bg-rose-50 p-4"><p className="text-xs text-slate-600">كشوف فيديو غير مسددة ({overview.outstandingUsageStatementCount})</p><strong className="mt-1 block text-lg text-rose-700">{money(overview.outstandingUsageStatementAmount)}</strong></div>
          </div>
          <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 font-extrabold text-rose-800">الإجمالي: {money(totalOutstanding)}</div>
          <div className="space-y-2">
            <h3 className="font-bold text-slate-800">سجل كشوف رسوم الفيديو</h3>
            {statements.length ? statements.map((statement) => (
              <div key={statement.teacherUsageStatementId} className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 p-3 text-sm">
                <div><p className="font-bold text-slate-800">كشف {statement.billingMonth}/{statement.billingYear}</p><StatusBadge status={statement.status} /></div>
                <strong>{money(statement.totalVideoFeeAmount)}</strong>
              </div>
            )) : <p className="text-sm text-slate-500">لا توجد كشوف فيديو للمساحة.</p>}
          </div>
        </section>

        <section className="rounded-2xl border border-slate-200 bg-white p-6">
          <div className="mb-4 flex items-center gap-2">
            <BookOpen className="h-5 w-5 text-blue-600" />
            <h2 className="text-lg font-extrabold text-slate-900">كورسات المدرس ({overview.courseCount})</h2>
          </div>
          {courses.length ? (
            <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
              {courses.map((course) => (
                <article key={course.courseId} className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
                  <div className="relative aspect-square overflow-hidden bg-gradient-to-br from-blue-600 to-teal-500">
                    {course.hasImage ? <img src={`${API_BASE_URL}/api/courses/${course.courseId}/image`} alt={course.title} className="h-full w-full object-cover" /> : <div className="flex h-full items-center justify-center"><BookOpen className="h-16 w-16 text-white" /></div>}
                    <div className="absolute right-3 top-3"><StatusBadge status={course.isPublished ? 'Published' : 'Draft'} /></div>
                  </div>
                  <div className="space-y-2 p-4">
                    <h3 className="font-extrabold text-slate-900">{course.title}</h3>
                    {course.description && <p className="text-sm leading-6 text-slate-600 line-clamp-3">{course.description}</p>}
                    <div className="flex items-center justify-between text-xs text-slate-500"><span>كورس #{course.courseId}</span><strong className="text-sm text-blue-700">{money(course.originalPrice)}</strong></div>
                  </div>
                </article>
              ))}
            </div>
          ) : <p className="text-sm text-slate-500">لا توجد كورسات مضافة للمساحة.</p>}
        </section>
      </>}
    </div>
  );
}

function MetricCard({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-5">
      <div className="mb-3 flex h-10 w-10 items-center justify-center rounded-xl bg-slate-50">{icon}</div>
      <p className="text-xs text-slate-500">{label}</p>
      <strong className="mt-1 block text-2xl text-slate-900">{value}</strong>
    </div>
  );
}
