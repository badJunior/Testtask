import type { FormEvent, KeyboardEvent, RefObject } from 'react';
import { AlertCircle, ArrowUpRight, FileText, LoaderCircle, Sparkles, X } from 'lucide-react';
import { MAX_TRANSCRIPT_LENGTH } from '../data/sampleTranscript';

interface TranscriptComposerProps {
  transcript: string;
  fieldError: string | null;
  isProcessing: boolean;
  textareaRef: RefObject<HTMLTextAreaElement | null>;
  onTranscriptChange: (value: string) => void;
  onSubmit: () => void;
  onInsertExample: () => void;
  onClear: () => void;
}

export function TranscriptComposer({
  transcript,
  fieldError,
  isProcessing,
  textareaRef,
  onTranscriptChange,
  onSubmit,
  onInsertExample,
  onClear,
}: TranscriptComposerProps) {
  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    onSubmit();
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLFormElement>) => {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault();
      onSubmit();
    }
  };

  return (
    <form
      onSubmit={handleSubmit}
      onKeyDown={handleKeyDown}
      noValidate
      className="flex animate-rise"
      aria-busy={isProcessing}
    >
      <section
        aria-labelledby="transcript-title"
        className="relative flex w-full flex-col overflow-hidden rounded-[30px] bg-ink p-5 text-paper shadow-panel sm:p-7 lg:p-8"
      >
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -right-24 -top-28 h-72 w-72 rounded-full bg-lime/15 blur-3xl"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-24 -left-20 h-64 w-64 rounded-full bg-coral/15 blur-3xl"
        />

        <div className="relative flex items-center justify-between gap-4">
          <div className="flex items-center gap-3.5">
            <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl bg-white/[0.07] text-lime ring-1 ring-white/10">
              <FileText size={20} strokeWidth={1.8} aria-hidden="true" />
            </span>
            <div>
              <p className="text-[10px] font-semibold uppercase tracking-[0.18em] text-paper/40">
                Шаг 1 · Источник
              </p>
              <h2 id="transcript-title" className="mt-1 text-[17px] font-semibold tracking-[-0.01em] text-paper">
                Расшифровка встречи
              </h2>
            </div>
          </div>

          <button
            type="button"
            onClick={onInsertExample}
            disabled={isProcessing}
            className="inline-flex h-9 shrink-0 items-center gap-1.5 rounded-full border border-white/10 bg-white/[0.05] px-3.5 text-xs font-medium text-paper/80 transition hover:border-lime/40 hover:bg-lime/10 hover:text-lime focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-lime disabled:cursor-not-allowed disabled:opacity-50"
          >
            <Sparkles size={14} strokeWidth={1.8} aria-hidden="true" />
            Пример
          </button>
        </div>

        <div className="relative mt-5 flex flex-1 flex-col">
          <label htmlFor="transcript" className="sr-only">
            Текст расшифровки встречи
          </label>
          <textarea
            id="transcript"
            ref={textareaRef}
            value={transcript}
            onChange={(event) => onTranscriptChange(event.target.value)}
            readOnly={isProcessing}
            maxLength={MAX_TRANSCRIPT_LENGTH}
            placeholder="Вставьте сюда текст встречи: реплики участников, договорённости, поручения…"
            aria-invalid={fieldError ? true : undefined}
            aria-describedby={fieldError ? 'transcript-help transcript-error' : 'transcript-help'}
            spellCheck={false}
            className={`min-h-[290px] flex-1 resize-none rounded-[22px] border bg-white/[0.035] px-5 py-4 text-[15px] leading-7 text-paper placeholder:text-paper/30 transition duration-200 outline-none sm:min-h-[310px] ${
              fieldError
                ? 'border-coral/80 ring-4 ring-coral/10'
                : 'border-white/10 hover:border-white/20 focus:border-lime/70 focus:bg-white/[0.055] focus:ring-4 focus:ring-lime/10'
            }`}
          />

          <div
            id="transcript-help"
            className="mt-3 flex flex-wrap items-center justify-between gap-x-4 gap-y-1 text-xs leading-relaxed text-paper/40"
          >
            <span>Вставьте текст как есть — имена и формулировки сохранятся.</span>
            <span className="shrink-0 tabular-nums text-paper/55">
              {transcript.length.toLocaleString('ru-RU')} / {MAX_TRANSCRIPT_LENGTH.toLocaleString('ru-RU')}
            </span>
          </div>

          <div aria-live="assertive">
            {fieldError && (
              <p
                id="transcript-error"
                role="alert"
                className="mt-3 flex items-start gap-2.5 rounded-2xl border border-coral/35 bg-coral/15 px-4 py-3 text-sm leading-relaxed text-[#ffd9cf]"
              >
                <AlertCircle size={18} className="mt-0.5 shrink-0 text-[#ff9d86]" aria-hidden="true" />
                <span>{fieldError}</span>
              </p>
            )}
          </div>
        </div>

        <div className="relative mt-5 flex flex-col-reverse gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-wrap items-center gap-x-3 gap-y-2 text-xs text-paper/40">
            <span className="hidden items-center gap-1 rounded-lg border border-white/10 bg-white/[0.05] px-2 py-1 font-medium text-paper/65 sm:inline-flex">
              <kbd className="font-sans">Ctrl</kbd>
              <span aria-hidden="true">+</span>
              <kbd className="font-sans">Enter</kbd>
            </span>
            <span className="hidden sm:inline">— запуск</span>
            {transcript.length > 0 && !isProcessing && (
              <button
                type="button"
                onClick={onClear}
                className="inline-flex items-center gap-1 rounded-md text-paper/55 underline decoration-paper/25 underline-offset-4 transition hover:text-paper focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-lime"
              >
                <X size={13} aria-hidden="true" />
                Очистить поле
              </button>
            )}
          </div>

          <button
            type="submit"
            disabled={isProcessing}
            className="group inline-flex h-[52px] w-full items-center justify-center gap-2.5 rounded-2xl bg-lime px-6 text-[15px] font-semibold text-ink shadow-[0_10px_30px_-12px_rgb(216_242_107_/_0.55)] transition duration-200 hover:bg-[#e4f984] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-lime active:scale-[0.985] disabled:cursor-wait disabled:opacity-70 sm:w-auto sm:min-w-[196px]"
          >
            {isProcessing ? (
              <>
                <LoaderCircle size={18} className="animate-spin" aria-hidden="true" />
                Собираем…
              </>
            ) : (
              <>
                Собрать итоги
                <ArrowUpRight
                  size={18}
                  strokeWidth={2.2}
                  className="transition-transform duration-200 group-hover:translate-x-0.5 group-hover:-translate-y-0.5"
                  aria-hidden="true"
                />
              </>
            )}
          </button>
        </div>
      </section>
    </form>
  );
}
