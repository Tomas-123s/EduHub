import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { BookOpen, ClipboardCheck } from 'lucide-react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type {
  Assessment,
  CourseEnrollment,
  CourseSection,
  Lesson,
  PagedResult,
} from '../../types/api';

export function StudentEnrollmentsPage() {
  const [spaceMemberId, setSpaceMemberId] = useState('');
  const [enrollments, setEnrollments] = useState<CourseEnrollment[]>([]);
  const [selectedCourseId, setSelectedCourseId] = useState<number | null>(null);
  const [sections, setSections] = useState<CourseSection[]>([]);
  const [lessonsBySection, setLessonsBySection] = useState<Record<number, Lesson[]>>({});
  const [assessments, setAssessments] = useState<Assessment[]>([]);
  const [error, setError] = useState('');

  async function handleLoad(e: FormEvent) {
    e.preventDefault();
    setError('');
    try {
      const page = await apiRequest<PagedResult<CourseEnrollment>>(
        `/api/enrollments/member/${Number(spaceMemberId)}?pageNumber=1&pageSize=50`,
      );
      setEnrollments(page.items);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل التسجيلات.');
    }
  }

  async function handleOpenCourse(courseId: number) {
    setSelectedCourseId(courseId);
    setError('');
    try {
      const [sec, assessPage] = await Promise.all([
        apiRequest<CourseSection[]>(`/api/courses/${courseId}/sections`),
        apiRequest<PagedResult<Assessment>>(
          `/api/courses/${courseId}/assessments?pageNumber=1&pageSize=50`,
        ),
      ]);
      setSections(sec);
      setAssessments(assessPage.items.filter((a) => a.isPublished));

      const map: Record<number, Lesson[]> = {};
      await Promise.all(
        sec.map(async (s) => {
          const l = await apiRequest<Lesson[]>(
            `/api/courses/sections/${s.courseSectionId}/lessons`,
          );
          map[s.courseSectionId] = l.filter((item) => item.isPublished);
        }),
      );
      setLessonsBySection(map);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل محتوى الكورس.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />

      <form
        onSubmit={handleLoad}
        className="bg-white rounded-2xl border border-slate-200 p-6 flex flex-col sm:flex-row gap-3"
      >
        <input
          type="number"
          required
          value={spaceMemberId}
          onChange={(e) => setSpaceMemberId(e.target.value)}
          placeholder="رقم عضويتك في المساحة (SpaceMemberId)"
          className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
        />
        <button
          type="submit"
          className="rounded-xl bg-blue-600 text-white px-6 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
        >
          عرض كورساتي
        </button>
      </form>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {enrollments.map((en) => (
          <div key={en.courseEnrollmentId} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-3">
            <div className="flex items-center justify-between gap-2">
              <span className="font-extrabold text-slate-900">كورس #{en.courseId}</span>
              <StatusBadge status={en.status} />
            </div>
            <div className="text-xs text-slate-500">
              النظام: {en.mode} • تسجيل #{en.courseEnrollmentId}
            </div>
            <button
              type="button"
              onClick={() => void handleOpenCourse(en.courseId)}
              className="w-full rounded-xl bg-teal-600 text-white py-2 text-xs font-bold hover:bg-teal-700 cursor-pointer"
            >
              فتح المحتوى والامتحانات
            </button>
          </div>
        ))}
      </div>

      {selectedCourseId && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
            <h3 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
              <BookOpen className="h-5 w-5 text-blue-600" />
              محتوى الكورس #{selectedCourseId}
            </h3>
            {sections.map((s) => (
              <div key={s.courseSectionId} className="rounded-xl border border-slate-200 p-4 space-y-2">
                <div className="font-extrabold text-sm text-slate-900">
                  {s.sortOrder}. {s.title}
                </div>
                <ul className="space-y-1 text-xs text-slate-600 pr-4 list-disc">
                  {(lessonsBySection[s.courseSectionId] ?? []).map((l) => (
                    <li key={l.lessonId}>{l.title}</li>
                  ))}
                </ul>
              </div>
            ))}
          </div>

          <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
            <h3 className="text-base font-extrabold text-slate-900 flex items-center gap-2">
              <ClipboardCheck className="h-5 w-5 text-indigo-600" />
              الامتحانات والواجبات المتاحة
            </h3>
            {assessments.length === 0 ? (
              <p className="text-sm text-slate-500">لا توجد امتحانات منشورة حاليًا.</p>
            ) : (
              assessments.map((a) => (
                <div
                  key={a.assessmentId}
                  className="rounded-xl border border-slate-200 p-4 flex items-center justify-between gap-3"
                >
                  <div>
                    <div className="font-extrabold text-sm text-slate-900">{a.title}</div>
                    <div className="text-xs text-slate-500">{a.assessmentType}</div>
                  </div>
                  <Link
                    to={`/student/assessments/${a.assessmentId}`}
                    className="px-4 py-1.5 rounded-lg bg-indigo-600 text-white text-xs font-bold hover:bg-indigo-700"
                  >
                    ابدأ
                  </Link>
                </div>
              ))
            )}
          </div>
        </div>
      )}
    </div>
  );
}
