import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  AlertCircle,
  BookOpen,
  ClipboardCheck,
  CreditCard,
  LayoutDashboard,
  Loader2,
  MessageSquare,
  Plus,
  Tag,
  User,
  Users,
  Wallet,
} from 'lucide-react';
import { Link, Route, Routes } from 'react-router-dom';
import { AppShell, type NavItem } from '../components/AppShell';
import { ProfilePage } from './ProfilePage';
import { TeacherCourseDetailPage } from './teacher/TeacherCourseDetailPage';
import { TeacherDiscountsPage } from './teacher/TeacherDiscountsPage';
import { TeacherMembersPage } from './teacher/TeacherMembersPage';
import { TeacherPaymentsPage } from './teacher/TeacherPaymentsPage';
import { TeacherAssessmentsPage } from './teacher/TeacherAssessmentsPage';
import { TeacherUsageStatementsPage } from './teacher/TeacherUsageStatementsPage';
import { TeacherOfflineCouponsPage } from './teacher/TeacherOfflineCouponsPage';
import { API_BASE_URL, apiRequest, ApiError } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { getStudyYearArabicName } from '../utils/studyYears';
import type {
  Course,
  PagedResult,
  QuotaUsage,
  StudyYear,
  TeacherPost,
  TeacherSpace,
  TeacherTeachingProfile,
} from '../types/api';

const navItems: NavItem[] = [
  { label: 'كشوف رسوم الفيديو', to: '/teacher/usage-fees', icon: <Wallet className="h-4 w-4" /> },
  { label: 'كوبونات الأوفلاين', to: '/teacher/offline-coupons', icon: <CreditCard className="h-4 w-4" /> },
  { label: 'نظرة عامة', to: '/teacher', icon: <LayoutDashboard className="h-4 w-4" />, end: true },
  { label: 'الكورسات', to: '/teacher/courses', icon: <BookOpen className="h-4 w-4" /> },
  { label: 'الخصومات', to: '/teacher/discounts', icon: <Tag className="h-4 w-4" /> },
  { label: 'المدفوعات والإيصالات', to: '/teacher/payments', icon: <CreditCard className="h-4 w-4" /> },
  { label: 'الامتحانات والتصحيح', to: '/teacher/assessments', icon: <ClipboardCheck className="h-4 w-4" /> },
  { label: 'الأعضاء والمساعدون', to: '/teacher/members', icon: <Users className="h-4 w-4" /> },
  { label: 'البوستات', to: '/teacher/posts', icon: <MessageSquare className="h-4 w-4" /> },
  { label: 'الحساب الشخصي', to: '/teacher/profile', icon: <User className="h-4 w-4" /> },
];

function useTeacherSpace() {
  const { account } = useAuth();
  const [space, setSpace] = useState<TeacherSpace | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await apiRequest<TeacherSpace>('/api/teacher-spaces/mine');
      setSpace(result);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setSpace(null);
      } else {
        setError(err instanceof ApiError ? err.message : 'تعذر تحميل المساحة التعليمية.');
      }
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (account?.accountType === 'Teacher') {
      void load();
    } else {
      setLoading(false);
    }
  }, [account?.accountType, load]);

  return { space, loading, error, reload: load };
}

function TeacherOverview({
  space,
  loading,
  error,
  reload,
}: {
  space: TeacherSpace | null;
  loading: boolean;
  error: string;
  reload: () => Promise<void>;
}) {
  const { account } = useAuth();
  const [quota, setQuota] = useState<QuotaUsage | null>(null);
  const [spaceName, setSpaceName] = useState('');
  const [creating, setCreating] = useState(false);
  const [createErr, setCreateErr] = useState('');
  const [imageFile, setImageFile] = useState<File | null>(null);
  const [uploadingImg, setUploadingImg] = useState(false);
  const [imgMsg, setImgMsg] = useState('');
  const [imgVersion, setImgVersion] = useState(0);
  const [description, setDescription] = useState(space?.description ?? '');
  const [descriptionSaving, setDescriptionSaving] = useState(false);
  const [descriptionMsg, setDescriptionMsg] = useState('');
  const [teachingProfile, setTeachingProfile] = useState<TeacherTeachingProfile | null>(null);
  const [teachingProfileSaving, setTeachingProfileSaving] = useState(false);
  const [teachingProfileMsg, setTeachingProfileMsg] = useState('');

  useEffect(() => {
    apiRequest<TeacherTeachingProfile>('/api/teacher-profile/me/teaching-profile')
      .then(setTeachingProfile)
      .catch(() => setTeachingProfile(null));
  }, []);

  async function handleSaveTeachingProfile(subjectName: string, stages: TeacherTeachingProfile['stages']) {
    setTeachingProfileSaving(true);
    setTeachingProfileMsg('');
    try {
      await apiRequest<void>('/api/teacher-profile/me/teaching-profile', {
        method: 'PUT',
        body: JSON.stringify({ subjectName, stages }),
      });
      setTeachingProfile({ personId: account?.personId ?? 0, subjectName, stages, isConfigured: true });
      setTeachingProfileMsg('تم حفظ المادة والمراحل.');
    } catch (err) {
      setTeachingProfileMsg(err instanceof ApiError ? err.message : 'تعذر حفظ بيانات التدريس.');
    } finally {
      setTeachingProfileSaving(false);
    }
  }

  useEffect(() => setDescription(space?.description ?? ''), [space?.teacherSpaceId, space?.description]);

  useEffect(() => {
    if (!space) return;
    apiRequest<QuotaUsage>(`/api/teacher-spaces/${space.teacherSpaceId}/quota`)
      .then(setQuota)
      .catch(() => setQuota(null));
  }, [space]);

  async function handleCreateSpace(e: FormEvent) {
    e.preventDefault();
    if (!account) return;
    setCreateErr('');
    setCreating(true);
    try {
      await apiRequest<{ teacherSpaceId: number }>('/api/teacher-spaces', {
        method: 'POST',
        body: JSON.stringify({ ownerPersonId: account.personId, name: spaceName.trim() }),
      });
      await reload();
    } catch (err) {
      setCreateErr(err instanceof ApiError ? err.message : 'تعذر إنشاء المساحة.');
    } finally {
      setCreating(false);
    }
  }

  if (loading) {
    return (
      <div className="flex items-center justify-center py-16 text-slate-500 gap-2">
        <Loader2 className="h-5 w-5 animate-spin" />
        <span>جارٍ التحميل...</span>
      </div>
    );
  }

  if (account?.accountType === 'Assistant') {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-8">
        <h2 className="text-xl font-extrabold text-slate-900 mb-2">مساحة المساعد</h2>
        <p className="text-sm text-slate-600">
          تُطبَّق صلاحياتك من السيرفر تلقائيًا حسب الصلاحيات التي منحها لك المعلم (Allow / Deny).
        </p>
      </div>
    );
  }

  if (!space) {
    return (
      <div className="space-y-6">
      <TeacherTeachingProfileForm profile={teachingProfile} saving={teachingProfileSaving} message={teachingProfileMsg} onSave={handleSaveTeachingProfile} />
      <div className="max-w-lg bg-white rounded-2xl border border-slate-200 p-6 sm:p-8">
        <h2 className="text-xl font-extrabold text-slate-900 mb-1.5">أنشئ مساحتك التعليمية</h2>
        <p className="text-sm text-slate-500 mb-5">
          كل معلم يمتلك مساحة واحدة خاصة به لإدارة الطلاب والكورسات.
        </p>
        {(error || createErr) && (
          <div className="mb-4 flex items-center gap-2 rounded-xl bg-rose-50 border border-rose-200 p-3 text-sm text-rose-700">
            <AlertCircle className="h-4 w-4 shrink-0" />
            <span>{createErr || error}</span>
          </div>
        )}
        <form onSubmit={handleCreateSpace} className="space-y-4">
          <input
            type="text"
            required
            value={spaceName}
            onChange={(e) => setSpaceName(e.target.value)}
            placeholder="مثال: أكاديمية أ. أحمد للرياضيات"
            className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20 outline-none"
          />
          <button
            type="submit"
            disabled={creating || !teachingProfile?.isConfigured}
            className="inline-flex items-center gap-2 rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
          >
            {creating && <Loader2 className="h-4 w-4 animate-spin" />}
            إنشاء المساحة
          </button>
        </form>
        {!teachingProfile?.isConfigured && <p className="mt-3 text-xs font-semibold text-amber-700">حدد المادة والمرحلة التي تدرّسها أولًا.</p>}
      </div>
      </div>
    );
  }

  const statCards = [
    {
      label: 'الطلاب النشطون',
      value: quota ? `${quota.students} / ${quota.maxStudents ?? '∞'}` : '—',
      icon: <Users className="h-5 w-5 text-blue-600" />,
      bg: 'bg-blue-50',
    },
    {
      label: 'الكورسات',
      value: quota ? `${quota.courses} / ${quota.maxCourses ?? '∞'}` : '—',
      icon: <BookOpen className="h-5 w-5 text-teal-600" />,
      bg: 'bg-teal-50',
    },
    {
      label: 'الفيديوهات',
      value: quota ? `${quota.videos} / ${quota.maxVideos ?? '∞'}` : '—',
      icon: <LayoutDashboard className="h-5 w-5 text-indigo-600" />,
      bg: 'bg-indigo-50',
    },
    {
      label: 'التخزين (GB)',
      value: quota ? `${quota.storageGB} / ${quota.maxStorageGB ?? '∞'}` : '—',
      icon: <MessageSquare className="h-5 w-5 text-amber-600" />,
      bg: 'bg-amber-50',
    },
  ];

  async function handleUploadImage(e: FormEvent) {
    e.preventDefault();
    if (!space || !imageFile) return;
    setUploadingImg(true);
    setImgMsg('');
    const formData = new FormData();
    formData.append('file', imageFile);
    try {
      await apiRequest<void>(`/api/teacher-spaces/${space.teacherSpaceId}/image`, {
        method: 'PUT',
        body: formData,
      });
      setImageFile(null);
      setImgVersion((v) => v + 1);
      setImgMsg('تم تحديث صورة المساحة بنجاح.');
    } catch (err) {
      setImgMsg(err instanceof ApiError ? err.message : 'تعذر رفع الصورة.');
    } finally {
      setUploadingImg(false);
    }
  }

  async function handleSaveDescription(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    setDescriptionSaving(true);
    setDescriptionMsg('');
    try {
      await apiRequest<void>(`/api/teacher-spaces/${space.teacherSpaceId}/description`, {
        method: 'PUT',
        body: JSON.stringify({ description: description.trim() || null }),
      });
      setDescriptionMsg('تم حفظ وصف المساحة.');
      await reload();
    } catch (err) {
      setDescriptionMsg(err instanceof ApiError ? err.message : 'تعذر حفظ الوصف.');
    } finally {
      setDescriptionSaving(false);
    }
  }

  return (
    <div className="space-y-6">
      <TeacherTeachingProfileForm profile={teachingProfile} saving={teachingProfileSaving} message={teachingProfileMsg} onSave={handleSaveTeachingProfile} />
      <div className="rounded-2xl bg-gradient-to-l from-blue-600 to-teal-600 text-white p-6 sm:p-8 flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-4">
          <div className="h-20 w-20 rounded-2xl overflow-hidden bg-white/15 border border-white/30 flex items-center justify-center shrink-0">
            <img
              src={`${API_BASE_URL}/api/teacher-spaces/${space.teacherSpaceId}/image?v=${imgVersion}`}
              alt={space.name}
              onError={(ev) => {
                (ev.currentTarget as HTMLImageElement).style.display = 'none';
              }}
              onLoad={(ev) => {
                (ev.currentTarget as HTMLImageElement).style.display = 'block';
              }}
              className="h-full w-full object-cover"
            />
          </div>
          <div>
            <h2 className="text-xl sm:text-2xl font-extrabold">{space.name}</h2>
            <p className="text-sm text-blue-50/90 mt-1">حالة المساحة: {space.status}</p>
          </div>
        </div>
        <span className="px-3.5 py-1.5 rounded-full bg-white/15 border border-white/25 text-xs font-bold">
          رقم المساحة #{space.teacherSpaceId}
        </span>
      </div>

      <form
        onSubmit={handleUploadImage}
        className="bg-white rounded-2xl border border-slate-200 p-5 flex flex-col sm:flex-row sm:items-center gap-3"
      >
        <div className="text-sm font-extrabold text-slate-800 shrink-0">صورة المدرس على كارت المساحة:</div>
        <input
          type="file"
          accept="image/jpeg,image/png"
          onChange={(e) => setImageFile(e.target.files?.[0] ?? null)}
          className="flex-1 rounded-xl border border-slate-300 px-3 py-2 text-xs bg-white"
        />
        <button
          type="submit"
          disabled={!imageFile || uploadingImg}
          className="px-5 py-2.5 rounded-xl bg-blue-600 text-white text-xs font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer shrink-0"
        >
          {uploadingImg ? 'جارٍ الرفع...' : 'حفظ الصورة'}
        </button>
        {imgMsg && <span className="text-xs font-bold text-teal-600">{imgMsg}</span>}
      </form>

      <form onSubmit={handleSaveDescription} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-3">
        <label htmlFor="teacher-space-description" className="block text-sm font-extrabold text-slate-800">وصفك ووصف مساحتك التعليمية</label>
        <textarea
          id="teacher-space-description"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          maxLength={2000}
          rows={4}
          placeholder="اكتب نبذة عنك وعن المواد أو أسلوب التدريس في مساحتك..."
          className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20"
        />
        <div className="flex flex-wrap items-center gap-3">
          <button type="submit" disabled={descriptionSaving} className="rounded-xl bg-blue-600 px-5 py-2.5 text-xs font-bold text-white hover:bg-blue-700 disabled:opacity-60">
            {descriptionSaving ? 'جارٍ الحفظ...' : 'حفظ الوصف'}
          </button>
          {descriptionMsg && <span className="text-xs font-bold text-teal-700">{descriptionMsg}</span>}
        </div>
      </form>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {statCards.map((c) => (
          <div key={c.label} className="bg-white rounded-2xl border border-slate-200 p-5">
            <div className={`h-10 w-10 rounded-xl ${c.bg} flex items-center justify-center mb-3`}>
              {c.icon}
            </div>
            <div className="text-xs font-semibold text-slate-500">{c.label}</div>
            <div className="text-lg font-extrabold text-slate-900 mt-1">{c.value}</div>
          </div>
        ))}
      </div>
    </div>
  );
}

function TeacherTeachingProfileForm({
  profile,
  saving,
  message,
  onSave,
}: {
  profile: TeacherTeachingProfile | null;
  saving: boolean;
  message: string;
  onSave: (subjectName: string, stages: TeacherTeachingProfile['stages']) => Promise<void>;
}) {
  const [subjectName, setSubjectName] = useState(profile?.subjectName ?? '');
  const [stages, setStages] = useState<TeacherTeachingProfile['stages']>(profile?.stages ?? []);
  const [availableSubjects, setAvailableSubjects] = useState<string[]>([]);

  useEffect(() => {
    setSubjectName(profile?.subjectName ?? '');
    setStages(profile?.stages ?? []);
  }, [profile?.personId, profile?.subjectName, profile?.stages.join('|')]);

  useEffect(() => {
    if (stages.length === 0) {
      setAvailableSubjects([]);
      setSubjectName('');
      return;
    }
    const query = new URLSearchParams();
    stages.forEach((stage) => query.append('stages', stage));
    apiRequest<string[]>(`/api/teaching-subjects?${query.toString()}`)
      .then((subjects) => {
        setAvailableSubjects(subjects);
        setSubjectName((current) => subjects.includes(current) ? current : '');
      })
      .catch(() => setAvailableSubjects([]));
  }, [stages.join('|')]);

  const choices: { value: TeacherTeachingProfile['stages'][number]; label: string }[] = [
    { value: 'Primary', label: 'ابتدائي' },
    { value: 'Preparatory', label: 'إعدادي' },
    { value: 'Secondary', label: 'ثانوي' },
  ];

  return (
    <form onSubmit={(event) => { event.preventDefault(); void onSave(subjectName.trim(), stages); }} className="rounded-2xl border border-slate-200 bg-white p-6 space-y-4">
      <div><h2 className="text-lg font-extrabold text-slate-900">المادة والمراحل الدراسية</h2><p className="mt-1 text-xs text-slate-500">كل مدرس يحدد مادة واحدة، ويمكنه اختيار أكثر من مرحلة.</p></div>
      <label className="block space-y-1.5"><span className="text-sm font-bold text-slate-700">المادة (اختيار واحد)</span><select required value={subjectName} onChange={(event) => setSubjectName(event.target.value)} disabled={availableSubjects.length === 0} className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm outline-none focus:border-blue-600 disabled:bg-slate-50"><option value="">{stages.length === 0 ? 'اختر مرحلة دراسية أولًا' : 'اختر المادة'}</option>{availableSubjects.map((subject) => <option key={subject} value={subject}>{subject}</option>)}</select></label>
      <fieldset className="space-y-2"><legend className="text-sm font-bold text-slate-700">المراحل التي تدرّسها</legend><div className="flex flex-wrap gap-2">{choices.map((choice) => {
        const checked = stages.includes(choice.value);
        return <label key={choice.value} className={`cursor-pointer rounded-xl border px-4 py-2 text-sm font-bold ${checked ? 'border-blue-600 bg-blue-50 text-blue-700' : 'border-slate-200 text-slate-600'}`}><input type="checkbox" className="ml-2 accent-blue-600" checked={checked} onChange={() => setStages((current) => checked ? current.filter((item) => item !== choice.value) : [...current, choice.value])} />{choice.label}</label>;
      })}</div></fieldset>
      <div className="flex flex-wrap items-center gap-3"><button type="submit" disabled={saving || !subjectName.trim() || stages.length === 0} className="rounded-xl bg-blue-600 px-5 py-2.5 text-sm font-bold text-white disabled:opacity-60">{saving ? 'جارٍ الحفظ...' : 'حفظ بيانات التدريس'}</button>{message && <span className="text-xs font-bold text-teal-700">{message}</span>}</div>
    </form>
  );
}

function TeacherCoursesPage({ space, loading }: { space: TeacherSpace | null; loading: boolean }) {
  const [courses, setCourses] = useState<Course[]>([]);
  const [studyYears, setStudyYears] = useState<StudyYear[]>([]);
  const [teachingStages, setTeachingStages] = useState<TeacherTeachingProfile['stages']>([]);
  const [title, setTitle] = useState('');
  const [price, setPrice] = useState('0');
  const [selectedYears, setSelectedYears] = useState<number[]>([]);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const loadCourses = useCallback(async (spaceId: number) => {
    const page = await apiRequest<PagedResult<Course>>(
      `/api/teacher-spaces/${spaceId}/courses?pageNumber=1&pageSize=50`,
    );
    setCourses(page.items);
  }, []);

  useEffect(() => {
    Promise.all([
      apiRequest<StudyYear[]>('/api/study-years', { skipAuth: true }),
      apiRequest<TeacherTeachingProfile>('/api/teacher-profile/me/teaching-profile'),
    ])
      .then(([data, profile]) => {
        setStudyYears(data);
        setTeachingStages(profile.stages);
        const allowed = data.filter((year) => profile.stages.includes(year.stage as TeacherTeachingProfile['stages'][number]));
        if (allowed.length > 0) setSelectedYears([allowed[0].studyYearId]);
      })
      .catch(() => { setStudyYears([]); setTeachingStages([]); });
  }, []);

  useEffect(() => {
    if (space) {
      loadCourses(space.teacherSpaceId).catch((err) =>
        setError(err instanceof ApiError ? err.message : 'تعذر تحميل الكورسات.'),
      );
    }
  }, [space, loadCourses]);

  async function handleCreateCourse(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    setError('');
    setSaving(true);
    try {
      await apiRequest<{ courseId: number }>('/api/courses', {
        method: 'POST',
        body: JSON.stringify({
          teacherSpaceId: space.teacherSpaceId,
          title: title.trim(),
          description: null,
          originalPrice: Number(price),
          studyYearIds: selectedYears,
        }),
      });
      setTitle('');
      setPrice('0');
      await loadCourses(space.teacherSpaceId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الكورس.');
    } finally {
      setSaving(false);
    }
  }

  if (loading) return <div className="py-12 text-center text-slate-500">جارٍ التحميل...</div>;
  if (!space) {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-6 text-sm text-slate-600">
        أنشئ مساحتك التعليمية من تبويب «نظرة عامة» أولًا.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <form
        onSubmit={handleCreateCourse}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900 flex items-center gap-2">
          <Plus className="h-5 w-5 text-blue-600" />
          إضافة كورس جديد
        </h2>
        {error && (
          <div className="rounded-xl bg-rose-50 border border-rose-200 p-3 text-sm text-rose-700">
            {error}
          </div>
        )}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <input
            type="text"
            required
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="عنوان الكورس"
            className="sm:col-span-2 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
          <input
            type="number"
            min="0"
            step="0.01"
            required
            value={price}
            onChange={(e) => setPrice(e.target.value)}
            placeholder="السعر"
            className="rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
        </div>
        <div className="flex flex-wrap gap-2">
          {studyYears.filter((year) => teachingStages.includes(year.stage as TeacherTeachingProfile['stages'][number])).map((y) => {
            const active = selectedYears.includes(y.studyYearId);
            return (
              <button
                key={y.studyYearId}
                type="button"
                onClick={() =>
                  setSelectedYears((prev) =>
                    prev.includes(y.studyYearId)
                      ? prev.length > 1
                        ? prev.filter((id) => id !== y.studyYearId)
                        : prev
                      : [...prev, y.studyYearId],
                  )
                }
                className={`px-3 py-1 rounded-full text-xs font-bold border transition-colors cursor-pointer ${
                  active
                    ? 'bg-blue-600 text-white border-blue-600'
                    : 'bg-slate-50 text-slate-600 border-slate-200'
                }`}
              >
                {getStudyYearArabicName(y)}
              </button>
            );
          })}
        </div>
        <button
          type="submit"
          disabled={saving}
          className="inline-flex items-center gap-2 rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
        >
          {saving && <Loader2 className="h-4 w-4 animate-spin" />}
          إنشاء الكورس
        </button>
      </form>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {courses.map((course) => (
          <Link
            key={course.courseId}
            to={`/teacher/courses/${course.courseId}`}
            className="group overflow-hidden rounded-2xl border border-slate-200 bg-white p-4 hover:border-blue-300 hover:shadow-sm transition-all block"
          >
            <div className="-mx-4 -mt-4 mb-4 aspect-square overflow-hidden bg-gradient-to-br from-blue-600 to-teal-500 flex items-center justify-center">
              {course.hasImage ? <img src={`${API_BASE_URL}/api/courses/${course.courseId}/image`} alt={course.title} className="h-full w-full object-cover group-hover:scale-105 transition-transform" /> : <BookOpen className="h-16 w-16 text-white" />}
            </div>
            <div className="flex items-start justify-between gap-2 mb-2">
              <h3 className="font-extrabold text-slate-900">{course.title}</h3>
              <span
                className={`text-xs font-bold px-2.5 py-0.5 rounded-full shrink-0 ${
                  course.isPublished
                    ? 'bg-emerald-50 text-emerald-700'
                    : 'bg-amber-50 text-amber-700'
                }`}
              >
                {course.isPublished ? 'منشور' : 'مسودة'}
              </span>
            </div>
            <p className="text-sm font-bold text-blue-600">{course.originalPrice} ج.م</p>
            <p className="text-xs text-slate-500 mt-2">اضغط لإدارة الأقسام والدروس والفيديوهات</p>
          </Link>
        ))}
        {courses.length === 0 && (
          <div className="col-span-full bg-white rounded-2xl border border-dashed border-slate-300 p-10 text-center text-sm text-slate-500">
            لا توجد كورسات بعد. أضف أول كورس من النموذج أعلاه.
          </div>
        )}
      </div>
    </div>
  );
}

function TeacherPostsPage({ space, loading }: { space: TeacherSpace | null; loading: boolean }) {
  const [posts, setPosts] = useState<TeacherPost[]>([]);
  const [content, setContent] = useState('');
  const [audience, setAudience] = useState<'Both' | 'OnlineOnly' | 'OfflineOnly'>('Both');
  const [saving, setSaving] = useState(false);

  const loadPosts = useCallback(async (spaceId: number) => {
    const page = await apiRequest<PagedResult<TeacherPost>>(
      `/api/teacher-spaces/${spaceId}/posts?pageNumber=1&pageSize=50`,
    );
    setPosts(page.items);
  }, []);

  useEffect(() => {
    if (space) {
      void loadPosts(space.teacherSpaceId);
    }
  }, [space, loadPosts]);

  async function handlePublish(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    setSaving(true);
    try {
      await apiRequest(`/api/teacher-spaces/${space.teacherSpaceId}/posts`, {
        method: 'POST',
        body: JSON.stringify({ content: content.trim(), audience }),
      });
      setContent('');
      await loadPosts(space.teacherSpaceId);
    } finally {
      setSaving(false);
    }
  }

  if (loading) return <div className="py-12 text-center text-slate-500">جارٍ التحميل...</div>;
  if (!space) {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-6 text-sm text-slate-600">
        أنشئ مساحتك التعليمية من تبويب «نظرة عامة» أولًا.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <form
        onSubmit={handlePublish}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">بوست جديد للطلاب</h2>
        <textarea
          required
          rows={3}
          value={content}
          onChange={(e) => setContent(e.target.value)}
          placeholder="اكتب إعلانًا أو تنبيهًا للطلاب..."
          className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
        />
        <div className="flex flex-wrap items-center justify-between gap-3">
          <select
            value={audience}
            onChange={(e) => setAudience(e.target.value as 'Both' | 'OnlineOnly' | 'OfflineOnly')}
            className="rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
          >
            <option value="Both">جميع الطلاب (أونلاين وأوفلاين)</option>
            <option value="OnlineOnly">طلاب الأونلاين فقط</option>
            <option value="OfflineOnly">طلاب الأوفلاين فقط</option>
          </select>
          <button
            type="submit"
            disabled={saving}
            className="inline-flex items-center gap-2 rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 disabled:opacity-60 cursor-pointer"
          >
            {saving && <Loader2 className="h-4 w-4 animate-spin" />}
            نشر
          </button>
        </div>
      </form>

      <div className="space-y-3">
        {posts.map((post) => (
          <div key={post.teacherPostId} className="bg-white rounded-2xl border border-slate-200 p-5">
            <p className="text-sm text-slate-800 whitespace-pre-wrap">{post.content}</p>
            <div className="mt-3 text-xs text-slate-500">الجمهور: {post.audience}</div>
          </div>
        ))}
      </div>
    </div>
  );
}

export function TeacherDashboard() {
  const { space, loading, error, reload } = useTeacherSpace();

  return (
    <AppShell title="لوحة المعلم" subtitle="إدارة المساحة والكورسات والطلاب" navItems={navItems}>
      <Routes>
        <Route
          index
          element={<TeacherOverview space={space} loading={loading} error={error} reload={reload} />}
        />
        <Route path="courses" element={<TeacherCoursesPage space={space} loading={loading} />} />
        <Route path="courses/:courseId" element={<TeacherCourseDetailPage />} />
        <Route path="discounts" element={<TeacherDiscountsPage space={space} />} />
        <Route path="payments" element={<TeacherPaymentsPage />} />
        <Route path="usage-fees" element={<TeacherUsageStatementsPage space={space} />} />
        <Route path="offline-coupons" element={<TeacherOfflineCouponsPage space={space} />} />
        <Route path="assessments" element={<TeacherAssessmentsPage />} />
        <Route path="members" element={<TeacherMembersPage space={space} />} />
        <Route path="posts" element={<TeacherPostsPage space={space} loading={loading} />} />
        <Route path="profile" element={<ProfilePage />} />
      </Routes>
    </AppShell>
  );
}
