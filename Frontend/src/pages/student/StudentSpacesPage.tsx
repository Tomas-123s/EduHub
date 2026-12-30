import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, GraduationCap, Search, Star } from 'lucide-react';
import { API_BASE_URL, apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import type { TeacherSpaceSummary } from '../../types/api';

export function StudentSpacesPage() {
  const [searchQuery, setSearchQuery] = useState('');
  const [subjects, setSubjects] = useState<string[]>([]);
  const [selectedSubject, setSelectedSubject] = useState<string>('');
  const [spaces, setSpaces] = useState<TeacherSpaceSummary[]>([]);
  const [loadingSpaces, setLoadingSpaces] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    apiRequest<string[]>('/api/teacher-spaces/subjects')
      .then(setSubjects)
      .catch(() => setSubjects([]));
  }, []);

  const loadSpaces = useCallback(async (query: string, subject: string) => {
    setLoadingSpaces(true);
    setError('');
    try {
      const params = new URLSearchParams();
      if (query.trim()) params.set('search', query.trim());
      if (subject.trim()) params.set('subject', subject.trim());
      const qs = params.toString() ? `?${params.toString()}` : '';
      const list = await apiRequest<TeacherSpaceSummary[]>(`/api/teacher-spaces/browse${qs}`);
      setSpaces(list);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل مساحات المعلمين.');
    } finally {
      setLoadingSpaces(false);
    }
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadSpaces(searchQuery, selectedSubject);
    }, 220);
    return () => window.clearTimeout(timer);
  }, [searchQuery, selectedSubject, loadSpaces]);

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />

      {/* Search bar & subject filter tabs */}
      <div className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4">
        <div className="relative">
          <Search className="h-4 w-4 text-slate-400 absolute right-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="ابحث باسم المدرس أو اسم المساحة التعليمية..."
            className="w-full rounded-xl border border-slate-300 pr-10 pl-4 py-2.5 text-sm outline-none focus:border-blue-600 focus:ring-2 focus:ring-blue-600/20"
          />
          {searchQuery.trim() && spaces.length > 0 && (
            <div className="absolute z-20 mt-1 max-h-72 w-full overflow-auto rounded-xl border border-slate-200 bg-white shadow-lg">
              {spaces.slice(0, 8).map((space) => (
                <Link
                  key={space.teacherSpaceId}
                  to={`/student/spaces/${space.teacherSpaceId}`}
                  state={{ space }}
                  className="flex items-center justify-between gap-3 border-b border-slate-100 px-4 py-3 text-right last:border-b-0 hover:bg-blue-50"
                >
                  <span>
                    <span className="block text-sm font-bold text-slate-800">{space.name}</span>
                    <span className="mt-0.5 block text-xs text-slate-500">
                      المدرس: {space.teacherName}
                      {space.subjectName ? ` • ${space.subjectName}` : ''}
                    </span>
                  </span>
                  <span className="shrink-0 text-xs text-slate-500">مساحة #{space.teacherSpaceId}</span>
                </Link>
              ))}
            </div>
          )}
        </div>

        {/* Subject filter tabs (All + Subjects) */}
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setSelectedSubject('')}
            className={`px-4 py-1.5 rounded-full text-xs font-bold border transition-colors cursor-pointer ${
              selectedSubject === ''
                ? 'bg-blue-600 text-white border-blue-600 shadow-sm'
                : 'bg-slate-50 text-slate-700 border-slate-200 hover:border-blue-300'
            }`}
          >
            الكل
          </button>
          {subjects.map((subject) => (
            <button
              key={subject}
              type="button"
              onClick={() => setSelectedSubject(subject)}
              className={`px-4 py-1.5 rounded-full text-xs font-bold border transition-colors cursor-pointer ${
                selectedSubject === subject
                  ? 'bg-blue-600 text-white border-blue-600 shadow-sm'
                  : 'bg-slate-50 text-slate-700 border-slate-200 hover:border-blue-300'
              }`}
            >
              {subject}
            </button>
          ))}
        </div>
      </div>

      {/* Square TeacherSpace Cards */}
      <div className="space-y-3">
        <div className="flex items-center justify-between gap-2">
          <h2 className="text-base font-extrabold text-slate-900">
            {selectedSubject ? `مدرسو مادة ${selectedSubject}` : 'جميع مساحات المعلمين'}
          </h2>
          {!loadingSpaces && (
            <span className="text-xs font-bold text-slate-500">
              {spaces.length} {spaces.length === 1 ? 'مدرس' : 'مدرسين'}
            </span>
          )}
        </div>

        {loadingSpaces ? (
          <p className="text-sm text-slate-500 py-8 text-center">جارٍ تحميل مساحات المعلمين...</p>
        ) : spaces.length === 0 ? (
          <div className="bg-white rounded-2xl border border-dashed border-slate-300 p-10 text-center text-sm text-slate-500">
            {selectedSubject
              ? `لا يوجد مدرسون مسجلون في مادة ${selectedSubject} حاليًا.`
              : 'لا توجد مساحات مطابقة للبحث الحالي.'}
          </div>
        ) : (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-5">
            {spaces.map((sp) => (
              <Link
                key={sp.teacherSpaceId}
                to={`/student/spaces/${sp.teacherSpaceId}`}
                state={{ space: sp }}
                className="group bg-white rounded-2xl border border-slate-200 overflow-hidden shadow-sm hover:shadow-md hover:border-blue-300 transition-all flex flex-col"
              >
                {/* Square image area */}
                <div className="aspect-square w-full bg-gradient-to-bl from-blue-600 to-teal-500 relative overflow-hidden flex items-center justify-center">
                  {sp.hasTeacherImage ? (
                    <img
                      src={`${API_BASE_URL}/api/teacher-spaces/${sp.teacherSpaceId}/image`}
                      alt={sp.teacherName}
                      className="h-full w-full object-cover group-hover:scale-105 transition-transform duration-300"
                    />
                  ) : (
                    <div className="flex flex-col items-center justify-center text-white/90 gap-2 p-4 text-center">
                      <div className="h-20 w-20 rounded-full bg-white/15 border border-white/30 flex items-center justify-center">
                        <GraduationCap className="h-10 w-10" />
                      </div>
                      <span className="text-xs font-bold opacity-85">مساحة تعليمية</span>
                    </div>
                  )}
                  {sp.subjectName && (
                    <span className="absolute top-3 right-3 px-2.5 py-1 rounded-full bg-white/90 text-blue-700 text-[11px] font-extrabold shadow-sm">
                      {sp.subjectName}
                    </span>
                  )}
                </div>

                {/* Card footer */}
                <div className="p-4 flex flex-col gap-1.5 flex-1 justify-between">
                  <div>
                    <h3 className="font-extrabold text-slate-900 truncate group-hover:text-blue-600 transition-colors">
                      {sp.name}
                    </h3>
                    <p className="text-xs font-semibold text-slate-500 truncate mt-0.5">
                      المدرس: {sp.teacherName}
                    </p>
                  </div>
                  <div className="pt-2 flex items-center justify-between text-xs font-bold text-blue-600">
                    <span>دخول للمساحة</span>
                    <ArrowLeft className="h-3.5 w-3.5 group-hover:-translate-x-0.5 transition-transform" />
                  </div>
                  <p className="text-xs text-slate-500 line-clamp-2">
                    {sp.description || 'لم يضف المدرس وصفًا لمساحته بعد.'}
                  </p>
                  <div className="flex items-center gap-1 text-amber-500">
                    {[1, 2, 3, 4, 5].map((star) => (
                      <Star
                        key={star}
                        className={`h-3.5 w-3.5 ${
                          star <= Math.round(sp.averageRating) ? 'fill-current' : ''
                        }`}
                      />
                    ))}
                    <span className="mr-1 text-xs text-slate-600">
                      {sp.ratingCount
                        ? `${sp.averageRating.toFixed(1)} (${sp.ratingCount})`
                        : 'لا توجد تقييمات بعد'}
                    </span>
                  </div>
                </div>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
