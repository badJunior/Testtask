import type { MeetingBrief, MeetingBriefListItem } from '../types';

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'long',
  hour: '2-digit',
  minute: '2-digit',
});

export function formatDate(isoDate: string): string {
  const date = new Date(isoDate);
  return Number.isNaN(date.getTime()) ? '' : dateFormatter.format(date);
}

export function formatDuration(durationMs: number): string {
  if (!Number.isFinite(durationMs) || durationMs <= 0) {
    return '< 1 с';
  }

  if (durationMs < 1000) {
    return '< 1 с';
  }

  const seconds = durationMs / 1000;
  if (seconds < 60) {
    return `${seconds.toFixed(1).replace('.', ',')} с`;
  }

  const minutes = Math.floor(seconds / 60);
  const rest = Math.round(seconds % 60);
  return `${minutes} мин ${rest} с`;
}

export function pluralize(count: number, forms: [string, string, string]): string {
  const mod10 = count % 10;
  const mod100 = count % 100;

  if (mod10 === 1 && mod100 !== 11) {
    return forms[0];
  }

  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) {
    return forms[1];
  }

  return forms[2];
}

export function formatTaskCount(count: number): string {
  if (count === 0) {
    return 'без задач';
  }

  return `${count} ${pluralize(count, ['задача', 'задачи', 'задач'])}`;
}

export function splitSummary(summary: string): string[] {
  return summary
    .split(/\n+/)
    .map((paragraph) => paragraph.trim())
    .filter(Boolean);
}

export function buildPreview(summary: string, maxLength = 150): string {
  const singleLine = summary.replace(/\s+/g, ' ').trim();
  if (singleLine.length <= maxLength) {
    return singleLine;
  }

  const cut = singleLine.lastIndexOf(' ', maxLength);
  const end = cut < maxLength / 2 ? maxLength : cut;
  return `${singleLine.slice(0, end).replace(/[,:;.\s]+$/, '')}…`;
}

export function toListItem(brief: MeetingBrief): MeetingBriefListItem {
  return {
    id: brief.id,
    title: brief.title,
    summaryPreview: buildPreview(brief.summary),
    taskCount: brief.tasks.length,
    model: brief.model,
    createdAt: brief.createdAt,
  };
}

export function formatBriefAsText(brief: MeetingBrief): string {
  const taskLines = brief.tasks.length
    ? brief.tasks
        .map((task, index) => {
          const owner = task.assignee ? `${task.assignee} — ` : '';
          const deadline = task.deadline ? ` (срок: ${task.deadline})` : '';
          return `${index + 1}. ${owner}${task.title}${deadline}`;
        })
        .join('\n')
    : 'На встрече не обсуждали задачи.';

  return `Резюме встречи\n${brief.summary}\n\nЗадачи\n${taskLines}`;
}
