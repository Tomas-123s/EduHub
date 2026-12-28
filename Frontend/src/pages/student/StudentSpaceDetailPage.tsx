import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import { ArrowRight, BookOpen, GraduationCap, MessageSquare, Upload } from 'lucide-react';
import { API_BASE_URL, apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import { ReceiptList } from '../../components/ReceiptList';
import { useAuth } from '../../context/AuthContext';
import type {
  Course,
  PagedResult,
  ReceiptMetadataResponse,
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
  const [paymentMethod, setPaymentMethod] = useState<'Fawry' | 'VodafoneCash' | 'OfflineCash'>('VodafoneCash');
  const [createdEnrollmentId, setCreatedEnrollmentId] = useState<number | null>(null);
  const [paymentId, setPaymentId] = useState('');
  const [receiptFile, setReceiptFile] = useState<File | null>(null);
  const [receipts, setReceipts] = useState<ReceiptMetadataResponse[]>([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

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
      } catch {
        setMembership(null);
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
      setCreatedEnrollmentId(result.courseEnrollmentId);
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
      const result = await apiRequest<{ coursePaymentId: number }>('/api/course-payments', {
        method: 'POST',
        body: JSON.stringify({
          courseEnrollmentId: createdEnrollmentId,
          paymentMethod,
          discountId: null,
        }),
      });
      setPaymentId(String(result.coursePaymentId));
      setSuccess(`تم إنشاء سجل الدفع رقم #${result.coursePaymentId}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء سجل الدفع.');
    }
  }

  async function handleUploadReceipt(e: FormEvent) {
    e.preventDefault();
    if (!paymentId || !receiptFile) return;
    setError('');
    setSuccess('');
    const formData = new FormData();
    formData.append('file', receiptFile);
    try {
      await apiRequest(`/api/course-payments/${Number(paymentId)}/receipts`, {
        method: 'POST',
        body: formData,
      });
      setSuccess('تم رفع إيصال الدفع بنجاح وهو الآن قيد مراجعة المعلم.');
      setReceiptFile(null);
      const list = await apiRequest<ReceiptMetadataResponse[]>(
        `/api/course-payments/${Number(paymentId)}/receipts`,
      );
      setReceipts(list);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر رفع الإيصال.');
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
                className="bg-white rounded-2xl border border-slate-200 p-5 space-y-3"
              >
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
            ))}
          </div>
        )}
      </div>

      {createdEnrollmentId && (
        <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
          <h3 className="text-base font-extrabold text-slate-900">
            إتمام الدفع للتسجيل #{createdEnrollmentId}
          </h3>
          <div className="flex flex-col sm:flex-row gap-3">
            <select
              value={paymentMethod}
              onChange={(e) =>
                setPaymentMethod(e.target.value as 'Fawry' | 'VodafoneCash' | 'OfflineCash')
              }
              className="rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm"
            >
              <option value="VodafoneCash">فودافون كاش</option>
              <option value="Fawry">فوري</option>
              <option value="OfflineCash">نقدي للمعلم (أوفلاين)</option>
            </select>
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

      <form
        onSubmit={handleUploadReceipt}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h3 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
          <Upload className="h-5 w-5 text-blue-600" />
          رفع إيصال الدفع (فوري / فودافون كاش)
        </h3>
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <input
            type="number"
            required
            value={paymentId}
            onChange={(e) => setPaymentId(e.target.value)}
            placeholder="رقم الدفع (CoursePaymentId)"
            className="rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
          <input
            type="file"
            accept="image/jpeg,image/png"
            onChange={(e) => setReceiptFile(e.target.files?.[0] ?? null)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-xs bg-white"
          />
          <button
            type="submit"
            disabled={!paymentId || !receiptFile}
            className="rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
          >
            رفع الإيصال
          </button>
        </div>
        {receipts.length > 0 && <ReceiptList receipts={receipts} />}
      </form>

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
