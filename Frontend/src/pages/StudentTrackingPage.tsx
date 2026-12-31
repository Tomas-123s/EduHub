import { useCallback, useEffect, useState } from 'react';
import { BookOpen, ClipboardList, Eye, Loader2, Phone, Users } from 'lucide-react';
import { apiRequest, ApiError } from '../api/client';
import { AlertBanner } from '../components/AlertBanner';
import type { StudentTrackingDetails, TrackedStudent } from '../types/api';

interface Props {
  teacherSpaceId?: number;
  teacherView?: boolean;
}

const modeLabels: Record<string, string> = { All: 'كل الطلاب', Online: 'طلاب الأونلاين', Offline: 'طلاب الأوفلاين' };

export function StudentTrackingPage({ teacherSpaceId, teacherView = false }: Props) {
  const [mode, setMode] = useState<'All' | 'Online' | 'Offline'>('All');
  const [students, setStudents] = useState<TrackedStudent[]>([]);
  const [details, setDetails] = useState<StudentTrackingDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const base = teacherView
    ? `/api/teacher-spaces/${teacherSpaceId ?? 0}/students`
    : '/api/admin/students';

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      setStudents(await apiRequest<TrackedStudent[]>(`${base}?mode=${mode}`));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الطلاب.');
    } finally {
      setLoading(false);
    }
  }, [base, mode]);

  useEffect(() => { void load(); }, [load]);

  async function openDetails(student: TrackedStudent) {
    setError('');
    try {
      setDetails(await apiRequest<StudentTrackingDetails>(`${base}/${student.personId}`));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل تفاصيل الطالب.');
    }
  }

  return (
    <div className="space-y-5" dir="rtl">
      <section className="rounded-2xl border border-slate-200 bg-white p-5">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h2 className="text-xl font-extrabold text-slate-900">{teacherSpaceId ? 'طلاب المساحة' : 'كل طلاب المنصة'}</h2>
            <p className="mt-1 text-sm text-slate-500">بيانات الاتصال، الالتحاق بالكورسات، وآخر درس بدأ الطالب مشاهدته.</p>
          </div>
          <label className="text-sm font-bold text-slate-700">
            عرض
            <select value={mode} onChange={(event) => setMode(event.target.value as typeof mode)} className="mr-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5">
              {Object.entries(modeLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </select>
          </label>
        </div>
      </section>

      {error && <AlertBanner type="error" message={error} />}

      <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        {loading ? <div className="flex items-center justify-center gap-2 p-10 text-slate-500"><Loader2 className="h-5 w-5 animate-spin" />جارٍ تحميل الطلاب...</div> : students.length === 0 ? <p className="p-10 text-center text-sm text-slate-500">لا يوجد طلاب في هذا العرض.</p> : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[760px] text-right text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-xs text-slate-600"><tr><th className="px-4 py-3">الطالب</th><th className="px-4 py-3">رقم الموبايل</th><th className="px-4 py-3">الكورسات</th><th className="px-4 py-3">آخر درس بدأه</th><th className="px-4 py-3">تفاصيل</th></tr></thead>
              <tbody className="divide-y divide-slate-100">
                {students.map((student) => <tr key={student.personId} className="hover:bg-slate-50">
                  <td className="px-4 py-4"><span className="block font-bold text-slate-900">{student.fullName}</span><span className="text-xs text-slate-500">ID: {student.personId}{student.studyYear ? ` · ${student.studyYear}` : ''}</span></td>
                  <td className="px-4 py-4"><a className="inline-flex items-center gap-2 text-blue-700" href={`tel:${student.phone}`}><Phone className="h-4 w-4" />{student.phone}</a></td>
                  <td className="px-4 py-4">أونلاين {student.onlineCourses} · أوفلاين {student.offlineCourses}</td>
                  <td className="px-4 py-4">{student.lastLesson ?? 'لم يبدأ مشاهدة درس بعد'}</td>
                  <td className="px-4 py-4"><button onClick={() => void openDetails(student)} className="inline-flex items-center gap-1 rounded-lg bg-blue-600 px-3 py-2 font-bold text-white hover:bg-blue-700"><Eye className="h-4 w-4" />عرض</button></td>
                </tr>)}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {details && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4" onClick={() => setDetails(null)}>
        <section role="dialog" aria-modal="true" aria-label={`تفاصيل ${details.student.fullName}`} className="max-h-[90vh] w-full max-w-5xl overflow-y-auto rounded-2xl bg-white p-5 shadow-2xl" onClick={(event) => event.stopPropagation()}>
          <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-200 pb-4"><div><h2 className="text-xl font-extrabold">{details.student.fullName}</h2><p className="mt-1 text-sm text-slate-600">ID: {details.student.personId} · {details.student.phone}</p></div><button onClick={() => setDetails(null)} className="rounded-lg border border-slate-300 px-3 py-2 text-sm font-bold">إغلاق</button></div>
          {!teacherSpaceId && <section className="mt-5"><h3 className="mb-2 flex items-center gap-2 font-extrabold"><Users className="h-4 w-4" />المدرسون والمساحات المرتبط بها</h3>{details.teachers.length ? <div className="grid gap-2 sm:grid-cols-2">{details.teachers.map((teacher) => <div key={teacher.teacherSpaceId} className="rounded-xl border border-slate-200 p-3"><b>{teacher.teacherName}</b><div className="text-sm text-slate-600">{teacher.teacherSpaceName} · {teacher.teacherPhone}</div><div className="text-xs text-slate-500">حالة العضوية: {teacher.membershipStatus}</div></div>)}</div> : <p className="text-sm text-slate-500">لا توجد عضويات مدرسين.</p>}</section>}
          <section className="mt-5"><h3 className="mb-2 flex items-center gap-2 font-extrabold"><BookOpen className="h-4 w-4" />الكورسات</h3>{details.courses.length ? <div className="grid gap-2 sm:grid-cols-2">{details.courses.map((course) => <div key={course.courseEnrollmentId} className="rounded-xl border border-slate-200 p-3"><b>{course.courseTitle}</b><div className="text-sm text-slate-600">{course.mode === 'Online' ? 'أونلاين' : 'أوفلاين'} · {course.status}</div></div>)}</div> : <p className="text-sm text-slate-500">لا توجد تسجيلات كورسات.</p>}</section>
          <section className="mt-5"><h3 className="mb-2 flex items-center gap-2 font-extrabold"><Eye className="h-4 w-4" />الدروس التي بدأ مشاهدتها</h3>{details.startedLessons.length ? <div className="overflow-x-auto"><table className="w-full min-w-[560px] text-right text-sm"><thead className="text-xs text-slate-500"><tr><th className="p-2">الكورس</th><th className="p-2">القسم والدرس</th><th className="p-2">مرات البدء</th><th className="p-2">آخر مشاهدة بدأت</th></tr></thead><tbody className="divide-y">{details.startedLessons.map((lesson,index) => <tr key={`${lesson.courseId}-${lesson.sectionTitle}-${lesson.lessonTitle}-${index}`}><td className="p-2">{lesson.courseTitle}</td><td className="p-2">{lesson.sectionTitle} / {lesson.lessonTitle}</td><td className="p-2">{lesson.starts}</td><td className="p-2">{new Date(lesson.lastStartedAt).toLocaleString('ar-EG')}</td></tr>)}</tbody></table></div> : <p className="text-sm text-slate-500">لا توجد محاولات بدء فيديو مسجلة.</p>}</section>
          <section className="mt-5"><h3 className="mb-2 flex items-center gap-2 font-extrabold"><ClipboardList className="h-4 w-4" />نتائج الامتحانات والواجبات</h3>{details.assessmentResults.length ? <div className="space-y-2">{details.assessmentResults.map((result,index) => <div key={`${result.assessmentTitle}-${result.attemptNumber}-${index}`} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-200 p-3"><div><b>{result.assessmentTitle}</b><div className="text-xs text-slate-500">{result.courseTitle} · {result.assessmentType === 'Exam' ? 'امتحان' : 'واجب'} · محاولة {result.attemptNumber} · {result.gradingStatus}</div></div><strong>{result.earnedMarks === null || result.totalMarks === null ? 'لم تظهر الدرجة بعد' : `${result.earnedMarks} / ${result.totalMarks}`}</strong></div>)}</div> : <p className="text-sm text-slate-500">لا توجد نتائج مسجلة.</p>}</section>
        </section>
      </div>}
    </div>
  );
}
