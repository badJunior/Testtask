import { ArrowUpRight } from 'lucide-react';
import { formatDate, formatTaskCount } from '../lib/format';
import type { MeetingBriefListItem } from '../types';

interface HistorySectionProps {
  items: MeetingBriefListItem[];
  activeId: string | null;
  disabled: boolean;
  onOpen: (id: string) => void;
}

export function HistorySection({ items, activeId, disabled, onOpen }: HistorySectionProps) {
  if (items.length === 0) {
    return null;
  }

  return (
    <section id="history" aria-labelledby="history-title" className="mt-14 scroll-mt-24 sm:mt-20">
      <div className="mb-5 flex flex-wrap items-end justify-between gap-3">
        <div>
          <p className="eyebrow">
            <span className="h-1.5 w-1.5 rounded-full bg-moss" aria-hidden="true" />
            Архив
          </p>
          <h2
            id="history-title"
            className="mt-2 font-display text-[1.8rem] font-medium tracking-[-0.025em] text-ink sm:text-[2.15rem]"
          >
            Недавние встречи
          </h2>
        </div>
        <p className="hidden max-w-[18rem] text-right text-sm leading-relaxed text-ink-muted sm:block">
          Нажмите на карточку, чтобы вернуться к сохранённым итогам.
        </p>
      </div>

      <div className="grid gap-3.5 sm:grid-cols-2 lg:grid-cols-3">
        {items.map((item, index) => {
          const isActive = item.id === activeId;

          return (
            <button
              key={item.id}
              type="button"
              onClick={() => onOpen(item.id)}
              disabled={disabled}
              aria-current={isActive ? 'true' : undefined}
              style={{ animationDelay: `${Math.min(index, 5) * 45}ms` }}
              className={`group flex animate-rise flex-col rounded-[24px] border p-5 text-left transition duration-200 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ink disabled:cursor-wait disabled:opacity-70 ${
                isActive
                  ? 'border-ink bg-ink text-paper shadow-lift'
                  : 'border-ink/10 bg-surface text-ink hover:-translate-y-1 hover:border-ink/20 hover:shadow-lift'
              }`}
            >
              <div className="flex items-center justify-between gap-3 text-xs">
                <span className={isActive ? 'text-paper/55' : 'text-ink-muted'}>{formatDate(item.createdAt)}</span>
                <span
                  className={`rounded-full px-2.5 py-1 font-medium ${
                    isActive ? 'bg-lime text-ink' : 'bg-paper text-ink-soft'
                  }`}
                >
                  {formatTaskCount(item.taskCount)}
                </span>
              </div>

              <h3 className="mt-3.5 line-clamp-2 font-display text-[1.25rem] font-medium leading-snug tracking-[-0.015em]">
                {item.title}
              </h3>
              <p
                className={`mt-2 line-clamp-2 text-sm leading-relaxed ${
                  isActive ? 'text-paper/65' : 'text-ink-soft'
                }`}
              >
                {item.summaryPreview}
              </p>

              <span
                className={`mt-5 inline-flex items-center gap-1.5 text-xs font-semibold ${
                  isActive ? 'text-lime' : 'text-ink'
                }`}
              >
                Открыть итоги
                <ArrowUpRight
                  size={15}
                  strokeWidth={2}
                  className="transition-transform duration-200 group-hover:translate-x-0.5 group-hover:-translate-y-0.5"
                  aria-hidden="true"
                />
              </span>
            </button>
          );
        })}
      </div>
    </section>
  );
}
