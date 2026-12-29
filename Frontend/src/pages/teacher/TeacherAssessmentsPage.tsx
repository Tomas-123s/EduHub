import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type {
  Assessment,
  AssessmentQuestion,
  Course,
  PagedResult,
  StudentAnswer,
  TeacherSpace,
} from '../../types/api';

export function TeacherAssessmentsPage() {
  const [searchParams] = useSearchParams();
  const [courseId, setCourseId] = useState(searchParams.get('courseId') ?? '');
  const [courseSearch, setCourseSearch] = useState(searchParams.get('courseId') ?? '');
  const [courses, setCourses] = useState<Course[]>([]);
  const [showCourseSuggestions, setShowCourseSuggestions] = useState(false);
  const [assessments, setAssessments] = useState<Assessment[]>([]);
  const [selectedAssessmentId, setSelectedAssessmentId] = useState<number | null>(null);
  const [questions, setQuestions] = useState<AssessmentQuestion[]>([]);

  const [title, setTitle] = useState('');
  const [assessmentType, setAssessmentType] = useState<'Exam' | 'Assignment'>('Exam');
  const [timeLimitMinutes, setTimeLimitMinutes] = useState('');

  const [qType, setQType] = useState<'MultipleChoice' | 'TrueFalse' | 'Essay'>('MultipleChoice');
  const [qText, setQText] = useState('');
  const [qMarks, setQMarks] = useState('1');
  const [tfCorrect, setTfCorrect] = useState(true);

  const [attemptIdToGrade, setAttemptIdToGrade] = useState('');
  const [answers, setAnswers] = useState<StudentAnswer[]>([]);
  const [gradeValue, setGradeValue] = useState<Record<number, string>>({});

  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    let cancelled = false;
    async function loadCourses() {
      try {
        const space = await apiRequest<TeacherSpace>('/api/teacher-spaces/mine');
        const result = await apiRequest<PagedResult<Course>>(
          `/api/teacher-spaces/${space.teacherSpaceId}/courses?pageNumber=1&pageSize=200`,
        );
        if (cancelled) return;
        setCourses(result.items.filter((course) => !course.isDeleted));
        const initialCourse = result.items.find((course) => String(course.courseId) === searchParams.get('courseId'));
        if (initialCourse) setCourseSearch(`${initialCourse.title} (#${initialCourse.courseId})`);
      } catch {
        if (!cancelled) setCourses([]);
      }
    }

    void loadCourses();
    return () => { cancelled = true; };
  }, [searchParams]);

  const loadAssessments = useCallback(async (cid: number) => {
    const page = await apiRequest<PagedResult<Assessment>>(
      `/api/courses/${cid}/assessments?pageNumber=1&pageSize=50`,
    );
    setAssessments(page.items);
  }, []);

  useEffect(() => {
    const cid = Number(courseId);
    if (cid > 0) {
      loadAssessments(cid).catch(() => setAssessments([]));
    }
  }, [courseId, loadAssessments]);

  async function handleCreateAssessment(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      await apiRequest('/api/assessments', {
        method: 'POST',
        body: JSON.stringify({
          courseId: Number(courseId),
          title: title.trim(),
          description: null,
          assessmentType,
          timeLimitMinutes: timeLimitMinutes ? Number(timeLimitMinutes) : null,
          randomizeQuestions: false,
          randomizeOptions: false,
          availableAt: null,
          closedAt: null,
        }),
      });
      setTitle('');
      setTimeLimitMinutes('');
      setSuccess('تم إنشاء التقييم بنجاح.');
      await loadAssessments(Number(courseId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء التقييم.');
    }
  }

  async function handleSelectAssessment(id: number) {
    setSelectedAssessmentId(id);
    try {
      const q = await apiRequest<AssessmentQuestion[]>(`/api/assessments/${id}/questions`);
      setQuestions(q);
    } catch {
      setQuestions([]);
    }
  }

  async function handlePublish(id: number, publish: boolean) {
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/${id}/published`, {
        method: 'PUT',
        body: JSON.stringify({ isPublished: publish }),
      });
      setSuccess(publish ? 'تم نشر التقييم.' : 'تم إلغاء النشر.');
      await loadAssessments(Number(courseId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة النشر.');
    }
  }

  async function handleReveal(id: number) {
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/${id}/reveal-answers`, { method: 'POST' });
      setSuccess('تم إظهار الإجابات الصحيحة.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إظهار الإجابات.');
    }
  }

  async function handleAddQuestion(e: FormEvent) {
    e.preventDefault();
    if (!selectedAssessmentId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/${selectedAssessmentId}/questions`, {
        method: 'POST',
        body: JSON.stringify({
          questionType: qType,
          questionText: qText.trim(),
          sortOrder: questions.length + 1,
          maximumMarks: Number(qMarks),
          trueFalseCorrectAnswer: qType === 'TrueFalse' ? tfCorrect : null,
        }),
      });
      setQText('');
      setSuccess('تم إضافة السؤال.');
      await handleSelectAssessment(selectedAssessmentId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة السؤال.');
    }
  }

  async function handleLoadAttemptAnswers() {
    if (!attemptIdToGrade) return;
    setError('');
    try {
      const data = await apiRequest<StudentAnswer[]>(
        `/api/assessments/attempts/${Number(attemptIdToGrade)}/answers`,
      );
      setAnswers(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل إجابات المحاولة.');
    }
  }

  async function handleGradeEssay(studentAnswerId: number) {
    const score = Number(gradeValue[studentAnswerId]);
    if (Number.isNaN(score)) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/answers/${studentAnswerId}/grade-essay`, {
        method: 'POST',
        body: JSON.stringify({ earnedMarks: score, feedback: 'تم التصحيح يدويًا' }),
      });
      setSuccess('تم تسجيل درجة السؤال المقالي.');
      await handleLoadAttemptAnswers();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تسجيل الدرجة.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <h2 className="text-lg font-extrabold text-slate-900">إدارة الامتحانات والواجبات</h2>
        <div className="flex flex-col sm:flex-row gap-3">
          <div className="relative sm:w-96">
            <input
              type="text"
              value={courseSearch}
              onFocus={() => setShowCourseSuggestions(true)}
              onChange={(event) => {
                setCourseSearch(event.target.value);
                setCourseId('');
                setShowCourseSuggestions(true);
              }}
              placeholder="ابحث عن الكورس بالاسم أو CourseId"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
            />
            {showCourseSuggestions && courseSearch.trim() && (
              <div className="absolute z-20 mt-1 max-h-64 w-full overflow-auto rounded-xl border border-slate-200 bg-white shadow-lg">
                {courses
                  .filter((course) =>
                    course.title.toLocaleLowerCase().includes(courseSearch.trim().toLocaleLowerCase()) ||
                    String(course.courseId) === courseSearch.trim(),
                  )
                  .slice(0, 10)
                  .map((course) => (
                    <button
                      key={course.courseId}
                      type="button"
                      onClick={() => {
                        setCourseId(String(course.courseId));
                        setCourseSearch(`${course.title} (#${course.courseId})`);
                        setShowCourseSuggestions(false);
                      }}
                      className="flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-right text-sm hover:bg-blue-50"
                    >
                      <span className="font-semibold">{course.title}</span>
                      <span className="shrink-0 text-xs text-slate-500">ID: {course.courseId}</span>
                    </button>
                  ))}
                {courses.length === 0 && <p className="px-3.5 py-3 text-sm text-slate-500">لا توجد كورسات متاحة.</p>}
              </div>
            )}
          </div>
        </div>

        {Number(courseId) > 0 && (
          <form onSubmit={handleCreateAssessment} className="grid grid-cols-1 sm:grid-cols-4 gap-3 pt-2">
            <input
              type="text"
              required
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="عنوان الامتحان / الواجب"
              className="sm:col-span-2 rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
            <select
              value={assessmentType}
              onChange={(e) => setAssessmentType(e.target.value as 'Exam' | 'Assignment')}
              className="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
            >
              <option value="Exam">امتحان (Exam)</option>
              <option value="Assignment">واجب (Assignment)</option>
            </select>
            <button
              type="submit"
              className="rounded-xl bg-blue-600 text-white px-4 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
            >
              إنشاء
            </button>
          </form>
        )}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        {assessments.map((a) => (
          <div
            key={a.assessmentId}
            className={`bg-white rounded-2xl border p-5 space-y-3 ${
              selectedAssessmentId === a.assessmentId ? 'border-blue-600' : 'border-slate-200'
            }`}
          >
            <div className="flex items-center justify-between gap-2">
              <h3 className="font-extrabold text-slate-900">{a.title}</h3>
              <StatusBadge status={a.isPublished ? 'Active' : 'Pending'} />
            </div>
            <div className="text-xs text-slate-500">
              النوع: {a.assessmentType} • #{a.assessmentId}
            </div>
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                onClick={() => void handleSelectAssessment(a.assessmentId)}
                className="px-3 py-1.5 rounded-lg bg-slate-100 text-slate-700 text-xs font-bold hover:bg-slate-200 cursor-pointer"
              >
                إدارة الأسئلة
              </button>
              <button
                type="button"
                onClick={() => void handlePublish(a.assessmentId, !a.isPublished)}
                className="px-3 py-1.5 rounded-lg bg-blue-600 text-white text-xs font-bold hover:bg-blue-700 cursor-pointer"
              >
                {a.isPublished ? 'إلغاء النشر' : 'نشر'}
              </button>
              <button
                type="button"
                onClick={() => void handleReveal(a.assessmentId)}
                className="px-3 py-1.5 rounded-lg bg-indigo-50 text-indigo-700 text-xs font-bold hover:bg-indigo-100 cursor-pointer"
              >
                إظهار الإجابات
              </button>
            </div>
          </div>
        ))}
      </div>

      {selectedAssessmentId && (
        <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
          <h3 className="text-base font-extrabold text-slate-900">
            أسئلة التقييم #{selectedAssessmentId}
          </h3>
          <form onSubmit={handleAddQuestion} className="grid grid-cols-1 sm:grid-cols-4 gap-3">
            <input
              type="text"
              required
              value={qText}
              onChange={(e) => setQText(e.target.value)}
              placeholder="نص السؤال"
              className="sm:col-span-2 rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
            />
            <select
              value={qType}
              onChange={(e) =>
                setQType(e.target.value as 'MultipleChoice' | 'TrueFalse' | 'Essay')
              }
              className="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
            >
              <option value="MultipleChoice">اختيار من متعدد</option>
              <option value="TrueFalse">صح / خطأ</option>
              <option value="Essay">مقالي</option>
            </select>
            <input
              type="number"
              min="0.5"
              step="0.5"
              value={qMarks}
              onChange={(e) => setQMarks(e.target.value)}
              className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
              title="الدرجة"
            />
            {qType === 'TrueFalse' && (
              <select
                value={tfCorrect ? 'true' : 'false'}
                onChange={(e) => setTfCorrect(e.target.value === 'true')}
                className="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
              >
                <option value="true">الإجابة الصحيحة: صح</option>
                <option value="false">الإجابة الصحيحة: خطأ</option>
              </select>
            )}
            <button
              type="submit"
              className="rounded-xl bg-teal-600 text-white px-4 py-2 text-sm font-bold hover:bg-teal-700 cursor-pointer"
            >
              إضافة سؤال
            </button>
          </form>

          <div className="space-y-2">
            {questions.map((q) => (
              <div
                key={q.assessmentQuestionId}
                className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm flex justify-between gap-3"
              >
                <span className="font-bold text-slate-800">
                  {q.sortOrder}. {q.questionText}
                </span>
                <span className="text-xs text-slate-500 shrink-0">
                  {q.questionType} • {q.maximumMarks} درجة
                </span>
              </div>
            ))}
          </div>
        </div>
      )}

      <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
        <h3 className="text-base font-extrabold text-slate-900">تصحيح الأسئلة المقالية</h3>
        <div className="flex flex-col sm:flex-row gap-3">
          <input
            type="number"
            value={attemptIdToGrade}
            onChange={(e) => setAttemptIdToGrade(e.target.value)}
            placeholder="رقم المحاولة (AssessmentAttemptId)"
            className="sm:w-64 rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
          />
          <button
            type="button"
            onClick={() => void handleLoadAttemptAnswers()}
            className="rounded-xl bg-slate-900 text-white px-5 py-2 text-sm font-bold hover:bg-slate-800 cursor-pointer"
          >
            عرض الإجابات
          </button>
        </div>
        <div className="space-y-2">
          {answers.map((ans) => (
            <div
              key={ans.studentAnswerId}
              className="rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3 text-sm"
            >
              <div>
                <div className="font-bold text-slate-800">سؤال #{ans.assessmentQuestionId}</div>
                <p className="text-xs text-slate-600 mt-0.5">
                  {ans.essayText ?? (ans.booleanAnswer !== null ? String(ans.booleanAnswer) : `خيار #${ans.selectedOptionId}`)}
                </p>
              </div>
              <div className="flex items-center gap-2">
                <input
                  type="number"
                  min="0"
                  step="0.5"
                  placeholder="الدرجة"
                  value={gradeValue[ans.studentAnswerId] ?? ''}
                  onChange={(e) =>
                    setGradeValue((prev) => ({ ...prev, [ans.studentAnswerId]: e.target.value }))
                  }
                  className="w-24 rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs"
                />
                <button
                  type="button"
                  onClick={() => void handleGradeEssay(ans.studentAnswerId)}
                  className="px-3 py-1.5 rounded-lg bg-emerald-600 text-white text-xs font-bold hover:bg-emerald-700 cursor-pointer"
                >
                  حفظ الدرجة
                </button>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
