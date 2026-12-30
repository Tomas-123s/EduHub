import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import { ArrowRight, BookOpen, GraduationCap, MessageSquare, Star } from 'lucide-react';
import { API_BASE_URL, apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import { useAuth } from '../../context/AuthContext';
import type {
  Course,
  PagedResult,
  SpaceMember,
  TeacherPost,
  TeacherSpaceSummary,
} from '../../types/api';

export function StudentSpaceDetailPage() {
  const { teacherSpaceId } = useParams<{ teacherSpaceId: string }>();
  const numericSpaceId = Number(teacherSpaceId);
  const location = useLocation();
  const stateSpace = (location.state as { space?: TeacherSpaceSummary } | null)?.space ?? null;
  const { account } = useAuth();

  const [space, setSpace] = useState<TeacherSpaceSummary | null>(stateSpace);
  const [forMyYearOnly, setForMyYearOnly] = useState(true);
  const [membership, setMembership] = useState<SpaceMember | null>(null);
  const [courses, setCourses] = useState<Course[]>([]);
  const [posts, setPosts] = useState<TeacherPost[]>([]);
  const [loading, setLoading] = useState(true);

  const [enrollMode, setEnrollMode] = useState<'Online' | 'Offline'>('Online');
  const [createdEnrollmentId, setCreatedEnrollmentId] = useState<number | null>(null);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [myRating, setMyRating] = useState<number | null>(null);
  const [ratingSaving, setRatingSaving] = useState(false);

  const loadData = useCallback(async () => {
    if (!numericSpaceId || !account) return;
    setLoading(true);
    setError('');

    try {
      const [allSpaces, coursesPage, visiblePosts] = await Promise.all([
        apiRequest<TeacherSpaceSummary[]>('/api/teacher-spaces/browse'),
        apiRequest<PagedResult<Course>>(
          `/api/teacher-spaces/${numericSpaceId}/courses?publishedOnly=true&forMyStudyYear=${forMyYearOnly}&pageNumber=1&pageSize=50`,
        ),
        apiRequest<TeacherPost[]>(`/api/teacher-spaces/${numericSpaceId}/posts/visible`),
      ]);

      const found = allSpaces.find((s) => s.teacherSpaceId === numericSpaceId) ?? null;
      if (found) setSpace(found);

      setCourses(coursesPage.items);
      setPosts(visiblePosts);

      try {
        const activeMember = await apiRequest<SpaceMember>(
          `/api/teacher-spaces/${numericSpaceId}/members/active/${account.personId}`,
        );
        setMembership(activeMember);
        const currentRating = await apiRequest<number | null>(`/api/teacher-spaces/${numericSpaceId}/rating`);
        setMyRating(currentRating);
      } catch {
        setMembership(null);
        setMyRating(null);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل بيانات المساحة.');
    } finally {
      setLoading(false);
    }
  }, [numericSpaceId, account, forMyYearOnly]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  async function handleEnroll(courseId: number) {
    if (!membership) {
      setError('يجب أن تكون عضوًا نشطًا في هذه المساحة قبل التسجيل في كورس.');
      return;
    }
    setError('');
    setSuccess('');
    try {
      const result = await apiRequest<{ courseEnrollmentId: number }>('/api/enrollments', {
        method: 'POST',
        body: JSON.stringify({
          courseId,
          spaceMemberId: membership.spaceMemberId,
          mode: enrollMode,
        }),
      });
      setCreatedEnrollmentId(enrollMode === 'Online' ? result.courseEnrollmentId : null);
      setSuccess(
        `تم إنشاء طلب التسجيل رقم #${result.courseEnrollmentId} (${enrollMode === 'Online' ? 'أونلاين' : 'أوفلاين'}).`,
      );
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر التسجيل في الكورس.');
    }
  }

  async function handleCreatePayment() {
    if (!createdEnrollmentId) return;
    setError('');
    setSuccess('');
    try {
      const result = await apiRequest<{ coursePaymentId: number; checkoutUrl: string }>('/api/course-payments', {
        method: 'POST',
        body: JSON.stringify({
          courseEnrollmentId: createdEnrollmentId,
          paymentMethod: 'Gateway',
          discountId: null,
        }),
      });
      window.location.assign(result.checkoutUrl);
      setSuccess(`تم إنشاء سجل الدفع رقم #${result.coursePaymentId}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء سجل الدفع.');
    }
  }

  async function handleRate(rating: number) {
    setRatingSaving(true);
    setError('');
    setSuccess('');
    try {
      await apiRequest<void>(`/api/teacher-spaces/${numericSpaceId}/rating`, {
        method: 'POST',
        body: JSON.stringify({ rating }),
      });
      setMyRating(rating);
      const refreshed = await apiRequest<TeacherSpaceSummary[]>('/api/teacher-spaces/browse');
      const updatedSpace = refreshed.find((item) => item.teacherSpaceId === numericSpaceId);
      if (updatedSpace) setSpace(updatedSpace);
      setSuccess('تم تسجيل تقييمك. يمكنك تغييره في أي وقت أثناء عضويتك النشطة.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تسجيل التقييم.');
    } finally {
      setRatingSaving(false);
    }
  }


  return (
    <div className="space-y-6">
      <Link
        to="/student/spaces"
        className="inline-flex items-center gap-1.5 text-sm font-bold text-slate-600 hover:text-blue-600"
      >
        <ArrowRight className="h-4 w-4" />
        العودة لمساحات المعلمين
      </Link>

      {/* TeacherSpace Header */}
      <div className="bg-white rounded-2xl border border-slate-200 p-5 sm:p-6 flex flex-col sm:flex-row items-center sm:items-start gap-5">
        <div className="h-28 w-28 rounded-2xl overflow-hidden bg-gradient-to-bl from-blue-600 to-teal-500 flex items-center justify-center text-white shrink-0">
          {space?.hasTeacherImage ? (
            <img
              src={`${API_BASE_URL}/api/teacher-spaces/${numericSpaceId}/image`}
              alt={space.teacherName}
              className="h-full w-full object-cover"
            />
          ) : (
            <GraduationCap className="h-12 w-12" />
          )}
        </div>
        <div className="flex-1 text-center sm:text-right space-y-1.5">
          <h2 className="text-xl sm:text-2xl font-extrabold text-slate-900">
            {space?.name ?? `مساحة #${numericSpaceId}`}
          </h2>
          {space?.teacherName && (
            <p className="text-sm font-semibold text-slate-500">المدرس: {space.teacherName}</p>
          )}
          {space?.description && <p className="pt-2 text-sm leading-7 text-slate-600">{space.description}</p>}
          {space && <div className="flex items-center justify-center gap-1 pt-2 text-amber-500 sm:justify-start">
            {[1, 2, 3, 4, 5].map((star) => <Star key={star} className={`h-4 w-4 ${star <= Math.round(space.averageRating) ? 'fill-current' : ''}`} />)}
            <span className="mr-1 text-xs font-bold text-slate-600">{space.ratingCount ? `${space.averageRating.toFixed(1)} من 5 (${space.ratingCount} تقييم)` : 'لا توجد تقييمات بعد'}</span>
          </div>}
          {membership && <div className="flex items-center justify-center gap-1 pt-1 sm:justify-start" aria-label="قيّم المدرس من نجمة إلى خمس نجوم">
            <span className="ml-2 text-xs font-bold text-slate-600">تقييمك:</span>
            {[1, 2, 3, 4, 5].map((star) => <button key={star} type="button" disabled={ratingSaving} onClick={() => void handleRate(star)} aria-label={`${star} نجوم`} className="disabled:opacity-50">
              <Star className={`h-5 w-5 ${star <= (myRating ?? 0) ? 'fill-amber-400 text-amber-500' : 'text-slate-300'} hover:fill-amber-300 hover:text-amber-400`} />
            </button>)}
          </div>}
          <div className="pt-1 flex flex-wrap justify-center sm:justify-start gap-2">
            {membership ? (
              <span className="px-3 py-1 rounded-full bg-emerald-50 text-emerald-700 text-xs font-bold border border-emerald-200">
                عضويتك نشطة (#{membership.spaceMemberId})
              </span>
            ) : (
              <span className="px-3 py-1 rounded-full bg-amber-50 text-amber-700 text-xs font-bold border border-amber-200">
                غير منضم للمساحة بعد
              </span>
            )}
          </div>
        </div>
      </div>

      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      {/* Courses Section with Grade Filter */}
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h3 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
            <BookOpen className="h-5 w-5 text-blue-600" />
            {forMyYearOnly ? 'كورسات صفّي الدراسي' : 'جميع كورسات المدرس'}
          </h3>
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => setForMyYearOnly(true)}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-bold border cursor-pointer ${
                forMyYearOnly
                  ? 'bg-blue-600 text-white border-blue-600'
                  : 'bg-white text-slate-600 border-slate-200'
              }`}
            >
              صفّي الدراسي فقط
            </button>
            <button
              type="button"
              onClick={() => setForMyYearOnly(false)}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-bold border cursor-pointer ${
                !forMyYearOnly
                  ? 'bg-blue-600 text-white border-blue-600'
                  : 'bg-white text-slate-600 border-slate-200'
              }`}
            >
              كل الكورسات
            </button>
            <select
              value={enrollMode}
              onChange={(e) => setEnrollMode(e.target.value as 'Online' | 'Offline')}
              className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold"
            >
              <option value="Online">تسجيل أونلاين</option>
              <option value="Offline">تسجيل أوفلاين</option>
            </select>
          </div>
        </div>

        {loading ? (
          <p className="text-sm text-slate-500 py-6 text-center">جارٍ تحميل الكورسات...</p>
        ) : courses.length === 0 ? (
          <div className="bg-white rounded-2xl border border-dashed border-slate-300 p-8 text-center text-sm text-slate-500">
            {forMyYearOnly
              ? 'لا توجد كورسات منشورة لصفّك الدراسي في هذه المساحة حاليًا.'
              : 'لا توجد كورسات منشورة في هذه المساحة حاليًا.'}
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {courses.map((c) => (
              <div
                key={c.courseId}
                className="overflow-hidden bg-white rounded-2xl border border-slate-200"
              >
                <div className="aspect-square w-full overflow-hidden bg-gradient-to-br from-blue-600 to-teal-500 flex items-center justify-center">
                  {c.hasImage ? <img src={`${API_BASE_URL}/api/courses/${c.courseId}/image`} alt={c.title} className="h-full w-full object-cover" /> : <BookOpen className="h-16 w-16 text-white" />}
                </div>
                <div className="space-y-3 p-5">
                <div className="flex items-start justify-between gap-2">
                  <h4 className="font-extrabold text-slate-900">{c.title}</h4>
                  <StatusBadge status="Active" />
                </div>
                {c.description && (
                  <p className="text-xs text-slate-500 line-clamp-2">{c.description}</p>
                )}
                <p className="text-sm font-bold text-blue-600">{c.originalPrice} ج.م</p>
                <button
                  type="button"
                  onClick={() => void handleEnroll(c.courseId)}
                  className="w-full rounded-xl bg-blue-600 text-white py-2 text-xs font-bold hover:bg-blue-700 cursor-pointer"
                >
                  تسجيل ({enrollMode === 'Online' ? 'أونلاين' : 'أوفلاين'})
                </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {createdEnrollmentId && enrollMode === 'Online' && (
        <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
          <h3 className="text-base font-extrabold text-slate-900">
            إتمام الدفع للتسجيل #{createdEnrollmentId}
          </h3>
          <div className="flex flex-col sm:flex-row gap-3">

            <button
              type="button"
              onClick={() => void handleCreatePayment()}
              className="rounded-xl bg-teal-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-teal-700 cursor-pointer"
            >
              إنشاء طلب دفع
            </button>
          </div>
        </div>
      )}



      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-3">
        <h3 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
          <MessageSquare className="h-5 w-5 text-amber-600" />
          إعلانات وبوستات المعلم
        </h3>
        {posts.length === 0 ? (
          <p className="text-sm text-slate-500">لا توجد بوستات ظاهرة لك في هذه المساحة.</p>
        ) : (
          posts.map((p) => (
            <div
              key={p.teacherPostId}
              className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm text-slate-800 whitespace-pre-wrap"
            >
              {p.content}
            </div>
          ))
        )}
      </div>
    </div>
  );
}
