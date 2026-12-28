import { useEffect, useRef, useState } from 'react';
import {
  CalendarClock,
  Check,
  Clock3,
  Copy,
  ListChecks,
  LoaderCircle,
  RotateCw,
  Sparkles,
  TriangleAlert,
  UserRound,
} from 'lucide-react';
import type { LoadingKind } from '../hooks/useMeetingBrief';
import { formatBriefAsText, formatDate, formatDuration, splitSummary } from '../lib/format';
import type { MeetingBrief, SubmitError } from '../types';

interface ResultPanelProps {
  brief: MeetingBrief | null;
  loadingKind: LoadingKind;
  error: SubmitError | null;
  onRetry: () => void;
}

export function ResultPanel({ brief, loadingKind, error, onRetry }: ResultPanelProps) {
  return (
    <section
      aria-labelledby="result-title"
      aria-live="polite"
      className="relative flex min-h-[560px] animate-rise-late flex-col overflow-hidden rounded-[30px] border border-ink/10 bg-surface shadow-panel"
    >
      {loadingKind ? (
        <LoadingState key={loadingKind} mode={loadingKind} />
      ) : error ? (
        <ErrorState error={error} onRetry={onRetry} />
      ) : brief ? (
        <ResultState brief={brief} />
      ) : (
        <EmptyState />
      )}
    </section>
  );
}

function PanelHeader({ note }: { note?: string }) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <p className="eyebrow">
        <span className="h-1.5 w-1.5 rounded-full bg-coral" aria-hidden="true" />
        Шаг 2 · Результат
      </p>
      {note && <span className="text-xs text-ink-muted">{note}</span>}
    </div>
  );
}

function EmptyState() {
  return (
    <div className="flex flex-1 flex-col p-6 sm:p-8 lg:p-10">
      <PanelHeader />
      <h2
        id="result-title"
        className="mt-3 font-display text-[1.85rem] font-medium leading-tight tracking-[-0.025em] text-ink sm:text-[2.15rem]"
      >
        Итоги встречи
      </h2>

      <div className="flex flex-1 flex-col justify-center py-7 sm:py-9">
        <EmptyIllustration />
        <p className="mt-7 max-w-[30rem] font-display text-[1.65rem] font-medium leading-[1.22] tracking-[-0.02em] text-ink sm:text-[2rem]">
          Здесь появится{' '}
          <span className="relative inline-block whitespace-nowrap">
            <span className="relative z-10">суть разговора</span>
            <span
              aria-hidden="true"
              className="absolute inset-x-[-4px] bottom-[3px] z-0 h-[38%] -rotate-1 rounded-[4px] bg-lime/85"
            />
          </span>
          .
        </p>
        <p className="mt-4 max-w-[28rem] text-[15px] leading-relaxed text-ink-soft">
          Короткое резюме и задачи, о которых договорились. Без домыслов: ответственные и сроки —
          только если их действительно назвали.
        </p>

        <div className="mt-8 grid gap-2.5 sm:grid-cols-2">
          <div className="rounded-[20px] border border-line bg-paper/55 p-4">
            <div className="flex items-center gap-2.5 text-sm font-semibold text-ink">
              <span className="section-number">01</span>
              Резюме встречи
            </div>
            <p className="mt-2.5 pl-[2.4rem] text-[13px] leading-relaxed text-ink-muted">
              Главное из разговора в нескольких предложениях.
            </p>
          </div>
          <div className="rounded-[20px] border border-line bg-paper/55 p-4">
            <div className="flex items-center gap-2.5 text-sm font-semibold text-ink">
              <span className="section-number section-number-light">02</span>
              Задачи
            </div>
            <p className="mt-2.5 pl-[2.4rem] text-[13px] leading-relaxed text-ink-muted">
              Кто что делает и какие сроки прозвучали.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}

function EmptyIllustration() {
  return (
    <svg
      viewBox="0 0 360 156"
      className="h-auto w-full max-w-[345px]"
      aria-hidden="true"
      fill="none"
    >
      <rect x="6" y="27" width="118" height="104" rx="18" fill="#FBF8F1" stroke="#DCD4C4" strokeWidth="1.5" />
      <path d="M26 52h54M26 67h78M26 82h46M26 97h68M26 112h34" stroke="#B8AF9E" strokeWidth="5" strokeLinecap="round" />
      <path d="M133 80h41" stroke="#1B1A17" strokeWidth="2.5" strokeLinecap="round" strokeDasharray="1 8" />
      <path d="M166 69l12 11-12 11" stroke="#1B1A17" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" />
      <g transform="rotate(2 270 80)">
        <rect x="193" y="20" width="156" height="118" rx="20" fill="#FFFDF8" stroke="#1B1A17" strokeOpacity="0.14" strokeWidth="1.5" />
        <rect x="211" y="38" width="58" height="18" rx="9" fill="#D8F26B" />
        <path d="M221 47h38" stroke="#1B1A17" strokeWidth="2.5" strokeLinecap="round" />
        <path d="M211 72h108M211 87h82" stroke="#1B1A17" strokeOpacity="0.72" strokeWidth="4" strokeLinecap="round" />
        <circle cx="220" cy="112" r="7.5" fill="#2F5B4E" />
        <path d="M216.5 112l2.4 2.4 4.6-5" stroke="#FFFDF8" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" />
        <path d="M235 112h64" stroke="#1B1A17" strokeOpacity="0.28" strokeWidth="4" strokeLinecap="round" />
      </g>
      <path d="M321 12l3.4 8.3 8.3 3.4-8.3 3.4-3.4 8.3-3.4-8.3-8.3-3.4 8.3-3.4L321 12Z" fill="#E2603F" />
      <circle cx="173" cy="29" r="4" fill="#D8F26B" />
      <circle cx="25" cy="18" r="3" fill="#1B1A17" fillOpacity="0.18" />
    </svg>
  );
}

function LoadingState({ mode }: { mode: Exclude<LoadingKind, null> }) {
  const [seconds, setSeconds] = useState(0);
  const isProcessing = mode === 'process';

  useEffect(() => {
    const timer = window.setInterval(() => setSeconds((value) => value + 1), 1000);
    return () => window.clearInterval(timer);
  }, []);

  return (
    <div className="flex flex-1 flex-col p-6 sm:p-8 lg:p-10" role="status" aria-live="polite">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="eyebrow">
          <span className="h-1.5 w-1.5 rounded-full bg-coral" aria-hidden="true" />
          Шаг 2 · Результат
        </p>
        <span className="inline-flex items-center gap-2 rounded-full bg-lime/55 px-3 py-1.5 text-xs font-semibold text-ink">
          <LoaderCircle size={14} className="animate-spin" aria-hidden="true" />
          {isProcessing ? 'Модель читает встречу' : 'Загружаем из истории'}
        </span>
      </div>

      <h2
        id="result-title"
        className="mt-4 font-display text-[1.85rem] font-medium leading-tight tracking-[-0.025em] text-ink sm:text-[2.15rem]"
      >
        {isProcessing ? 'Собираем итоги…' : 'Открываем встречу…'}
      </h2>
      <p className="mt-3 max-w-[29rem] text-[15px] leading-relaxed text-ink-soft">
        {isProcessing
          ? 'Выделяем главное из разговора, проверяем задачи и смотрим, какие сроки действительно прозвучали.'
          : 'Достаём резюме и список задач из сохранённой встречи.'}
      </p>

      <div className="mt-8 flex-1" aria-hidden="true">
        <div className="rounded-[22px] border border-line bg-paper/45 p-5">
          <div className="flex items-center gap-2.5">
            <div className="skeleton-line h-6 w-6" />
            <div className="skeleton-line h-2.5 w-28" />
          </div>
          <div className="mt-5 space-y-3">
            <div className="skeleton-line h-3.5 w-[94%]" />
            <div className="skeleton-line h-3.5 w-[86%]" />
            <div className="skeleton-line h-3.5 w-[62%]" />
          </div>
        </div>

        <div className="mt-6 flex items-center gap-2.5">
          <div className="skeleton-line h-7 w-7" />
          <div className="skeleton-line h-2.5 w-24" />
        </div>

        <div className="mt-4 space-y-2.5">
          {[0, 1].map((row) => (
            <div key={row} className="flex items-center gap-3.5 rounded-[20px] border border-line/80 bg-paper/40 p-4">
              <div className="skeleton-line h-7 w-7 shrink-0" />
              <div className="flex-1 space-y-2.5">
                <div className="skeleton-line h-3 w-[72%]" />
                <div className="skeleton-line h-5 w-32" />
              </div>
            </div>
          ))}
        </div>
      </div>

      <p className="mt-8 flex items-center gap-2 border-t border-dashed border-line pt-5 text-xs text-ink-muted">
        <Clock3 size={14} aria-hidden="true" />
        Обычно это занимает 5–15 секунд
        {seconds > 0 && <span className="tabular-nums">· прошло {seconds} с</span>}
      </p>
    </div>
  );
}

function ErrorState({ error, onRetry }: { error: SubmitError; onRetry: () => void }) {
  const isProcessError = error.context.kind === 'process';

  return (
    <div className="flex flex-1 flex-col p-6 sm:p-8 lg:p-10" role="alert">
      <PanelHeader />

      <div className="flex flex-1 flex-col items-start justify-center py-9">
        <span className="flex h-16 w-16 items-center justify-center rounded-[22px] bg-coral-soft text-coral">
          <TriangleAlert size={28} strokeWidth={1.8} aria-hidden="true" />
        </span>
        <p className="mt-6 text-[11px] font-semibold uppercase tracking-[0.18em] text-coral">
          Не получилось
        </p>
        <h2
          id="result-title"
          className="mt-2 font-display text-[1.85rem] font-medium leading-tight tracking-[-0.025em] text-ink sm:text-[2.15rem]"
        >
          Итоги пока не собраны
        </h2>
        <p className="mt-4 max-w-[31rem] text-[15px] leading-relaxed text-ink-soft">{error.message}</p>

        <div className="mt-7 flex flex-wrap items-center gap-x-4 gap-y-3">
          <button
            type="button"
            onClick={onRetry}
            className="inline-flex h-12 items-center justify-center gap-2.5 rounded-2xl bg-ink px-5 text-sm font-semibold text-paper transition hover:bg-[#2c2a25] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ink active:scale-[0.985]"
          >
            <RotateCw size={16} strokeWidth={2} aria-hidden="true" />
            Попробовать снова
          </button>
          <span className="max-w-[16rem] text-[13px] leading-snug text-ink-muted">
            {isProcessError
              ? 'Текст расшифровки остался в поле слева.'
              : 'Встречу можно открыть из истории ещё раз.'}
          </span>
        </div>
      </div>
    </div>
  );
}

type CopyState = 'idle' | 'copied' | 'failed';

async function copyTextToClipboard(text: string): Promise<void> {
  if (navigator.clipboard?.writeText) {
    await navigator.clipboard.writeText(text);
    return;
  }

  const helper = document.createElement('textarea');
  helper.value = text;
  helper.setAttribute('readonly', '');
  helper.style.position = 'fixed';
  helper.style.opacity = '0';
  document.body.appendChild(helper);
  helper.select();

  const copied = document.execCommand('copy');
  document.body.removeChild(helper);

  if (!copied) {
    throw new Error('Clipboard is unavailable');
  }
}

function ResultState({ brief }: { brief: MeetingBrief }) {
  const [copyState, setCopyState] = useState<CopyState>('idle');
  const resetTimer = useRef<number | null>(null);
  const paragraphs = splitSummary(brief.summary);

  useEffect(() => {
    setCopyState('idle');
  }, [brief.id]);

  useEffect(() => {
    return () => {
      if (resetTimer.current !== null) {
        window.clearTimeout(resetTimer.current);
      }
    };
  }, []);

  const handleCopy = async () => {
    try {
      await copyTextToClipboard(formatBriefAsText(brief));
      setCopyState('copied');
    } catch {
      setCopyState('failed');
    }

    if (resetTimer.current !== null) {
      window.clearTimeout(resetTimer.current);
    }
    resetTimer.current = window.setTimeout(() => setCopyState('idle'), 2200);
  };

  const copyLabel = copyState === 'copied' ? 'Скопировано' : copyState === 'failed' ? 'Не удалось' : 'Скопировать';

  return (
    <div className="flex flex-1 animate-fade flex-col">
      <div className="flex flex-wrap items-start justify-between gap-4 px-6 pt-6 sm:px-8 sm:pt-8 lg:px-10 lg:pt-9">
        <div>
          <PanelHeader />
          <h2
            id="result-title"
            className="mt-3 font-display text-[1.85rem] font-medium leading-tight tracking-[-0.025em] text-ink sm:text-[2.15rem]"
          >
            Итоги встречи
          </h2>
        </div>

        <div className="flex items-center gap-2">
          <span className="inline-flex items-center gap-1.5 rounded-full bg-moss-soft px-3 py-1.5 text-xs font-semibold text-moss">
            <span className="h-1.5 w-1.5 rounded-full bg-moss" aria-hidden="true" />
            Готово
          </span>
          <button
            type="button"
            onClick={handleCopy}
            aria-label={copyLabel}
            className="inline-flex h-9 items-center gap-1.5 rounded-full border border-ink/10 bg-surface px-3.5 text-xs font-medium text-ink-soft transition hover:border-ink/25 hover:text-ink focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ink"
          >
            {copyState === 'copied' ? (
              <Check size={14} strokeWidth={2.2} className="text-moss" aria-hidden="true" />
            ) : (
              <Copy size={14} strokeWidth={1.9} aria-hidden="true" />
            )}
            <span aria-live="polite">{copyLabel}</span>
          </button>
        </div>
      </div>

      <div className="mt-6 flex-1 px-6 pb-6 sm:px-8 sm:pb-8 lg:px-10 lg:pb-10">
        <section aria-labelledby="summary-heading">
          <div className="flex items-center gap-3">
            <span className="section-number">01</span>
            <h3 id="summary-heading" className="text-[15px] font-semibold tracking-[-0.01em] text-ink">
              Резюме встречи
            </h3>
            <span className="h-px flex-1 bg-line" aria-hidden="true" />
          </div>

          <div className="mt-4 space-y-3.5 font-display text-[1.14rem] leading-[1.68] text-ink sm:text-[1.24rem]">
            {paragraphs.map((paragraph, index) => (
              <p key={`${index}-${paragraph.slice(0, 24)}`}>{paragraph}</p>
            ))}
          </div>
        </section>

        <section aria-labelledby="tasks-heading" className="mt-8 border-t border-line pt-7">
          <div className="flex items-center gap-3">
            <span className="section-number section-number-light">02</span>
            <h3 id="tasks-heading" className="text-[15px] font-semibold tracking-[-0.01em] text-ink">
              Задачи
            </h3>
            {brief.tasks.length > 0 && (
              <span className="rounded-full bg-paper px-2.5 py-0.5 text-xs font-semibold tabular-nums text-ink-soft">
                {brief.tasks.length}
              </span>
            )}
            <span className="h-px flex-1 bg-line" aria-hidden="true" />
          </div>

          {brief.tasks.length === 0 ? (
            <div className="mt-4 flex items-start gap-3.5 rounded-[20px] border border-dashed border-ink/15 bg-paper/50 p-5">
              <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-lime/60 text-ink">
                <ListChecks size={19} strokeWidth={1.8} aria-hidden="true" />
              </span>
              <div>
                <p className="text-[15px] font-semibold text-ink">На встрече не обсуждали задачи</p>
                <p className="mt-1 text-sm leading-relaxed text-ink-soft">
                  Конкретных поручений не прозвучало — всё важное собрано в резюме.
                </p>
              </div>
            </div>
          ) : (
            <ol className="mt-4 space-y-2.5">
              {brief.tasks.map((task, index) => (
                <li
                  key={`${index}-${task.title}`}
                  className="flex gap-3.5 rounded-[20px] border border-line/85 bg-paper/50 p-4 transition duration-200 hover:border-ink/15 hover:bg-paper/80"
                >
                  <span className="mt-0.5 flex h-7 w-7 shrink-0 items-center justify-center rounded-full border border-ink/10 bg-surface text-[11px] font-semibold tabular-nums text-ink-soft">
                    {String(index + 1).padStart(2, '0')}
                  </span>

                  <div className="min-w-0 flex-1">
                    <p className="text-[15px] font-medium leading-snug text-ink">{task.title}</p>

                    {(task.assignee || task.deadline) && (
                      <div className="mt-2.5 flex flex-wrap items-center gap-2">
                        {task.assignee && (
                          <span className="inline-flex items-center gap-1.5 rounded-full bg-moss-soft px-2.5 py-1 text-xs font-medium text-moss">
                            <UserRound size={12} strokeWidth={2} aria-hidden="true" />
                            {task.assignee}
                          </span>
                        )}
                        {task.deadline && (
                          <span className="inline-flex items-center gap-1.5 rounded-full bg-coral-soft px-2.5 py-1 text-xs font-medium text-[#96402d]">
                            <CalendarClock size={12} strokeWidth={2} aria-hidden="true" />
                            <span className="text-[#96402d]/70">Срок:</span>
                            {task.deadline}
                          </span>
                        )}
                      </div>
                    )}
                  </div>
                </li>
              ))}
            </ol>
          )}
        </section>

        <div className="mt-8 flex flex-wrap items-center gap-x-5 gap-y-2 border-t border-dashed border-line pt-5 text-xs text-ink-muted">
          <span className="inline-flex items-center gap-1.5">
            <Sparkles size={13} strokeWidth={1.8} aria-hidden="true" />
            {brief.model}
          </span>
          <span className="inline-flex items-center gap-1.5">
            <Clock3 size={13} strokeWidth={1.8} aria-hidden="true" />
            {formatDuration(brief.durationMs)}
          </span>
          <span>{formatDate(brief.createdAt)}</span>
        </div>
      </div>
    </div>
  );
}
