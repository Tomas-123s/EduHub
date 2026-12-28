import { useState, type FormEvent } from 'react';
import { BookOpen, MessageSquare, Upload } from 'lucide-react';
import { apiRequest, ApiError } from '../../api/client';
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
} from '../../types/api';

export function StudentSpacesPage() {
  const { account } = useAuth();
  const [teacherSpaceId, setTeacherSpaceId] = useState('');
  const [membership, setMembership] = useState<SpaceMember | null>(null);
  const [courses, setCourses] = useState<Course[]>([]);
  const [posts, setPosts] = useState<TeacherPost[]>([]);
  const [enrollMode, setEnrollMode] = useState<'Online' | 'Offline'>('Online');
  const [paymentMethod, setPaymentMethod] = useState<'Fawry' | 'VodafoneCash' | 'OfflineCash'>('VodafoneCash');
  const [createdEnrollmentId, setCreatedEnrollmentId] = useState<number | null>(null);
  const [paymentId, setPaymentId] = useState('');
  const [receiptFile, setReceiptFile] = useState<File | null>(null);
  const [receipts, setReceipts] = useState<ReceiptMetadataResponse[]>([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  async function handleLoadSpace(e: FormEvent) {
    e.preventDefault();
    const spaceId = Number(teacherSpaceId);
    if (!spaceId || !account) return;
    setError('');
    setSuccess('');

    try {
      const [coursesPage, visiblePosts] = await Promise.all([
        apiRequest<PagedResult<Course>>(
          `/api/teacher-spaces/${spaceId}/courses?publishedOnly=true&pageNumber=1&pageSize=50`,
        ),
        apiRequest<TeacherPost[]>(`/api/teacher-spaces/${spaceId}/posts/visible`),
      ]);
      setCourses(coursesPage.items);
      setPosts(visiblePosts);

      try {
        const activeMember = await apiRequest<SpaceMember>(
          `/api/teacher-spaces/${spaceId}/members/active/${account.personId}`,
        );
        setMembership(activeMember);
      } catch {
        setMembership(null);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل بيانات المساحة.');
    }
  }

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
      setSuccess(`تم إنشاء طلب التسجيل رقم #${result.courseEnrollmentId} (${enrollMode}).`);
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
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleLoadSpace}
        className="bg-white rounded-2xl border border-slate-200 p-6 flex flex-col sm:flex-row gap-3"
      >
        <input
          type="number"
          required
          value={teacherSpaceId}
          onChange={(e) => setTeacherSpaceId(e.target.value)}
          placeholder="أدخل رقم مساحة المعلم (TeacherSpaceId)"
          className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
        />
        <select
          value={enrollMode}
          onChange={(e) => setEnrollMode(e.target.value as 'Online' | 'Offline')}
          className="rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm"
        >
          <option value="Online">تسجيل أونلاين</option>
          <option value="Offline">تسجيل أوفلاين</option>
        </select>
        <button
          type="submit"
          className="rounded-xl bg-blue-600 text-white px-6 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
        >
          عرض المساحة
        </button>
      </form>

      {membership && (
        <div className="rounded-xl bg-emerald-50 border border-emerald-200 p-3.5 text-sm text-emerald-800 font-semibold">
          عضويتك نشطة في المساحة (SpaceMemberId: #{membership.spaceMemberId})
        </div>
      )}

      <div className="space-y-3">
        <h2 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
          <BookOpen className="h-5 w-5 text-blue-600" />
          الكورسات المتاحة
        </h2>
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {courses.map((c) => (
            <div key={c.courseId} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-3">
              <div className="flex items-start justify-between gap-2">
                <h3 className="font-extrabold text-slate-900">{c.title}</h3>
                <StatusBadge status="Active" />
              </div>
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
              <option value="OfflineCash">نقدي للمعلم (Offline)</option>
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
            <div key={p.teacherPostId} className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm text-slate-800 whitespace-pre-wrap">
              {p.content}
            </div>
          ))
        )}
      </div>
    </div>
  );
}
