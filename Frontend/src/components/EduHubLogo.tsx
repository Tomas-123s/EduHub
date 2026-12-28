interface EduHubLogoProps {
  size?: 'sm' | 'md' | 'lg';
  showText?: boolean;
  subtitle?: string;
  light?: boolean;
}

const sizeClasses = {
  sm: 'h-9 w-9',
  md: 'h-11 w-11',
  lg: 'h-14 w-14',
};

export function EduHubLogo({
  size = 'md',
  showText = true,
  subtitle,
  light = false,
}: EduHubLogoProps) {
  return (
    <div className="flex items-center gap-3 select-none">
      <img
        src="/eduhub-logo.svg"
        alt="شعار EduHub"
        className={`${sizeClasses[size]} rounded-xl shadow-sm shrink-0`}
      />
      {showText && (
        <div className="flex flex-col leading-tight">
          <span
            className={`font-extrabold tracking-tight ${
              size === 'lg' ? 'text-2xl' : size === 'md' ? 'text-xl' : 'text-lg'
            } ${light ? 'text-white' : 'text-slate-900'}`}
          >
            Edu<span className={light ? 'text-teal-200' : 'text-blue-600'}>Hub</span>
          </span>
          {subtitle && (
            <span
              className={`text-xs font-medium ${
                light ? 'text-blue-100' : 'text-slate-500'
              }`}
            >
              {subtitle}
            </span>
          )}
        </div>
      )}
    </div>
  );
}
