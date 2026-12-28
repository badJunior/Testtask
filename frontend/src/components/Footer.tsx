import { BrandMark } from './BrandMark';

export function Footer() {
  return (
    <footer className="mt-16 border-t border-ink/10 py-7 sm:mt-20">
      <div className="mx-auto flex max-w-[1380px] flex-col gap-3 px-5 text-sm text-ink-muted sm:px-8 lg:flex-row lg:items-center lg:justify-between lg:px-12">
        <p className="inline-flex items-center gap-2.5 font-medium text-ink-soft">
          <BrandMark className="h-6 w-6" />
          Итоги — AI-конспект встреч
        </p>
        <p className="max-w-[42rem] text-[13px] leading-relaxed">
          Текст встречи хранится в PostgreSQL вашего развёртывания и отправляется только выбранной
          языковой модели для подготовки резюме.
        </p>
      </div>
    </footer>
  );
}
