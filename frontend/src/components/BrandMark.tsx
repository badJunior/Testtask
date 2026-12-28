interface BrandMarkProps {
  className?: string;
}

export function BrandMark({ className = 'h-10 w-10' }: BrandMarkProps) {
  return (
    <svg viewBox="0 0 44 44" className={className} aria-hidden="true">
      <rect width="44" height="44" rx="13" fill="#1B1A17" />
      <path
        d="M11 14.5h22M11 21.5h14M11 28.5h16"
        fill="none"
        stroke="#F2EEE4"
        strokeWidth="3"
        strokeLinecap="round"
      />
      <circle cx="31.5" cy="28.5" r="4.5" fill="#D8F26B" />
    </svg>
  );
}
