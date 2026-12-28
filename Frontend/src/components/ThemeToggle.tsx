import { Moon, Sun } from 'lucide-react';
import { useTheme } from '../context/ThemeContext';

export function ThemeToggle() {
  const { isDark, toggleTheme } = useTheme();

  return (
    <button
      type="button"
      onClick={toggleTheme}
      title={isDark ? 'التبديل للوضع الفاتح' : 'التبديل للوضع الليلي'}
      aria-label={isDark ? 'التبديل للوضع الفاتح' : 'التبديل للوضع الليلي'}
      className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-slate-200 bg-white text-slate-700 hover:bg-slate-100 text-xs font-bold transition-colors cursor-pointer shrink-0"
    >
      {isDark ? (
        <>
          <Sun className="h-4 w-4 text-amber-400" />
          <span className="hidden sm:inline">فاتح</span>
        </>
      ) : (
        <>
          <Moon className="h-4 w-4 text-blue-600" />
          <span className="hidden sm:inline">ليلي</span>
        </>
      )}
    </button>
  );
}
