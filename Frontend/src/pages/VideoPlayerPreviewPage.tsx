import { useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  BookOpen,
  Check,
  ChevronDown,
  CircleHelp,
  Clock3,
  GraduationCap,
  ListVideo,
  Maximize,
  Pause,
  Play,
  RotateCcw,
  Settings2,
  ShieldCheck,
  SkipBack,
  SkipForward,
  Volume2,
} from 'lucide-react';

const lessons = [
  { id: 1, chapter: 'الوحدة الأولى · الأعداد', title: 'القيمة المكانية للأعداد الكبيرة', duration: '24:15', complete: true },
  { id: 2, chapter: 'الوحدة الأولى · الأعداد', title: 'تقريب الأعداد لأقرب قيمة', duration: '18:40', complete: false },
  { id: 3, chapter: 'الوحدة الأولى · الأعداد', title: 'مقارنة الأعداد وترتيبها', duration: '21:08', complete: false },
  { id: 4, chapter: 'الوحدة الثانية · العمليات', title: 'جمع وطرح الأعداد الكبيرة', duration: '26:32', complete: false },
  { id: 5, chapter: 'الوحدة الثانية · العمليات', title: 'حل مسائل كلامية', duration: '19:51', complete: false },
];

export function VideoPlayerPreviewPage() {
  const [selectedId, setSelectedId] = useState(2);
  const [remainingByVideo, setRemainingByVideo] = useState<Record<number, number>>({});
  const [started, setStarted] = useState(false);
  const [notice, setNotice] = useState('');
  const selected = lessons.find((lesson) => lesson.id === selectedId) ?? lessons[0];
  const remaining = remainingByVideo[selectedId] ?? 3;

  function startPreview() {
    if (remaining < 1) {
      setNotice('استخدمت مرات المشاهدة الثلاث لهذا الفيديو.');
      return;
    }

    setRemainingByVideo((current) => ({ ...current, [selectedId]: remaining - 1 }));
    setStarted(true);
    setNotice(`بدأت المعاينة. متبقي لك ${remaining - 1} من 3 مرات لهذا الفيديو.`);
  }

  function selectLesson(id: number) {
    setSelectedId(id);
    setStarted(false);
    setNotice('');
  }

  return (
    <main className="min-h-screen bg-[#f3f6fb] text-slate-950" dir="rtl">
      <header className="border-b border-slate-200/80 bg-white">
        <div className="mx-auto flex h-[76px] max-w-[1500px] items-center justify-between gap-4 px-4 sm:px-7">
          <div className="flex min-w-0 items-center gap-3">
            <Link to="/" className="grid h-11 w-11 shrink-0 place-items-center rounded-2xl bg-blue-600 text-white shadow-sm shadow-blue-600/20" aria-label="EduHub">
              <GraduationCap className="h-6 w-6" />
            </Link>
            <div className="min-w-0">
              <div className="truncate text-lg font-black tracking-tight">EduHub</div>
              <div className="text-[11px] text-slate-500">مساحة التعلّم</div>
            </div>
            <span className="mr-3 hidden h-8 w-px bg-slate-200 sm:block" />
            <div className="hidden min-w-0 sm:block">
              <div className="text-xs text-slate-500">الرياضيات <span className="px-1 text-slate-300">/</span> الصف الرابع الابتدائي</div>
              <div className="mt-0.5 truncate text-sm font-bold">الفصل الدراسي الأول</div>
            </div>
          </div>
          <Link to="/" className="inline-flex shrink-0 items-center gap-2 rounded-xl px-3 py-2 text-xs font-bold text-slate-600 hover:bg-slate-100 hover:text-blue-700">
            <ArrowRight className="h-4 w-4" />
            <span className="hidden sm:inline">العودة للموقع</span>
          </Link>
        </div>
      </header>

      <div className="mx-auto max-w-[1500px] px-4 pb-10 pt-5 sm:px-7 sm:pt-7">
        <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
          <div>
            <div className="mb-1 flex items-center gap-2 text-xs font-semibold text-slate-500">
              <span>كورساتي</span><span className="text-slate-300">/</span><span>الرياضيات</span><span className="text-slate-300">/</span><span className="text-blue-700">مشاهدة الدرس</span>
            </div>
            <h1 className="text-xl font-black tracking-tight sm:text-2xl">كمّل تعلّمك على راحتك</h1>
          </div>
          <div className="inline-flex items-center gap-2 rounded-full border border-amber-200 bg-amber-50 px-3 py-1.5 text-[11px] font-bold text-amber-800">
            <CircleHelp className="h-3.5 w-3.5" />
            معاينة شكل الصفحة · الفيديو غير متصل حاليًا
          </div>
        </div>

        <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_355px]">
          <section className="min-w-0 space-y-4">
            <div className="overflow-hidden rounded-[22px] bg-[#081426] shadow-[0_18px_50px_-30px_rgba(15,23,42,.55)]">
              <div className="relative aspect-video min-h-[240px] overflow-hidden bg-[radial-gradient(ellipse_at_50%_48%,#17365b_0%,#10213b_40%,#081426_78%)] sm:min-h-[360px]">
                <div className="absolute inset-0 opacity-[0.09]" style={{ backgroundImage: 'linear-gradient(rgba(255,255,255,.4) 1px, transparent 1px), linear-gradient(90deg, rgba(255,255,255,.4) 1px, transparent 1px)', backgroundSize: '42px 42px' }} />
                <div className="absolute -left-16 top-8 h-56 w-56 rounded-full border border-cyan-200/10" />
                <div className="absolute -left-7 top-20 h-40 w-40 rounded-full border border-cyan-200/10" />
                <div className="absolute inset-0 flex flex-col items-center justify-center px-6 text-center">
                  <div className="mb-5 grid h-20 w-20 place-items-center rounded-[26px] border border-white/15 bg-white/[0.07] text-cyan-100 shadow-[0_0_70px_rgba(34,211,238,.12)] sm:h-24 sm:w-24">
                    <BookOpen className="h-10 w-10 stroke-[1.4] sm:h-12 sm:w-12" />
                  </div>
                  <div className="mb-2 text-[10px] font-bold tracking-[.18em] text-cyan-200/75">الرياضيات · الصف الرابع</div>
                  <div className="max-w-lg text-xl font-black text-white sm:text-3xl">{selected.title}</div>
                  <div className="mt-2 text-xs text-slate-300">شرح تفاعلي خطوة بخطوة مع أمثلة محلولة</div>
                  <button
                    type="button"
                    onClick={startPreview}
                    aria-label={started ? 'إعادة تشغيل المعاينة' : 'بدء معاينة تشغيل الفيديو'}
                    className="mt-7 grid h-[58px] w-[58px] place-items-center rounded-full bg-blue-500 text-white shadow-[0_8px_28px_rgba(59,130,246,.45)] transition hover:scale-105 hover:bg-blue-400 focus-visible:outline focus-visible:outline-4 focus-visible:outline-offset-4 focus-visible:outline-blue-300"
                  >
                    {started ? <RotateCcw className="h-5 w-5" /> : <Play className="mr-[-3px] h-6 w-6 fill-current" />}
                  </button>
                  <span className="mt-2 text-[11px] font-semibold text-white/80">{started ? 'إعادة بدء المعاينة' : 'ابدأ المشاهدة'}</span>
                </div>
                <div className="absolute bottom-3 right-4 rounded-md border border-white/10 bg-black/35 px-2 py-1 text-[10px] text-white/70 backdrop-blur-sm">مكان الفيديو بعد ربط Bunny</div>
              </div>

              <div className="px-4 pb-3 pt-2.5 text-white sm:px-5">
                <div className="mb-2 h-1 overflow-hidden rounded-full bg-white/15">
                  <div className={`h-full rounded-full bg-cyan-400 transition-all duration-500 ${started ? 'w-[18%]' : 'w-0'}`} />
                </div>
                <div className="flex items-center justify-between gap-3 text-[11px] text-slate-300">
                  <div className="flex items-center gap-3 sm:gap-4">
                    <button type="button" onClick={startPreview} className="text-white hover:text-cyan-200" aria-label="تشغيل"><Play className="h-4 w-4 fill-current" /></button>
                    <button type="button" className="hidden text-white/80 hover:text-white sm:block" aria-label="ارجع 10 ثوان"><SkipBack className="h-4 w-4" /></button>
                    <button type="button" className="hidden text-white/80 hover:text-white sm:block" aria-label="تقدم 10 ثوان"><SkipForward className="h-4 w-4" /></button>
                    <span className="font-medium tabular-nums">{started ? '04:18' : '00:00'} <span className="text-white/35">/</span> {selected.duration}</span>
                  </div>
                  <div className="flex items-center gap-3 sm:gap-4">
                    <Volume2 className="h-4 w-4" />
                    <button type="button" className="hidden items-center gap-1 sm:inline-flex"><Settings2 className="h-4 w-4" /><span>عادي</span></button>
                    <Maximize className="h-4 w-4" />
                  </div>
                </div>
              </div>
            </div>

            <div className="rounded-2xl border border-slate-200 bg-white p-4 sm:p-5">
              <div className="flex flex-wrap items-start justify-between gap-4">
                <div className="min-w-0">
                  <div className="mb-1.5 flex items-center gap-2 text-[11px] font-bold text-blue-700">
                    <span className="rounded-md bg-blue-50 px-2 py-1">الوحدة الأولى</span>
                    <span className="text-slate-300">·</span>
                    <span>الدرس ٢ من ١٢</span>
                  </div>
                  <h2 className="text-lg font-black text-slate-950 sm:text-xl">{selected.title}</h2>
                  <p className="mt-1.5 max-w-2xl text-xs leading-6 text-slate-500 sm:text-sm">هنتعرف مع بعض على طرق فهم القيمة المكانية، ونحل أمثلة بسيطة تخليك تميّز قيمة كل رقم بسهولة.</p>
                </div>
                <div className="flex shrink-0 items-center gap-2 rounded-xl bg-slate-50 px-3 py-2 text-[11px] font-semibold text-slate-500">
                  <Clock3 className="h-3.5 w-3.5" />
                  <span>{selected.duration}</span>
                </div>
              </div>
              <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 pt-4">
                <div className="flex items-center gap-2.5">
                  <div className="grid h-9 w-9 place-items-center rounded-full bg-blue-100 text-sm font-black text-blue-800">أ</div>
                  <div><div className="text-xs font-extrabold">أ. أحمد للرياضيات</div><div className="mt-0.5 text-[10px] text-slate-500">مدرس الرياضيات</div></div>
                </div>
                <div className="flex items-center gap-2 rounded-lg bg-emerald-50 px-2.5 py-1.5 text-[10px] font-bold text-emerald-700">
                  <ShieldCheck className="h-3.5 w-3.5" />
                  <span>مشاهدة محمية</span>
                </div>
              </div>
            </div>

            <div className={`flex items-start gap-3 rounded-xl border px-4 py-3 text-xs leading-5 transition-colors ${notice.includes('استخدمت') ? 'border-rose-200 bg-rose-50 text-rose-800' : 'border-blue-100 bg-blue-50/70 text-blue-900'}`}>
              <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0" />
              <div>
                <div className="font-extrabold">المشاهدة متاحة ٣ مرات لكل فيديو</div>
                <div className="mt-0.5">المتبقي لهذا الفيديو: <strong>{remaining} من 3</strong>. يبدأ العد عند الضغط على تشغيل. {notice}</div>
              </div>
            </div>
          </section>

          <aside className="overflow-hidden rounded-2xl border border-slate-200 bg-white xl:sticky xl:top-5">
            <div className="border-b border-slate-100 p-4 sm:p-5">
              <div className="flex items-start justify-between gap-3">
                <div>
                  <div className="mb-1 text-[10px] font-bold text-blue-700">كورس الرياضيات</div>
                  <h2 className="text-base font-black">الصف الرابع الابتدائي</h2>
                  <div className="mt-1.5 flex items-center gap-2 text-[10px] text-slate-500"><span>الفصل الدراسي الأول</span><span className="h-1 w-1 rounded-full bg-slate-300" /><span>١٢ درس</span></div>
                </div>
                <div className="grid h-10 w-10 shrink-0 place-items-center rounded-xl bg-blue-50 text-blue-700"><ListVideo className="h-5 w-5" /></div>
              </div>
              <div className="mt-4 flex items-center justify-between text-[10px] font-bold text-slate-500"><span>تقدّمك في الكورس</span><span className="text-blue-700">١ من ١٢ درس</span></div>
              <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-slate-100"><div className="h-full w-[12%] rounded-full bg-blue-600" /></div>
            </div>

            <div className="flex items-center justify-between px-4 pb-2 pt-4 sm:px-5">
              <div className="text-xs font-extrabold">محتوى الكورس</div>
              <button type="button" className="inline-flex items-center gap-1 text-[10px] font-bold text-slate-500">كل الدروس <ChevronDown className="h-3.5 w-3.5" /></button>
            </div>
            <div className="max-h-[430px] overflow-y-auto px-2 pb-3 sm:px-3">
              {['الوحدة الأولى · الأعداد', 'الوحدة الثانية · العمليات'].map((chapter, chapterIndex) => (
                <div key={chapter} className="mt-2">
                  <div className="flex items-center justify-between px-2 py-2 text-[10px] font-extrabold text-slate-500">
                    <span>{chapter}</span><span>{chapterIndex === 0 ? '٣ دروس' : '٢ درس'}</span>
                  </div>
                  <div className="space-y-1">
                    {lessons.filter((lesson) => lesson.chapter === chapter).map((lesson, index) => {
                      const active = lesson.id === selectedId;
                      return (
                        <button
                          key={lesson.id}
                          type="button"
                          onClick={() => selectLesson(lesson.id)}
                          className={`group flex w-full items-center gap-3 rounded-xl px-2.5 py-2.5 text-right transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-blue-500 ${active ? 'bg-blue-50 ring-1 ring-inset ring-blue-100' : 'hover:bg-slate-50'}`}
                        >
                          <span className={`grid h-8 w-8 shrink-0 place-items-center rounded-lg ${active ? 'bg-blue-600 text-white' : lesson.complete ? 'bg-emerald-50 text-emerald-600' : 'bg-slate-100 text-slate-500'}`}>
                            {active ? <Play className="mr-[-2px] h-3.5 w-3.5 fill-current" /> : lesson.complete ? <Check className="h-4 w-4" /> : <span className="text-[10px] font-black">{chapterIndex === 0 ? index + 1 : index + 4}</span>}
                          </span>
                          <span className="min-w-0 flex-1">
                            <span className={`block truncate text-[11px] font-bold ${active ? 'text-blue-900' : 'text-slate-700'}`}>{lesson.title}</span>
                            <span className="mt-1 flex items-center gap-1 text-[9px] text-slate-400"><Clock3 className="h-3 w-3" />{lesson.duration}</span>
                          </span>
                          <span className="text-slate-300 group-hover:text-slate-500"><Play className="h-3 w-3" /></span>
                        </button>
                      );
                    })}
                  </div>
                </div>
              ))}
            </div>
            <div className="border-t border-slate-100 p-3 sm:p-4">
              <button type="button" className="flex w-full items-center justify-center gap-2 rounded-xl border border-slate-200 px-3 py-2.5 text-[11px] font-bold text-slate-600 hover:border-blue-200 hover:bg-blue-50 hover:text-blue-700">
                <Pause className="h-3.5 w-3.5" />
                <span>إيقاف التقدّم التلقائي</span>
              </button>
            </div>
          </aside>
        </div>

        <footer className="mt-6 flex flex-wrap items-center justify-center gap-x-2 gap-y-1 text-[10px] text-slate-400">
          <span>تصميم معاينة لواجهة مشاهدة الدروس</span><span className="text-slate-300">·</span><span>عداد المشاهدات هنا تجريبي ومحلي</span>
        </footer>
      </div>
    </main>
  );
}
