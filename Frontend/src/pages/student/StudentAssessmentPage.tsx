import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type {
  AssessmentSectionGate,
  AssessmentAttempt,
  AssessmentQuestion,
  AssessmentQuestionOption,
} from '../../types/api';

export function StudentAssessmentPage() {
  const { assessmentId } = useParams<{ assessmentId: string }>();
  const numericId = Number(assessmentId);

  const [courseEnrollmentId, setCourseEnrollmentId] = useState('');
  const [attemptId, setAttemptId] = useState<number | null>(null);
  const [questions, setQuestions] = useState<AssessmentQuestion[]>([]);
  const [optionsByQ, setOptionsByQ] = useState<Record<number, AssessmentQuestionOption[]>>({});
  const [result, setResult] = useState<AssessmentAttempt | null>(null);
  const [sectionGate, setSectionGate] = useState<AssessmentSectionGate | null>(null);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    if (!numericId) return;
    Promise.all([
      apiRequest<AssessmentQuestion[]>(`/api/assessments/${numericId}/questions`),
      apiRequest<AssessmentSectionGate | null>(`/api/assessments/${numericId}/section-gate`),
    ])
      .then(async ([qs, gate]) => {
        setSectionGate(gate);
        setQuestions(qs);
        const map: Record<number, AssessmentQuestionOption[]> = {};
        await Promise.all(
          qs
            .filter((q) => q.questionType === 'MultipleChoice')
            .map(async (q) => {
              map[q.assessmentQuestionId] = await apiRequest<AssessmentQuestionOption[]>(
                `/api/assessments/questions/${q.assessmentQuestionId}/options`,
              );
            }),
        );
        setOptionsByQ(map);
      })
      .catch(() => {
        setQuestions([]);
        setSectionGate(null);
      });
  }, [numericId]);

  async function handleStart() {
    setError('');
    setSuccess('');
    try {
      const res = await apiRequest<{ assessmentAttemptId: number }>(
        `/api/assessments/${numericId}/attempts`,
        {
          method: 'POST',
          body: JSON.stringify({ courseEnrollmentId: Number(courseEnrollmentId) }),
        },
      );
      setAttemptId(res.assessmentAttemptId);
      setSuccess(`بدأت المحاولة رقم #${res.assessmentAttemptId}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر بدء المحاولة.');
    }
  }

  async function handleSaveAnswer(
    questionId: number,
    payload: { selectedOptionId?: number; booleanAnswer?: boolean; essayText?: string },
  ) {
    if (!attemptId) return;
    setError('');
    try {
      await apiRequest(`/api/assessments/attempts/${attemptId}/answers`, {
        method: 'POST',
        body: JSON.stringify({
          assessmentQuestionId: questionId,
          selectedOptionId: payload.selectedOptionId ?? null,
          booleanAnswer: payload.booleanAnswer ?? null,
          essayText: payload.essayText ?? null,
        }),
      });
      setSuccess('تم حفظ الإجابة.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حفظ الإجابة.');
    }
  }

  async function handleSubmit() {
    if (!attemptId) return;
    setError('');
    try {
      const res = await apiRequest<AssessmentAttempt>(
        `/api/assessments/attempts/${attemptId}/submit`,
        { method: 'POST' },
      );
      setResult(res);
      setSuccess('تم تسليم المحاولة بنجاح.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تسليم المحاولة.');
    }
  }

  return (
    <div className="space-y-6">
      <h2 className="text-xl font-extrabold text-slate-900">التقييم #{numericId}</h2>
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      {!attemptId && (
        <div className="bg-white rounded-2xl border border-slate-200 p-6 flex flex-col sm:flex-row gap-3">
          <input
            type="number"
            value={courseEnrollmentId}
            onChange={(e) => setCourseEnrollmentId(e.target.value)}
            placeholder="رقم تسجيلك في الكورس (CourseEnrollmentId)"
            className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
          <button
            type="button"
            disabled={!courseEnrollmentId}
            onClick={() => void handleStart()}
            className="rounded-xl bg-blue-600 text-white px-6 py-2.5 text-sm font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
          >
            بدء المحاولة
          </button>
        </div>
      )}

      {attemptId && !result && (
        <div className="space-y-4">
          {questions.map((q) => (
            <div key={q.assessmentQuestionId} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-3">
              <div className="font-extrabold text-slate-900">
                {q.sortOrder}. {q.questionText}{' '}
                <span className="text-xs font-semibold text-slate-500">
                  ({q.maximumMarks} درجة)
                </span>
              </div>

              {q.questionType === 'MultipleChoice' && (
                <div className="space-y-2">
                  {(optionsByQ[q.assessmentQuestionId] ?? []).map((opt) => (
                    <button
                      key={opt.assessmentQuestionOptionId}
                      type="button"
                      onClick={() =>
                        void handleSaveAnswer(q.assessmentQuestionId, {
                          selectedOptionId: opt.assessmentQuestionOptionId,
                        })
                      }
                      className="w-full text-right rounded-xl border border-slate-200 px-4 py-2 text-sm hover:border-blue-500 hover:bg-blue-50 cursor-pointer"
                    >
                      {opt.optionText}
                    </button>
                  ))}
                </div>
              )}

              {q.questionType === 'TrueFalse' && (
                <div className="flex gap-3">
                  <button
                    type="button"
                    onClick={() =>
                      void handleSaveAnswer(q.assessmentQuestionId, { booleanAnswer: true })
                    }
                    className="px-4 py-2 rounded-xl border border-slate-200 text-sm font-bold hover:bg-emerald-50 cursor-pointer"
                  >
                    صح
                  </button>
                  <button
                    type="button"
                    onClick={() =>
                      void handleSaveAnswer(q.assessmentQuestionId, { booleanAnswer: false })
                    }
                    className="px-4 py-2 rounded-xl border border-slate-200 text-sm font-bold hover:bg-rose-50 cursor-pointer"
                  >
                    خطأ
                  </button>
                </div>
              )}

              {q.questionType === 'Essay' && (
                <textarea
                  rows={3}
                  placeholder="اكتب إجابتك ثم اخرج من الحقل للحفظ..."
                  onBlur={(e) => {
                    if (e.target.value.trim()) {
                      void handleSaveAnswer(q.assessmentQuestionId, {
                        essayText: e.target.value.trim(),
                      });
                    }
                  }}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
                />
              )}
            </div>
          ))}

          <button
            type="button"
            onClick={() => void handleSubmit()}
            className="rounded-xl bg-emerald-600 text-white px-6 py-3 text-sm font-extrabold hover:bg-emerald-700 cursor-pointer"
          >
            تسليم الإجابات نهائيًا
          </button>
        </div>
      )}

      {result && (
        <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-2">
          <div className="flex items-center justify-between">
            <h3 className="text-lg font-extrabold text-slate-900">نتيجة المحاولة</h3>
            <StatusBadge status={result.gradingStatus} />
          </div>
          <p className="text-sm text-slate-700">
            الدرجة: {result.totalEarnedMarks ?? 0} / {result.totalMaximumMarks ?? 0}
          </p>
          {sectionGate && result.totalMaximumMarks && result.totalMaximumMarks > 0 && (
            <div className="mt-3 rounded-xl border border-blue-100 bg-blue-50 p-4 text-sm">
              {result.gradingStatus !== 'Complete' ? (
                <p className="text-blue-900">الامتحان يحتاج تصحيحًا يدويًا قبل اعتماد النتيجة وفتح القسم.</p>
              ) : (() => {
                const percentage = ((result.totalEarnedMarks ?? 0) / result.totalMaximumMarks!) * 100;
                const passed = percentage >= sectionGate.requiredScorePercentage;
                return (
                  <div className={passed ? 'text-emerald-800' : 'text-blue-900'}>
                    <p className="font-bold">
                      نتيجتك {percentage.toFixed(1)}%، والمطلوب {sectionGate.requiredScorePercentage}%.
                      {passed ? ` تم فتح قسم «${sectionGate.courseSectionTitle}».` : ' القسم ما زال مقفولًا.'}
                    </p>
                    {!passed && (
                      <button
                        type="button"
                        onClick={() => {
                          setResult(null);
                          setAttemptId(null);
                          void handleStart();
                        }}
                        className="mt-3 rounded-lg bg-blue-600 px-4 py-2 text-xs font-bold text-white hover:bg-blue-700"
                      >
                        أعد الامتحان
                      </button>
                    )}
                  </div>
                );
              })()}
            </div>
          )}
        </div>
      )}
    </div>
  );
}
