import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type {
  Assessment,
  AssessmentQuestion,
  AssessmentQuestionOption,
  AssessmentSectionGate,
  Course,
  CourseSection,
  Lesson,
  PagedResult,
  StudentAnswer,
  TeacherSpace,
} from '../../types/api';

interface DraftOption {
  text: string;
  isCorrect: boolean;
}

const createEmptyDraftOptions = (): DraftOption[] => [
  { text: '', isCorrect: true },
  { text: '', isCorrect: false },
  { text: '', isCorrect: false },
  { text: '', isCorrect: false },
];

export function TeacherAssessmentsPage() {
  const [searchParams] = useSearchParams();
  const [courseId, setCourseId] = useState(searchParams.get('courseId') ?? '');
  const [courseSearch, setCourseSearch] = useState(searchParams.get('courseId') ?? '');
  const [courses, setCourses] = useState<Course[]>([]);
  const [showCourseSuggestions, setShowCourseSuggestions] = useState(false);
  const [assessments, setAssessments] = useState<Assessment[]>([]);
  const [selectedAssessmentId, setSelectedAssessmentId] = useState<number | null>(null);
  const [selectedGate, setSelectedGate] = useState<AssessmentSectionGate | null>(null);
  const [gateTargetSectionId, setGateTargetSectionId] = useState('');
  const [gateRequiredPercent, setGateRequiredPercent] = useState('50');
  const [gateSaving, setGateSaving] = useState(false);
  const [questions, setQuestions] = useState<AssessmentQuestion[]>([]);

  const [title, setTitle] = useState('');
  const [assessmentType, setAssessmentType] = useState<'Exam' | 'Assignment'>('Exam');
  const [timeLimitMinutes, setTimeLimitMinutes] = useState('');
  const [courseSections, setCourseSections] = useState<CourseSection[]>([]);
  const [lessonsBySection, setLessonsBySection] = useState<Record<number, Lesson[]>>({});
  const [placementSectionId, setPlacementSectionId] = useState(searchParams.get('sectionId') ?? '');
  const [placementLessonId, setPlacementLessonId] = useState(searchParams.get('lessonId') ?? '');

  const [qType, setQType] = useState<'MultipleChoice' | 'TrueFalse' | 'Essay'>('MultipleChoice');
  const [qText, setQText] = useState('');
  const [qMarks, setQMarks] = useState('1');
  const [tfCorrect, setTfCorrect] = useState(true);
  const [draftOptions, setDraftOptions] = useState<DraftOption[]>(createEmptyDraftOptions);
  const [optionsByQuestion, setOptionsByQuestion] = useState<Record<number, AssessmentQuestionOption[]>>({});
  const [newOptionTextByQuestion, setNewOptionTextByQuestion] = useState<Record<number, string>>({});
  const [newOptionCorrectByQuestion, setNewOptionCorrectByQuestion] = useState<Record<number, boolean>>({});
  const [editingQuestionId, setEditingQuestionId] = useState<number | null>(null);
  const [editQText, setEditQText] = useState('');
  const [editQType, setEditQType] = useState<'MultipleChoice' | 'TrueFalse' | 'Essay'>('MultipleChoice');
  const [editQMarks, setEditQMarks] = useState('1');
  const [editTfCorrect, setEditTfCorrect] = useState(true);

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

  const loadCourseStructure = useCallback(async (cid: number) => {
    try {
      const secs = await apiRequest<CourseSection[]>(`/api/courses/${cid}/sections`);
      setCourseSections(secs);
      const entries = await Promise.all(
        secs.map(async (s) => {
          const lessons = await apiRequest<Lesson[]>(`/api/courses/sections/${s.courseSectionId}/lessons`);
          return [s.courseSectionId, lessons] as const;
        }),
      );
      const map: Record<number, Lesson[]> = {};
      for (const [secId, lessons] of entries) {
        map[secId] = lessons;
      }
      setLessonsBySection(map);
    } catch {
      setCourseSections([]);
      setLessonsBySection({});
    }
  }, []);

  useEffect(() => {
    const cid = Number(courseId);
    if (cid > 0) {
      loadAssessments(cid).catch(() => setAssessments([]));
      void loadCourseStructure(cid);
    } else {
      setCourseSections([]);
      setLessonsBySection({});
    }
  }, [courseId, loadAssessments, loadCourseStructure]);

  function getPlacementLabel(a: Assessment): string {
    if (a.lessonId) {
      for (const sec of courseSections) {
        const lesson = (lessonsBySection[sec.courseSectionId] ?? []).find(
          (l) => l.lessonId === a.lessonId,
        );
        if (lesson) return `تحت الدرس: ${lesson.title} (${sec.title})`;
      }
      return `تحت الدرس #${a.lessonId}`;
    }
    if (a.courseSectionId) {
      const sec = courseSections.find((s) => s.courseSectionId === a.courseSectionId);
      return sec ? `تحت القسم: ${sec.title}` : `تحت القسم #${a.courseSectionId}`;
    }
    return 'عام على الكورس كله';
  }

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
          courseSectionId: placementSectionId ? Number(placementSectionId) : null,
          lessonId: placementLessonId ? Number(placementLessonId) : null,
        }),
      });
      setTitle('');
      setTimeLimitMinutes('');
      setPlacementSectionId('');
      setPlacementLessonId('');
      setSuccess('تم إنشاء التقييم بنجاح.');
      await loadAssessments(Number(courseId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء التقييم.');
    }
  }

  async function handleSelectAssessment(id: number) {
    setSelectedAssessmentId(id);
    try {
      const [q, gate] = await Promise.all([
        apiRequest<AssessmentQuestion[]>(`/api/assessments/${id}/questions`),
        apiRequest<AssessmentSectionGate | null>(`/api/assessments/${id}/section-gate`),
      ]);
      setSelectedGate(gate);
      setGateTargetSectionId(gate ? String(gate.courseSectionId) : '');
      setGateRequiredPercent(gate ? String(gate.requiredScorePercentage) : '50');
      setQuestions(q);
      const map: Record<number, AssessmentQuestionOption[]> = {};
      await Promise.all(
        q
          .filter((item) => item.questionType === 'MultipleChoice')
          .map(async (item) => {
            try {
              map[item.assessmentQuestionId] = await apiRequest<AssessmentQuestionOption[]>(
                `/api/assessments/questions/${item.assessmentQuestionId}/options`,
              );
            } catch {
              map[item.assessmentQuestionId] = [];
            }
          }),
      );
      setOptionsByQuestion(map);
    } catch {
      setSelectedGate(null);
      setGateTargetSectionId('');
      setQuestions([]);
      setOptionsByQuestion({});
    }
  }

  async function handleSaveGate() {
    if (!selectedAssessmentId || !gateTargetSectionId) return;
    setGateSaving(true);
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/${selectedAssessmentId}/section-gate`, {
        method: 'PUT',
        body: JSON.stringify({
          courseSectionId: Number(gateTargetSectionId),
          requiredScorePercentage: Number(gateRequiredPercent),
        }),
      });
      setSuccess('تم حفظ شرط فتح القسم.');
      await handleSelectAssessment(selectedAssessmentId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ شرط فتح القسم.');
    } finally {
      setGateSaving(false);
    }
  }

  async function handleRemoveGate() {
    if (!selectedAssessmentId) return;
    setGateSaving(true);
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/${selectedAssessmentId}/section-gate`, { method: 'DELETE' });
      setSelectedGate(null);
      setGateTargetSectionId('');
      setGateRequiredPercent('50');
      setSuccess('تم إلغاء شرط فتح القسم.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إلغاء شرط فتح القسم.');
    } finally {
      setGateSaving(false);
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

    const filledDraftOptions = draftOptions
      .map((opt) => ({ text: opt.text.trim(), isCorrect: opt.isCorrect }))
      .filter((opt) => opt.text.length > 0);

    if (qType === 'MultipleChoice') {
      if (filledDraftOptions.length < 2) {
        setError('يجب إضافة اختيارين على الأقل لسؤال الاختيار من متعدد.');
        return;
      }
      if (!filledDraftOptions.some((opt) => opt.isCorrect)) {
        setError('يجب تحديد الإجابة الصحيحة من بين الاختيارات.');
        return;
      }
    }

    try {
      const nextSortOrder =
        questions.reduce((max, item) => Math.max(max, item.sortOrder), 0) + 1;
      const created = await apiRequest<{ assessmentQuestionId: number }>(
        `/api/assessments/${selectedAssessmentId}/questions`,
        {
          method: 'POST',
          body: JSON.stringify({
            questionType: qType,
            questionText: qText.trim(),
            sortOrder: nextSortOrder,
            maximumMarks: Number(qMarks),
            trueFalseCorrectAnswer: qType === 'TrueFalse' ? tfCorrect : null,
          }),
        },
      );

      if (qType === 'MultipleChoice') {
        for (let i = 0; i < filledDraftOptions.length; i += 1) {
          const opt = filledDraftOptions[i];
          await apiRequest(`/api/assessments/questions/${created.assessmentQuestionId}/options`, {
            method: 'POST',
            body: JSON.stringify({
              optionText: opt.text,
              sortOrder: i + 1,
              isCorrect: opt.isCorrect,
            }),
          });
        }
        setDraftOptions(createEmptyDraftOptions());
      }

      setQText('');
      setSuccess(qType === 'MultipleChoice' ? 'تم إضافة السؤال والاختيارات بنجاح.' : 'تم إضافة السؤال.');
      await handleSelectAssessment(selectedAssessmentId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة السؤال.');
    }
  }

  async function refreshQuestionOptions(questionId: number) {
    try {
      const list = await apiRequest<AssessmentQuestionOption[]>(
        `/api/assessments/questions/${questionId}/options`,
      );
      setOptionsByQuestion((prev) => ({ ...prev, [questionId]: list }));
    } catch {
      setOptionsByQuestion((prev) => ({ ...prev, [questionId]: [] }));
    }
  }

  async function handleAddOptionToQuestion(questionId: number) {
    const optionText = (newOptionTextByQuestion[questionId] ?? '').trim();
    if (!optionText) {
      setError('اكتب نص الاختيار أولًا.');
      return;
    }
    setError('');
    setSuccess('');
    const existing = optionsByQuestion[questionId] ?? [];
    const nextSortOrder =
      existing.reduce((max, item) => Math.max(max, item.sortOrder), 0) + 1;
    const wantCorrect = Boolean(newOptionCorrectByQuestion[questionId]);
    const hasExistingCorrect = existing.some((item) => item.isCorrect);

    try {
      const created = await apiRequest<{ assessmentQuestionOptionId: number }>(
        `/api/assessments/questions/${questionId}/options`,
        {
          method: 'POST',
          body: JSON.stringify({
            optionText,
            sortOrder: nextSortOrder,
            isCorrect: wantCorrect && !hasExistingCorrect,
          }),
        },
      );
      if (wantCorrect && hasExistingCorrect) {
        await apiRequest(
          `/api/assessments/questions/${questionId}/correct-option/${created.assessmentQuestionOptionId}`,
          { method: 'POST' },
        );
      }
      setNewOptionTextByQuestion((prev) => ({ ...prev, [questionId]: '' }));
      setNewOptionCorrectByQuestion((prev) => ({ ...prev, [questionId]: false }));
      setSuccess('تم إضافة الاختيار.');
      await refreshQuestionOptions(questionId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة الاختيار.');
    }
  }

  async function handleSetCorrectOption(questionId: number, optionId: number) {
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/questions/${questionId}/correct-option/${optionId}`, {
        method: 'POST',
      });
      setSuccess('تم تحديد الإجابة الصحيحة.');
      await refreshQuestionOptions(questionId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديد الإجابة الصحيحة.');
    }
  }

  async function handleDeleteOption(questionId: number, optionId: number) {
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/options/${optionId}`, { method: 'DELETE' });
      setSuccess('تم حذف الاختيار.');
      await refreshQuestionOptions(questionId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حذف الاختيار.');
    }
  }

  function startEditQuestion(q: AssessmentQuestion) {
    setEditingQuestionId(q.assessmentQuestionId);
    setEditQText(q.questionText);
    setEditQType(q.questionType);
    setEditQMarks(String(q.maximumMarks));
    setEditTfCorrect(q.trueFalseCorrectAnswer ?? true);
  }

  function cancelEditQuestion() {
    setEditingQuestionId(null);
  }

  async function handleUpdateQuestion(q: AssessmentQuestion) {
    if (!selectedAssessmentId) return;
    if (!editQText.trim()) {
      setError('نص السؤال مطلوب.');
      return;
    }
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/questions/${q.assessmentQuestionId}`, {
        method: 'PUT',
        body: JSON.stringify({
          questionType: editQType,
          questionText: editQText.trim(),
          sortOrder: q.sortOrder,
          maximumMarks: Number(editQMarks),
          trueFalseCorrectAnswer: editQType === 'TrueFalse' ? editTfCorrect : null,
        }),
      });
      setEditingQuestionId(null);
      setSuccess('تم تعديل السؤال بنجاح.');
      await handleSelectAssessment(selectedAssessmentId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تعديل السؤال.');
    }
  }

  async function handleDeleteQuestion(q: AssessmentQuestion) {
    if (!selectedAssessmentId) return;
    if (!window.confirm('هل أنت متأكد من حذف هذا السؤال؟')) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/assessments/questions/${q.assessmentQuestionId}`, {
        method: 'DELETE',
      });
      if (editingQuestionId === q.assessmentQuestionId) {
        setEditingQuestionId(null);
      }
      setSuccess('تم حذف السؤال بنجاح.');
      await handleSelectAssessment(selectedAssessmentId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حذف السؤال.');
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

  const selectedAssessment = assessments.find((item) => item.assessmentId === selectedAssessmentId);
  const assessmentSectionId = selectedAssessment?.lessonId
    ? courseSections.find((section) =>
        (lessonsBySection[section.courseSectionId] ?? []).some((lesson) => lesson.lessonId === selectedAssessment.lessonId),
      )?.courseSectionId
    : selectedAssessment?.courseSectionId ?? null;
  const assessmentSectionOrder = courseSections.find((section) => section.courseSectionId === assessmentSectionId)?.sortOrder;
  const gateTargetSections = courseSections.filter((section) =>
    assessmentSectionOrder === undefined || section.sortOrder > assessmentSectionOrder,
  );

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
            <select
              value={placementSectionId}
              onChange={(e) => {
                setPlacementSectionId(e.target.value);
                setPlacementLessonId('');
              }}
              className="sm:col-span-2 rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
            >
              <option value="">المكان: عام على الكورس كله</option>
              {courseSections.map((sec) => (
                <option key={sec.courseSectionId} value={String(sec.courseSectionId)}>
                  القسم: {sec.sortOrder}. {sec.title}
                </option>
              ))}
            </select>
            <select
              value={placementLessonId}
              disabled={!placementSectionId}
              onChange={(e) => setPlacementLessonId(e.target.value)}
              className="sm:col-span-2 rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm disabled:opacity-60"
            >
              <option value="">
                {placementSectionId ? 'على مستوى القسم كله (أو اختر درسًا)' : 'اختر القسم أولًا لتحديد درس'}
              </option>
              {placementSectionId &&
                (lessonsBySection[Number(placementSectionId)] ?? []).map((lesson) => (
                  <option key={lesson.lessonId} value={String(lesson.lessonId)}>
                    تحت الدرس: {lesson.sortOrder}. {lesson.title}
                  </option>
                ))}
            </select>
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
            <div className="inline-block rounded-full bg-indigo-50 px-2.5 py-0.5 text-[11px] font-bold text-indigo-700">
              {getPlacementLabel(a)}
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
          <section className="rounded-xl border border-blue-100 bg-blue-50/60 p-4 space-y-3">
            <div>
              <h4 className="text-sm font-extrabold text-slate-900">شرط فتح قسم بعد هذا الامتحان</h4>
              <p className="mt-1 text-xs leading-5 text-slate-600">اختار قسمًا لاحقًا وحدد أقل نسبة نجاح. الطالب يقدر يعيد هذا الامتحان لحد ما يحقق النسبة المطلوبة.</p>
            </div>
            {selectedAssessment?.assessmentType !== 'Exam' ? (
              <p className="text-xs font-bold text-amber-800">شرط فتح الأقسام متاح للامتحانات فقط.</p>
            ) : (
              <>
                <div className="grid gap-3 sm:grid-cols-[minmax(0,1fr)_150px_auto] sm:items-end">
                  <label className="space-y-1 text-xs font-bold text-slate-700">
                    القسم المقفول
                    <select
                      value={gateTargetSectionId}
                      onChange={(event) => setGateTargetSectionId(event.target.value)}
                      className="block w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm"
                    >
                      <option value="">اختار القسم</option>
                      {gateTargetSections.map((section) => (
                        <option key={section.courseSectionId} value={String(section.courseSectionId)}>
                          {section.sortOrder}. {section.title}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label className="space-y-1 text-xs font-bold text-slate-700">
                    نسبة النجاح المطلوبة
                    <div className="relative">
                      <input
                        type="number"
                        min="0"
                        max="100"
                        step="1"
                        required
                        value={gateRequiredPercent}
                        onChange={(event) => setGateRequiredPercent(event.target.value)}
                        className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 pl-8 text-sm"
                      />
                      <span className="absolute left-3 top-2.5 text-slate-400">%</span>
                    </div>
                  </label>
                  <button
                    type="button"
                    onClick={() => void handleSaveGate()}
                    disabled={gateSaving || !gateTargetSectionId || gateTargetSections.length === 0}
                    className="rounded-xl bg-blue-600 px-4 py-2.5 text-xs font-bold text-white hover:bg-blue-700 disabled:opacity-50"
                  >
                    {gateSaving ? 'جارٍ الحفظ...' : selectedGate ? 'تحديث الشرط' : 'قفل القسم'}
                  </button>
                </div>
                {selectedGate && (
                  <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-blue-100 bg-white px-3 py-2 text-xs">
                    <span className="font-bold text-blue-900">{selectedGate.courseSectionTitle} يفتح بعد {selectedGate.requiredScorePercentage}% في «{selectedGate.assessmentTitle}»</span>
                    <button type="button" onClick={() => void handleRemoveGate()} disabled={gateSaving} className="font-bold text-rose-600 hover:underline disabled:opacity-50">إلغاء القفل</button>
                  </div>
                )}
                {gateTargetSections.length === 0 && <p className="text-[11px] text-slate-500">لا يوجد قسم لاحق يمكن ربطه بهذا الامتحان.</p>}
              </>
            )}
          </section>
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
            {qType === 'MultipleChoice' && (
              <div className="sm:col-span-4 rounded-xl border border-slate-200 bg-slate-50/70 p-4 space-y-3">
                <div className="flex items-center justify-between gap-2">
                  <span className="text-xs font-extrabold text-slate-700">
                    اختيارات السؤال (حدد الإجابة الصحيحة)
                  </span>
                  <button
                    type="button"
                    onClick={() =>
                      setDraftOptions((prev) => [...prev, { text: '', isCorrect: false }])
                    }
                    className="rounded-lg bg-slate-200 px-3 py-1 text-xs font-bold text-slate-700 hover:bg-slate-300 cursor-pointer"
                  >
                    + إضافة اختيار
                  </button>
                </div>
                <div className="space-y-2">
                  {draftOptions.map((opt, idx) => (
                    <div key={idx} className="flex items-center gap-2">
                      <input
                        type="radio"
                        name="correct-draft-option"
                        checked={opt.isCorrect}
                        onChange={() =>
                          setDraftOptions((prev) =>
                            prev.map((item, i) => ({ ...item, isCorrect: i === idx })),
                          )
                        }
                        title="إجابة صحيحة"
                        className="h-4 w-4 accent-emerald-600 cursor-pointer"
                      />
                      <input
                        type="text"
                        value={opt.text}
                        onChange={(e) =>
                          setDraftOptions((prev) =>
                            prev.map((item, i) =>
                              i === idx ? { ...item, text: e.target.value } : item,
                            ),
                          )
                        }
                        placeholder={`الاختيار ${idx + 1}`}
                        className="flex-1 rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-sm outline-none focus:border-blue-600"
                      />
                      {draftOptions.length > 2 && (
                        <button
                          type="button"
                          onClick={() =>
                            setDraftOptions((prev) => {
                              const next = prev.filter((_, i) => i !== idx);
                              if (!next.some((item) => item.isCorrect) && next.length > 0) {
                                next[0] = { ...next[0], isCorrect: true };
                              }
                              return next;
                            })
                          }
                          className="rounded-lg bg-rose-50 px-2.5 py-1.5 text-xs font-bold text-rose-700 hover:bg-rose-100 cursor-pointer"
                        >
                          حذف
                        </button>
                      )}
                    </div>
                  ))}
                </div>
              </div>
            )}
            <button
              type="submit"
              className="rounded-xl bg-teal-600 text-white px-4 py-2 text-sm font-bold hover:bg-teal-700 cursor-pointer"
            >
              إضافة سؤال
            </button>
          </form>

          <div className="space-y-3">
            {questions.map((q) => {
              const qOptions = optionsByQuestion[q.assessmentQuestionId] ?? [];
              return (
                <div
                  key={q.assessmentQuestionId}
                  className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm space-y-3"
                >
                  {editingQuestionId === q.assessmentQuestionId ? (
                    <div className="space-y-3 rounded-lg border border-blue-200 bg-white p-3">
                      <div className="grid grid-cols-1 sm:grid-cols-4 gap-2">
                        <input
                          type="text"
                          value={editQText}
                          onChange={(e) => setEditQText(e.target.value)}
                          placeholder="نص السؤال"
                          className="sm:col-span-2 rounded-lg border border-slate-300 px-3 py-1.5 text-sm outline-none focus:border-blue-600"
                        />
                        <select
                          value={editQType}
                          onChange={(e) =>
                            setEditQType(
                              e.target.value as 'MultipleChoice' | 'TrueFalse' | 'Essay',
                            )
                          }
                          className="rounded-lg border border-slate-300 bg-white px-2.5 py-1.5 text-xs"
                        >
                          <option value="MultipleChoice">اختيار من متعدد</option>
                          <option value="TrueFalse">صح / خطأ</option>
                          <option value="Essay">مقالي</option>
                        </select>
                        <input
                          type="number"
                          min="0.5"
                          step="0.5"
                          value={editQMarks}
                          onChange={(e) => setEditQMarks(e.target.value)}
                          className="rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs"
                          title="الدرجة"
                        />
                      </div>
                      {editQType === 'TrueFalse' && (
                        <select
                          value={editTfCorrect ? 'true' : 'false'}
                          onChange={(e) => setEditTfCorrect(e.target.value === 'true')}
                          className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs"
                        >
                          <option value="true">الإجابة الصحيحة: صح</option>
                          <option value="false">الإجابة الصحيحة: خطأ</option>
                        </select>
                      )}
                      <div className="flex flex-wrap gap-2">
                        <button
                          type="button"
                          onClick={() => void handleUpdateQuestion(q)}
                          className="rounded-lg bg-blue-600 px-3.5 py-1.5 text-xs font-bold text-white hover:bg-blue-700 cursor-pointer"
                        >
                          حفظ التعديل
                        </button>
                        <button
                          type="button"
                          onClick={cancelEditQuestion}
                          className="rounded-lg bg-slate-200 px-3.5 py-1.5 text-xs font-bold text-slate-700 hover:bg-slate-300 cursor-pointer"
                        >
                          إلغاء
                        </button>
                      </div>
                    </div>
                  ) : (
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="font-bold text-slate-800">
                          {q.sortOrder}. {q.questionText}
                        </span>
                        {q.questionType === 'TrueFalse' && q.trueFalseCorrectAnswer !== null && (
                          <span
                            className={`rounded-full px-2.5 py-0.5 text-[11px] font-bold ${
                              q.trueFalseCorrectAnswer
                                ? 'bg-emerald-100 text-emerald-800'
                                : 'bg-rose-100 text-rose-800'
                            }`}
                          >
                            الإجابة الصحيحة: {q.trueFalseCorrectAnswer ? 'صح' : 'خطأ'}
                          </span>
                        )}
                      </div>
                      <div className="flex flex-wrap items-center gap-2 shrink-0">
                        <span className="text-xs text-slate-500">
                          {q.questionType} • {q.maximumMarks} درجة
                        </span>
                        <button
                          type="button"
                          onClick={() => startEditQuestion(q)}
                          className="rounded-lg bg-blue-50 px-2.5 py-1 text-xs font-bold text-blue-700 hover:bg-blue-100 cursor-pointer"
                        >
                          تعديل
                        </button>
                        <button
                          type="button"
                          onClick={() => void handleDeleteQuestion(q)}
                          className="rounded-lg bg-rose-50 px-2.5 py-1 text-xs font-bold text-rose-700 hover:bg-rose-100 cursor-pointer"
                        >
                          حذف السؤال
                        </button>
                      </div>
                    </div>
                  )}

                  {q.questionType === 'MultipleChoice' && (
                    <div className="space-y-2 border-t border-slate-200 pt-3">
                      {qOptions.length === 0 ? (
                        <p className="text-xs text-amber-700 font-semibold">
                          لا توجد اختيارات مضافة لهذا السؤال بعد. أضف اختيارات من النموذج بالأسفل ليتمكن الطالب من الإجابة.
                        </p>
                      ) : (
                        <div className="space-y-1.5">
                          {qOptions.map((opt) => (
                            <div
                              key={opt.assessmentQuestionOptionId}
                              className={`flex flex-wrap items-center justify-between gap-2 rounded-lg border px-3 py-1.5 text-xs ${
                                opt.isCorrect
                                  ? 'border-emerald-300 bg-emerald-50 text-emerald-900'
                                  : 'border-slate-200 bg-white text-slate-700'
                              }`}
                            >
                              <div className="flex items-center gap-2 font-semibold">
                                <span>{opt.optionText}</span>
                                {opt.isCorrect && (
                                  <span className="rounded-full bg-emerald-600 px-2 py-0.5 text-[10px] font-bold text-white">
                                    إجابة صحيحة
                                  </span>
                                )}
                              </div>
                              <div className="flex items-center gap-1.5">
                                {!opt.isCorrect && (
                                  <button
                                    type="button"
                                    onClick={() =>
                                      void handleSetCorrectOption(
                                        q.assessmentQuestionId,
                                        opt.assessmentQuestionOptionId,
                                      )
                                    }
                                    className="rounded-lg bg-emerald-50 px-2.5 py-1 font-bold text-emerald-700 hover:bg-emerald-100 cursor-pointer"
                                  >
                                    تحديد كصحيحة
                                  </button>
                                )}
                                <button
                                  type="button"
                                  onClick={() =>
                                    void handleDeleteOption(
                                      q.assessmentQuestionId,
                                      opt.assessmentQuestionOptionId,
                                    )
                                  }
                                  className="rounded-lg bg-rose-50 px-2.5 py-1 font-bold text-rose-700 hover:bg-rose-100 cursor-pointer"
                                >
                                  حذف
                                </button>
                              </div>
                            </div>
                          ))}
                        </div>
                      )}

                      <div className="flex flex-col sm:flex-row items-stretch sm:items-center gap-2 pt-1">
                        <input
                          type="text"
                          value={newOptionTextByQuestion[q.assessmentQuestionId] ?? ''}
                          onChange={(e) =>
                            setNewOptionTextByQuestion((prev) => ({
                              ...prev,
                              [q.assessmentQuestionId]: e.target.value,
                            }))
                          }
                          placeholder="أضف اختيارًا جديدًا لهذا السؤال..."
                          className="flex-1 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs outline-none focus:border-blue-600"
                        />
                        <label className="flex items-center gap-1.5 text-xs font-bold text-slate-600 cursor-pointer px-1">
                          <input
                            type="checkbox"
                            checked={Boolean(newOptionCorrectByQuestion[q.assessmentQuestionId])}
                            onChange={(e) =>
                              setNewOptionCorrectByQuestion((prev) => ({
                                ...prev,
                                [q.assessmentQuestionId]: e.target.checked,
                              }))
                            }
                            className="accent-emerald-600"
                          />
                          إجابة صحيحة
                        </label>
                        <button
                          type="button"
                          onClick={() => void handleAddOptionToQuestion(q.assessmentQuestionId)}
                          className="rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-bold text-white hover:bg-blue-700 cursor-pointer"
                        >
                          إضافة اختيار
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              );
            })}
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
