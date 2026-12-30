import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowRight, BookOpen, ClipboardCheck, Loader2, Plus, Trash2, Video as VideoIcon } from 'lucide-react';
import { API_BASE_URL, apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { Assessment, CourseSection, Lesson, PagedResult, Video } from '../../types/api';

export function TeacherCourseDetailPage() {
  const { courseId } = useParams<{ courseId: string }>();
  const numericCourseId = Number(courseId);
  const navigate = useNavigate();

  const [sections, setSections] = useState<CourseSection[]>([]);
  const [lessonsBySection, setLessonsBySection] = useState<Record<number, Lesson[]>>({});
  const [videosByLesson, setVideosByLesson] = useState<Record<number, Video[]>>({});
  const [assessments, setAssessments] = useState<Assessment[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [courseImageFile, setCourseImageFile] = useState<File | null>(null);
  const [courseImageVersion, setCourseImageVersion] = useState(0);
  const [courseImageMissing, setCourseImageMissing] = useState(false);
  const [uploadingCourseImage, setUploadingCourseImage] = useState(false);

  const [sectionTitle, setSectionTitle] = useState('');
  const [sectionOrder, setSectionOrder] = useState('1');
  const [newLessonTitle, setNewLessonTitle] = useState<Record<number, string>>({});
  const [newVideoTitle, setNewVideoTitle] = useState<Record<number, string>>({});
  const [newVideoProviderId, setNewVideoProviderId] = useState<Record<number, string>>({});
  const [newVideoStorageGB, setNewVideoStorageGB] = useState<Record<number, string>>({});

  const loadSections = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [data, assessPage] = await Promise.all([
        apiRequest<CourseSection[]>(`/api/courses/${numericCourseId}/sections`),
        apiRequest<PagedResult<Assessment>>(
          `/api/courses/${numericCourseId}/assessments?pageNumber=1&pageSize=100`,
        ).catch(() => ({ items: [], pageNumber: 1, pageSize: 100, totalCount: 0, totalPages: 0 })),
      ]);
      setSections(data);
      setAssessments(assessPage.items);
      const lessonEntries = await Promise.all(
        data.map(async (section) => {
          const lessons = await apiRequest<Lesson[]>(
            `/api/courses/sections/${section.courseSectionId}/lessons`,
          );
          return [section.courseSectionId, lessons] as const;
        }),
      );
      const lessonMap: Record<number, Lesson[]> = {};
      const videoMap: Record<number, Video[]> = {};
      for (const [sectionId, lessons] of lessonEntries) {
        lessonMap[sectionId] = lessons;
        await Promise.all(
          lessons.map(async (lesson) => {
            try {
              const videos = await apiRequest<Video[]>(
                `/api/courses/lessons/${lesson.lessonId}/videos`,
              );
              videoMap[lesson.lessonId] = videos;
            } catch {
              videoMap[lesson.lessonId] = [];
            }
          }),
        );
      }
      setLessonsBySection(lessonMap);
      setVideosByLesson(videoMap);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل محتوى الكورس.');
    } finally {
      setLoading(false);
    }
  }, [numericCourseId]);

  useEffect(() => {
    if (numericCourseId > 0) {
      void loadSections();
    }
  }, [numericCourseId, loadSections]);

  async function handlePublishCourse(isPublished: boolean) {
    setError('');
    setSuccess('');
    try {
      await apiRequest<void>(`/api/courses/${numericCourseId}/published`, {
        method: 'PUT',
        body: JSON.stringify({ isPublished }),
      });
      setSuccess(isPublished ? 'تم نشر الكورس بنجاح.' : 'تم إلغاء نشر الكورس.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة النشر.');
    }
  }

  async function handleSoftDeleteCourse() {
    setError('');
    try {
      await apiRequest<void>(`/api/courses/${numericCourseId}`, { method: 'DELETE' });
      navigate('/teacher/courses');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر حذف الكورس.');
    }
  }

  async function handleAddSection(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/courses/${numericCourseId}/sections`, {
        method: 'POST',
        body: JSON.stringify({
          title: sectionTitle.trim(),
          description: null,
          sortOrder: Number(sectionOrder) || 1,
        }),
      });
      setSectionTitle('');
      setSectionOrder(String(sections.length + 2));
      setSuccess('تم إضافة القسم.');
      await loadSections();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة القسم.');
    }
  }

  async function handleAddLesson(sectionId: number) {
    const title = (newLessonTitle[sectionId] ?? '').trim();
    if (!title) return;
    setError('');
    try {
      const existing = lessonsBySection[sectionId] ?? [];
      await apiRequest(`/api/courses/sections/${sectionId}/lessons`, {
        method: 'POST',
        body: JSON.stringify({
          title,
          description: null,
          sortOrder: existing.length + 1,
          isPublished: false,
          availableAt: null,
        }),
      });
      setNewLessonTitle((prev) => ({ ...prev, [sectionId]: '' }));
      setSuccess('تم إضافة الدرس.');
      await loadSections();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة الدرس.');
    }
  }

  async function handleToggleLesson(lesson: Lesson) {
    setError('');
    try {
      await apiRequest(`/api/courses/lessons/${lesson.lessonId}/published`, {
        method: 'PUT',
        body: JSON.stringify({ isPublished: !lesson.isPublished }),
      });
      await loadSections();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة الدرس.');
    }
  }

  async function handleAddVideo(lessonId: number) {
    const title = (newVideoTitle[lessonId] ?? '').trim();
    if (!title) return;
    const providerVideoId = (newVideoProviderId[lessonId] ?? '').trim() || null;
    const rawSize = (newVideoStorageGB[lessonId] ?? '').trim();
    const providerStorageGB = rawSize === '' ? null : Number(rawSize);
    setError('');
    try {
      await apiRequest(`/api/courses/lessons/${lessonId}/videos`, {
        method: 'POST',
        body: JSON.stringify({ title, providerVideoId, providerStorageGB }),
      });
      setNewVideoTitle((prev) => ({ ...prev, [lessonId]: '' }));
      setNewVideoProviderId((prev) => ({ ...prev, [lessonId]: '' }));
      setNewVideoStorageGB((prev) => ({ ...prev, [lessonId]: '' }));
      setSuccess('تم تسجيل الفيديو واحتساب مساحته بنجاح.');
      await loadSections();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إضافة الفيديو.');
    }
  }

  async function handleRequestDeleteVideo(videoId: number) {
    setError('');
    try {
      await apiRequest(`/api/courses/videos/${videoId}/request-delete`, { method: 'POST' });
      setSuccess('تم طلب حذف الفيديو.');
      await loadSections();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر طلب حذف الفيديو.');
    }
  }

  async function handleUploadCourseImage(e: FormEvent) {
    e.preventDefault();
    if (!courseImageFile) return;
    setUploadingCourseImage(true);
    setError('');
    setSuccess('');
    const body = new FormData();
    body.append('file', courseImageFile);
    try {
      await apiRequest<void>(`/api/courses/${numericCourseId}/image`, { method: 'PUT', body });
      setCourseImageFile(null);
      setCourseImageMissing(false);
      setCourseImageVersion((version) => version + 1);
      setSuccess('تم حفظ صورة الكورس.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر رفع صورة الكورس.');
    } finally {
      setUploadingCourseImage(false);
    }
  }

  if (loading) {
    return (
      <div className="flex items-center justify-center py-16 text-slate-500 gap-2">
        <Loader2 className="h-5 w-5 animate-spin" />
        جارٍ تحميل محتوى الكورس...
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <Link
            to="/teacher/courses"
            className="inline-flex items-center gap-1.5 text-sm font-bold text-slate-600 hover:text-blue-600"
          >
            <ArrowRight className="h-4 w-4" />
            العودة للكورسات
          </Link>
          <h2 className="text-xl font-extrabold text-slate-900">إدارة الكورس #{numericCourseId}</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => void handlePublishCourse(true)}
            className="px-4 py-2 rounded-xl bg-emerald-600 text-white text-xs font-bold hover:bg-emerald-700 cursor-pointer"
          >
            نشر الكورس
          </button>
          <button
            type="button"
            onClick={() => void handlePublishCourse(false)}
            className="px-4 py-2 rounded-xl bg-amber-500 text-white text-xs font-bold hover:bg-amber-600 cursor-pointer"
          >
            إيقاف النشر
          </button>
          <Link
            to={`/teacher/assessments?courseId=${numericCourseId}`}
            className="px-4 py-2 rounded-xl bg-indigo-600 text-white text-xs font-bold hover:bg-indigo-700"
          >
            الامتحانات والواجبات
          </Link>
          <button
            type="button"
            onClick={() => void handleSoftDeleteCourse()}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-rose-50 text-rose-700 border border-rose-200 text-xs font-bold hover:bg-rose-100 cursor-pointer"
          >
            <Trash2 className="h-3.5 w-3.5" />
            حذف الكورس
          </button>
        </div>
      </div>

      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form onSubmit={handleUploadCourseImage} className="grid gap-4 rounded-2xl border border-slate-200 bg-white p-5 sm:grid-cols-[180px_1fr] sm:items-center">
        <div className="relative aspect-square overflow-hidden rounded-xl bg-gradient-to-br from-blue-600 to-teal-500 flex items-center justify-center">
          {!courseImageMissing && <img src={`${API_BASE_URL}/api/courses/${numericCourseId}/image?v=${courseImageVersion}`} alt="صورة الكورس" className="absolute inset-0 h-full w-full object-cover" onError={() => setCourseImageMissing(true)} />}
          {courseImageMissing && <BookOpen className="h-14 w-14 text-white" />}
        </div>
        <div className="space-y-3">
          <div><h3 className="font-extrabold text-slate-900">صورة الكورس</h3><p className="mt-1 text-xs text-slate-500">ارفع صورة JPEG أو PNG، وستظهر كبطاقة مربعة للطلاب.</p></div>
          <input type="file" accept="image/jpeg,image/png" onChange={(event) => setCourseImageFile(event.target.files?.[0] ?? null)} className="block w-full rounded-xl border border-slate-300 px-3 py-2 text-xs" />
          <button type="submit" disabled={!courseImageFile || uploadingCourseImage} className="rounded-xl bg-blue-600 px-5 py-2.5 text-xs font-bold text-white hover:bg-blue-700 disabled:opacity-60">
            {uploadingCourseImage ? 'جارٍ الرفع...' : 'حفظ صورة الكورس'}
          </button>
        </div>
      </form>

      <form
        onSubmit={handleAddSection}
        className="bg-white rounded-2xl border border-slate-200 p-5 flex flex-col sm:flex-row gap-3"
      >
        <input
          type="text"
          required
          value={sectionTitle}
          onChange={(e) => setSectionTitle(e.target.value)}
          placeholder="اسم القسم الجديد (مثال: الجبر)"
          className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
        />
        <input
          type="number"
          min="1"
          value={sectionOrder}
          onChange={(e) => setSectionOrder(e.target.value)}
          className="w-24 rounded-xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-blue-600"
          title="الترتيب"
        />
        <button
          type="submit"
          className="inline-flex items-center justify-center gap-1.5 rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
        >
          <Plus className="h-4 w-4" />
          إضافة قسم
        </button>
      </form>

      <div className="space-y-4">
        {sections.map((section) => {
          const lessons = lessonsBySection[section.courseSectionId] ?? [];
          const sectionAssessments = assessments.filter(
            (a) => a.courseSectionId === section.courseSectionId && !a.lessonId,
          );
          return (
            <div
              key={section.courseSectionId}
              className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4"
            >
              <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-3">
                <h3 className="text-base font-extrabold text-slate-900">
                  {section.sortOrder}. {section.title}
                </h3>
                <div className="flex items-center gap-3">
                  <Link
                    to={`/teacher/assessments?courseId=${numericCourseId}&sectionId=${section.courseSectionId}`}
                    className="text-xs font-bold text-indigo-600 hover:underline"
                  >
                    + امتحان / واجب للقسم
                  </Link>
                  <span className="text-xs font-semibold text-slate-500">
                    {lessons.length} دروس
                  </span>
                </div>
              </div>

              <div className="space-y-3">
                {lessons.map((lesson) => {
                  const videos = videosByLesson[lesson.lessonId] ?? [];
                  const lessonAssessments = assessments.filter(
                    (a) => a.lessonId === lesson.lessonId,
                  );
                  return (
                    <div
                      key={lesson.lessonId}
                      className="rounded-xl border border-slate-200 bg-slate-50/70 p-4 space-y-3"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex items-center gap-2">
                          <span className="text-sm font-extrabold text-slate-900">
                            {lesson.sortOrder}. {lesson.title}
                          </span>
                          <StatusBadge status={lesson.isPublished ? 'Ready' : 'Pending'} />
                        </div>
                        <div className="flex items-center gap-3">
                          <Link
                            to={`/teacher/assessments?courseId=${numericCourseId}&sectionId=${section.courseSectionId}&lessonId=${lesson.lessonId}`}
                            className="text-xs font-bold text-indigo-600 hover:underline"
                          >
                            + امتحان / واجب للدرس
                          </Link>
                          <button
                            type="button"
                            onClick={() => void handleToggleLesson(lesson)}
                            className="text-xs font-bold text-blue-600 hover:underline cursor-pointer"
                          >
                            {lesson.isPublished ? 'إلغاء النشر' : 'نشر الدرس'}
                          </button>
                        </div>
                      </div>

                      {videos.length > 0 && (
                        <div className="space-y-2">
                          {videos.map((v) => (
                            <div
                              key={v.videoId}
                              className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-white border border-slate-200 px-3 py-2 text-xs"
                            >
                              <div className="flex items-center gap-2">
                                <VideoIcon className="h-4 w-4 text-teal-600" />
                                <span className="font-bold text-slate-800">{v.title}</span>
                                <StatusBadge status={v.processingStatus} />
                                {v.providerStorageGB !== null && (
                                  <span className="text-slate-500 font-semibold">
                                    ({v.providerStorageGB} GB)
                                  </span>
                                )}
                              </div>
                              {v.processingStatus !== 'Deleted' && (
                                <button
                                  type="button"
                                  onClick={() => void handleRequestDeleteVideo(v.videoId)}
                                  className="text-rose-600 font-bold hover:underline cursor-pointer"
                                >
                                  طلب حذف
                                </button>
                              )}
                            </div>
                          ))}
                        </div>
                      )}

                      <div className="flex flex-col sm:flex-row gap-2">
                        <input
                          type="text"
                          value={newVideoTitle[lesson.lessonId] ?? ''}
                          onChange={(e) =>
                            setNewVideoTitle((prev) => ({
                              ...prev,
                              [lesson.lessonId]: e.target.value,
                            }))
                          }
                          placeholder="عنوان فيديو جديد"
                          className="flex-1 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs outline-none focus:border-blue-600"
                        />
                        <input
                          type="number"
                          min="0"
                          step="0.01"
                          value={newVideoStorageGB[lesson.lessonId] ?? ''}
                          onChange={(e) =>
                            setNewVideoStorageGB((prev) => ({
                              ...prev,
                              [lesson.lessonId]: e.target.value,
                            }))
                          }
                          placeholder="الحجم (GB)"
                          className="sm:w-28 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs outline-none focus:border-blue-600"
                        />
                        <input
                          type="text"
                          value={newVideoProviderId[lesson.lessonId] ?? ''}
                          onChange={(e) =>
                            setNewVideoProviderId((prev) => ({
                              ...prev,
                              [lesson.lessonId]: e.target.value,
                            }))
                          }
                          placeholder="Bunny Video ID (اختياري)"
                          dir="ltr"
                          className="sm:w-52 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs outline-none focus:border-blue-600"
                        />
                        <button
                          type="button"
                          onClick={() => void handleAddVideo(lesson.lessonId)}
                          className="px-3.5 py-1.5 rounded-lg bg-teal-600 text-white text-xs font-bold hover:bg-teal-700 cursor-pointer"
                        >
                          إضافة فيديو
                        </button>
                      </div>

                      {lessonAssessments.length > 0 && (
                        <div className="space-y-1.5 border-t border-slate-200 pt-2">
                          {lessonAssessments.map((a) => (
                            <div
                              key={a.assessmentId}
                              className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-indigo-200 bg-indigo-50/70 px-3 py-1.5 text-xs"
                            >
                              <div className="flex items-center gap-2">
                                <ClipboardCheck className="h-3.5 w-3.5 text-indigo-600" />
                                <span className="font-bold text-indigo-900">{a.title}</span>
                                <span className="text-indigo-700">
                                  ({a.assessmentType === 'Exam' ? 'امتحان' : 'واجب'})
                                </span>
                                <StatusBadge status={a.isPublished ? 'Active' : 'Pending'} />
                              </div>
                              <Link
                                to={`/teacher/assessments?courseId=${numericCourseId}`}
                                className="font-bold text-indigo-700 hover:underline"
                              >
                                إدارة
                              </Link>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>

              {sectionAssessments.length > 0 && (
                <div className="space-y-1.5 pt-1">
                  {sectionAssessments.map((a) => (
                    <div
                      key={a.assessmentId}
                      className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-indigo-200 bg-indigo-50/70 px-3 py-2 text-xs"
                    >
                      <div className="flex items-center gap-2">
                        <ClipboardCheck className="h-3.5 w-3.5 text-indigo-600" />
                        <span className="font-bold text-indigo-900">{a.title}</span>
                        <span className="text-indigo-700">
                          ({a.assessmentType === 'Exam' ? 'امتحان على القسم' : 'واجب على القسم'})
                        </span>
                        <StatusBadge status={a.isPublished ? 'Active' : 'Pending'} />
                      </div>
                      <Link
                        to={`/teacher/assessments?courseId=${numericCourseId}`}
                        className="font-bold text-indigo-700 hover:underline"
                      >
                        إدارة
                      </Link>
                    </div>
                  ))}
                </div>
              )}

              <div className="flex flex-col sm:flex-row gap-2 pt-1">
                <input
                  type="text"
                  value={newLessonTitle[section.courseSectionId] ?? ''}
                  onChange={(e) =>
                    setNewLessonTitle((prev) => ({
                      ...prev,
                      [section.courseSectionId]: e.target.value,
                    }))
                  }
                  placeholder="عنوان درس جديد في هذا القسم"
                  className="flex-1 rounded-xl border border-slate-300 px-3.5 py-2 text-sm outline-none focus:border-blue-600"
                />
                <button
                  type="button"
                  onClick={() => void handleAddLesson(section.courseSectionId)}
                  className="px-4 py-2 rounded-xl bg-slate-900 text-white text-xs font-bold hover:bg-slate-800 cursor-pointer"
                >
                  إضافة درس
                </button>
              </div>
            </div>
          );
        })}

        {sections.length === 0 && (
          <div className="bg-white rounded-2xl border border-dashed border-slate-300 p-10 text-center text-sm text-slate-500">
            لا توجد أقسام بعد. أضف أول قسم لهذا الكورس من النموذج أعلاه.
          </div>
        )}
      </div>
    </div>
  );
}
