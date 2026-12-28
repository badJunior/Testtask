import { Footer } from './components/Footer';
import { Header } from './components/Header';
import { HistorySection } from './components/HistorySection';
import { ResultPanel } from './components/ResultPanel';
import { TranscriptComposer } from './components/TranscriptComposer';
import { useMeetingBrief } from './hooks/useMeetingBrief';

function App() {
  const {
    transcript,
    fieldError,
    brief,
    error,
    loadingKind,
    isProcessing,
    isBusy,
    history,
    textareaRef,
    handleTranscriptChange,
    submit,
    retry,
    insertExample,
    clearTranscript,
    openHistoryItem,
  } = useMeetingBrief();

  return (
    <div id="top" className="relative min-h-screen overflow-x-clip">
      <div aria-hidden="true" className="pointer-events-none fixed inset-0 -z-10 overflow-hidden">
        <div className="paper-grid absolute inset-0" />
        <div className="absolute -left-48 -top-40 h-[36rem] w-[36rem] rounded-full bg-lime/40 blur-[130px]" />
        <div className="absolute -right-40 top-24 h-[34rem] w-[34rem] rounded-full bg-coral/20 blur-[120px]" />
        <div className="absolute bottom-[-14rem] left-1/3 h-[30rem] w-[30rem] rounded-full bg-moss/15 blur-[130px]" />
      </div>

      <Header hasHistory={history.length > 0} />

      <main className="mx-auto max-w-[1380px] px-5 pb-4 pt-8 sm:px-8 lg:px-12 lg:pt-10">
        <section aria-labelledby="hero-title" className="relative">
          <div className="max-w-[70rem] animate-rise">
            <p className="inline-flex items-center gap-2 rounded-full border border-ink/10 bg-surface/65 px-3.5 py-1.5 text-[11px] font-semibold uppercase tracking-[0.15em] text-ink-soft backdrop-blur">
              <span className="h-1.5 w-1.5 rounded-full bg-coral" aria-hidden="true" />
              Встреча → договорённости
            </p>

            <h1
              id="hero-title"
              className="mt-5 font-display text-[2.65rem] font-medium leading-[1.04] tracking-[-0.035em] text-ink sm:text-[4rem] lg:text-[4.7rem]"
            >
              Из разговора —{' '}
              <span className="relative inline-block whitespace-nowrap">
                <span className="relative z-10">в понятные итоги</span>
                <svg
                  aria-hidden="true"
                  viewBox="0 0 440 18"
                  preserveAspectRatio="none"
                  className="absolute -bottom-1.5 left-0 z-0 h-3.5 w-full text-lime sm:-bottom-2 sm:h-4"
                >
                  <path
                    d="M5 11.5C92 3.5 214 4.5 435 8.5"
                    fill="none"
                    stroke="currentColor"
                    strokeWidth="9"
                    strokeLinecap="round"
                  />
                </svg>
              </span>
            </h1>

            <div className="mt-6 flex max-w-[64rem] flex-col gap-4 md:flex-row md:items-end md:justify-between">
              <p className="max-w-[39rem] text-[15px] leading-relaxed text-ink-soft sm:text-[17px]">
                Вставьте расшифровку встречи — получите короткое резюме и список задач. Без лишних
                сроков и ответственных, которых не было в разговоре.
              </p>
              <p className="hidden shrink-0 items-center gap-2 text-[13px] text-ink-muted lg:inline-flex">
                <span className="h-px w-8 bg-ink/25" aria-hidden="true" />
                Вставить · Собрать · Забрать
              </p>
            </div>
          </div>
        </section>

        <section
          aria-label="Рабочая область"
          className="mt-8 grid items-stretch gap-5 lg:mt-10 xl:grid-cols-[minmax(0,0.93fr)_minmax(0,1.07fr)]"
        >
          <TranscriptComposer
            transcript={transcript}
            fieldError={fieldError}
            isProcessing={isProcessing}
            textareaRef={textareaRef}
            onTranscriptChange={handleTranscriptChange}
            onSubmit={() => void submit()}
            onInsertExample={insertExample}
            onClear={clearTranscript}
          />

          <ResultPanel
            brief={brief}
            loadingKind={loadingKind}
            error={error}
            onRetry={retry}
          />
        </section>

        <HistorySection
          items={history}
          activeId={brief?.id ?? null}
          disabled={isBusy}
          onOpen={(id) => void openHistoryItem(id)}
        />
      </main>

      <Footer />
    </div>
  );
}

export default App;
