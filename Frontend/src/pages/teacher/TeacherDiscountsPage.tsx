import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Loader2, Plus } from 'lucide-react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { Course, Discount, PagedResult, TeacherSpace } from '../../types/api';

interface Props {
  space: TeacherSpace | null;
}

export function TeacherDiscountsPage({ space }: Props) {
  const [discounts, setDiscounts] = useState<Discount[]>([]);
  const [name, setName] = useState('');
  const [discountType, setDiscountType] = useState<'Percentage' | 'Fixed'>('Percentage');
  const [discountValue, setDiscountValue] = useState('10');
  const [courseIdToLink, setCourseIdToLink] = useState<Record<number, string>>({});
  const [courseSearchByDiscount, setCourseSearchByDiscount] = useState<Record<number, string>>({});
  const [courses, setCourses] = useState<Course[]>([]);
  const [openCourseSearch, setOpenCourseSearch] = useState<number | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    if (!space) return;
    setLoading(true);
    try {
      const data = await apiRequest<Discount[]>(
        `/api/teacher-spaces/${space.teacherSpaceId}/discounts`,
      );
      setDiscounts(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الخصومات.');
    } finally {
      setLoading(false);
    }
  }, [space]);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    if (!space) return;
    let cancelled = false;
    void apiRequest<PagedResult<Course>>(
      `/api/teacher-spaces/${space.teacherSpaceId}/courses?pageNumber=1&pageSize=200`,
    ).then((result) => {
      if (!cancelled) setCourses(result.items.filter((course) => !course.isDeleted));
    }).catch(() => {
      if (!cancelled) setCourses([]);
    });
    return () => { cancelled = true; };
  }, [space]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    if (!space) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest('/api/discounts', {
        method: 'POST',
        body: JSON.stringify({
          teacherSpaceId: space.teacherSpaceId,
          name: name.trim(),
          discountType,
          discountValue: Number(discountValue),
          startsAt: new Date().toISOString(),
          expiresAt: null,
          isActive: true,
        }),
      });
      setName('');
      setSuccess('تم إنشاء الخصم بنجاح.');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر إنشاء الخصم.');
    }
  }

  async function handleToggle(discount: Discount) {
    setError('');
    try {
      await apiRequest(`/api/discounts/${discount.discountId}/active`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: !discount.isActive }),
      });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث حالة الخصم.');
    }
  }

  async function handleLinkCourse(discountId: number) {
    const courseId = Number(courseIdToLink[discountId]);
    if (!courseId) return;
    setError('');
    setSuccess('');
    try {
      await apiRequest(`/api/discounts/${discountId}/courses/${courseId}`, { method: 'POST' });
      setSuccess(`تم ربط الكورس #${courseId} بالخصم.`);
      setCourseIdToLink((prev) => ({ ...prev, [discountId]: '' }));
      setCourseSearchByDiscount((prev) => ({ ...prev, [discountId]: '' }));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر ربط الكورس.');
    }
  }

  if (!space) {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-6 text-sm text-slate-600">
        أنشئ مساحتك التعليمية أولًا من تبويب «نظرة عامة».
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleCreate}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900 flex items-center gap-2">
          <Plus className="h-5 w-5 text-blue-600" />
          إنشاء خصم جديد
        </h2>
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <input
            type="text"
            required
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="اسم الخصم"
            className="rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
          <select
            value={discountType}
            onChange={(e) => setDiscountType(e.target.value as 'Percentage' | 'Fixed')}
            className="rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm"
          >
            <option value="Percentage">نسبة مئوية (%)</option>
            <option value="Fixed">مبلغ ثابت (ج.م)</option>
          </select>
          <input
            type="number"
            min="0"
            step="0.01"
            required
            value={discountValue}
            onChange={(e) => setDiscountValue(e.target.value)}
            className="rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none focus:border-blue-600"
          />
        </div>
        <button
          type="submit"
          className="rounded-xl bg-blue-600 text-white px-5 py-2.5 text-sm font-bold hover:bg-blue-700 cursor-pointer"
        >
          حفظ الخصم
        </button>
      </form>

      {loading ? (
        <div className="flex items-center justify-center py-8 gap-2 text-slate-500">
          <Loader2 className="h-5 w-5 animate-spin" />
          جارٍ التحميل...
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {discounts.map((d) => (
            <div key={d.discountId} className="bg-white rounded-2xl border border-slate-200 p-5 space-y-3">
              <div className="flex items-center justify-between gap-2">
                <h3 className="font-extrabold text-slate-900">{d.name}</h3>
                <StatusBadge status={d.isActive ? 'Active' : 'Cancelled'} />
              </div>
              <p className="text-sm font-bold text-blue-600">
                {d.discountType === 'Percentage' ? `${d.discountValue}%` : `${d.discountValue} ج.م`}
              </p>
              <div className="flex items-center gap-2">
                <div className="relative flex-1">
                  <input
                    type="text"
                    placeholder="ابحث عن الكورس بالاسم أو ID"
                    value={courseSearchByDiscount[d.discountId] ?? ''}
                    onFocus={() => setOpenCourseSearch(d.discountId)}
                    onChange={(event) => {
                      setCourseSearchByDiscount((prev) => ({ ...prev, [d.discountId]: event.target.value }));
                      setCourseIdToLink((prev) => ({ ...prev, [d.discountId]: '' }));
                      setOpenCourseSearch(d.discountId);
                    }}
                    className="w-full rounded-lg border border-slate-300 px-3 py-1.5 text-xs outline-none focus:border-blue-600"
                  />
                  {openCourseSearch === d.discountId && courseSearchByDiscount[d.discountId]?.trim() && (
                    <div className="absolute z-20 mt-1 max-h-56 w-full overflow-auto rounded-lg border border-slate-200 bg-white shadow-lg">
                      {courses.filter((course) =>
                        course.title.toLocaleLowerCase().includes(courseSearchByDiscount[d.discountId].trim().toLocaleLowerCase()) ||
                        String(course.courseId) === courseSearchByDiscount[d.discountId].trim(),
                      ).slice(0, 8).map((course) => (
                        <button
                          key={course.courseId}
                          type="button"
                          onClick={() => {
                            setCourseIdToLink((prev) => ({ ...prev, [d.discountId]: String(course.courseId) }));
                            setCourseSearchByDiscount((prev) => ({ ...prev, [d.discountId]: `${course.title} (#${course.courseId})` }));
                            setOpenCourseSearch(null);
                          }}
                          className="flex w-full items-center justify-between gap-2 px-3 py-2 text-right text-xs hover:bg-blue-50"
                        >
                          <span className="font-semibold">{course.title}</span>
                          <span className="text-slate-500">ID: {course.courseId}</span>
                        </button>
                      ))}
                    </div>
                  )}
                </div>
                <button
                  type="button"
                  onClick={() => void handleLinkCourse(d.discountId)}
                  className="px-3 py-1.5 rounded-lg bg-teal-600 text-white text-xs font-bold hover:bg-teal-700 cursor-pointer"
                >
                  ربط كورس
                </button>
                <button
                  type="button"
                  onClick={() => void handleToggle(d)}
                  className="px-3 py-1.5 rounded-lg bg-slate-100 text-slate-700 text-xs font-bold hover:bg-slate-200 cursor-pointer"
                >
                  {d.isActive ? 'تعطيل' : 'تفعيل'}
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
