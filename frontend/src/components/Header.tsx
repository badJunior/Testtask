import { History } from 'lucide-react';
import { BrandMark } from './BrandMark';

interface HeaderProps {
  hasHistory: boolean;
}

export function Header({ hasHistory }: HeaderProps) {
  return (
    <header className="sticky top-0 z-40 border-b border-ink/5 bg-paper/80 backdrop-blur-xl">
      <div className="mx-auto flex h-[74px] max-w-[1380px] items-center justify-between px-5 sm:px-8 lg:px-12">
        <a
          href="#top"
          className="group inline-flex items-center gap-3 rounded-xl focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-ink"
          aria-label="Итоги — на главную"
        >
          <BrandMark className="h-10 w-10 transition-transform duration-300 group-hover:-rotate-3" />
          <span className="flex items-baseline gap-2.5">
            <span className="font-display text-[1.7rem] font-semibold leading-none tracking-[-0.03em] text-ink">
              итоги
            </span>
            <span className="hidden rounded-full border border-ink/10 bg-surface/70 px-2.5 py-1 text-[10px] font-semibold uppercase tracking-[0.14em] text-ink-soft sm:inline-block">
              AI-конспект
            </span>
          </span>
        </a>

        <nav className="flex items-center gap-2" aria-label="Основная навигация">
          <span className="mr-2 hidden items-center gap-2 text-[13px] text-ink-soft md:inline-flex">
            <span className="h-1.5 w-1.5 rounded-full bg-moss" aria-hidden="true" />
            Без регистрации
          </span>
          {hasHistory && (
            <a
              href="#history"
              className="inline-flex h-10 items-center gap-2 rounded-full border border-ink/10 bg-surface/70 px-4 text-sm font-medium text-ink transition hover:border-ink/25 hover:bg-surface focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ink"
            >
              <History size={16} strokeWidth={1.8} aria-hidden="true" />
              История
            </a>
          )}
        </nav>
      </div>
    </header>
  );
}
