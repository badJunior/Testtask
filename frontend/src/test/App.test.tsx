import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import App from '../App';
import type { MeetingBrief, MeetingBriefListItem } from '../types';

const TRANSCRIPT = 'Договорились выпустить первую версию в пятницу. Аня подготовит макет, Борис проверит форму.';

const BRIEF: MeetingBrief = {
  id: '11111111-1111-1111-1111-111111111111',
  title: 'Команда договорилась выпустить первую версию в пятницу',
  summary: 'Команда договорилась выпустить первую версию в пятницу.',
  tasks: [
    { title: 'Подготовить макет', assignee: 'Аня', deadline: null },
    { title: 'Проверить форму', assignee: 'Борис', deadline: null },
  ],
  model: 'deepseek-chat',
  createdAt: '2026-05-12T10:00:00Z',
  durationMs: 4200,
};

const HISTORY_ITEM: MeetingBriefListItem = {
  id: '22222222-2222-2222-2222-222222222222',
  title: 'Обсудили запуск новой версии',
  summaryPreview: 'Команда обсудила запуск новой версии и договорилась о следующем шаге.',
  taskCount: 1,
  model: 'deepseek-chat',
  createdAt: '2026-05-11T09:00:00Z',
};

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function isHistoryRequest(input: RequestInfo | URL): boolean {
  return String(input).includes('/api/meetings?limit=');
}

describe('App', () => {
  let fetchMock: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      if (isHistoryRequest(input)) {
        return jsonResponse({ items: [] });
      }

      if (String(input).endsWith('/api/meetings') && init?.method === 'POST') {
        return jsonResponse(BRIEF, 201);
      }

      return jsonResponse({}, 404);
    });

    vi.stubGlobal('fetch', fetchMock);
  });

  it('does not send a request when the transcript is empty or whitespace only', async () => {
    const user = userEvent.setup();
    render(<App />);

    const textarea = screen.getByLabelText('Текст расшифровки встречи');
    const submitButton = screen.getByRole('button', { name: /собрать итоги/i });

    await user.click(submitButton);
    expect(screen.getByRole('alert')).toHaveTextContent('Введите текст встречи');

    await user.type(textarea, '   \n\t  ');
    await user.click(submitButton);

    expect(screen.getByRole('alert')).toHaveTextContent('Введите текст встречи');
    const postCalls = fetchMock.mock.calls.filter(([, init]) => (init as RequestInit | undefined)?.method === 'POST');
    expect(postCalls).toHaveLength(0);
  });

  it('shows the example transcript and clears the validation message', async () => {
    const user = userEvent.setup();
    render(<App />);

    await user.click(screen.getByRole('button', { name: /собрать итоги/i }));
    expect(screen.getByRole('alert')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /пример/i }));

    const textarea = screen.getByLabelText('Текст расшифровки встречи') as HTMLTextAreaElement;
    expect(textarea.value).toContain('Договорились выпустить первую версию в пятницу');
    expect(textarea.value.length).toBeGreaterThan(100);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('shows a loading state, sends the transcript and renders summary and tasks', async () => {
    const user = userEvent.setup();
    let resolvePost!: (response: Response) => void;
    const postPromise = new Promise<Response>((resolve) => {
      resolvePost = resolve;
    });

    fetchMock.mockImplementation(async (input: RequestInfo | URL, init?: RequestInit) => {
      if (isHistoryRequest(input)) {
        return jsonResponse({ items: [] });
      }
      if (String(input).endsWith('/api/meetings') && init?.method === 'POST') {
        return postPromise;
      }
      return jsonResponse({}, 404);
    });

    render(<App />);
    const textarea = screen.getByLabelText('Текст расшифровки встречи');
    fireEvent.change(textarea, { target: { value: `  ${TRANSCRIPT}  ` } });
    await user.click(screen.getByRole('button', { name: /собрать итоги/i }));

    expect(screen.getByRole('heading', { name: 'Собираем итоги…' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /собираем…/i })).toBeDisabled();

    await act(async () => {
      resolvePost(jsonResponse(BRIEF, 201));
    });

    const summaryHeading = await screen.findByRole('heading', { name: 'Резюме встречи' });
    const tasksHeading = screen.getByRole('heading', { name: 'Задачи' });
    expect(summaryHeading).toBeInTheDocument();
    expect(tasksHeading).toBeInTheDocument();

    const resultPanel = summaryHeading.closest('section[aria-labelledby="result-title"]') as HTMLElement;
    expect(within(resultPanel).getByText('Команда договорилась выпустить первую версию в пятницу.')).toBeInTheDocument();
    expect(within(resultPanel).getByText('Подготовить макет')).toBeInTheDocument();
    expect(within(resultPanel).getByText('Аня')).toBeInTheDocument();
    expect(within(resultPanel).getByText('Проверить форму')).toBeInTheDocument();
    expect(within(resultPanel).getByText('Борис')).toBeInTheDocument();
    expect(within(resultPanel).queryByText(/Срок:/)).not.toBeInTheDocument();

    const postCall = fetchMock.mock.calls.find(([, init]) => (init as RequestInit | undefined)?.method === 'POST');
    expect(postCall).toBeDefined();
    const postedBody = JSON.parse(String((postCall![1] as RequestInit).body));
    expect(postedBody).toEqual({ transcript: TRANSCRIPT });
  });

  it('explicitly says when the meeting had no tasks', async () => {
    const user = userEvent.setup();
    fetchMock.mockImplementation(async (input: RequestInfo | URL, init?: RequestInit) => {
      if (isHistoryRequest(input)) {
        return jsonResponse({ items: [] });
      }
      if (init?.method === 'POST') {
        return jsonResponse(
          {
            ...BRIEF,
            id: '33333333-3333-3333-3333-333333333333',
            title: 'Команда обсудила итоги квартала',
            summary: 'Команда обсудила итоги квартала и решила не менять план.',
            tasks: [],
          },
          201,
        );
      }
      return jsonResponse({}, 404);
    });

    render(<App />);
    fireEvent.change(screen.getByLabelText('Текст расшифровки встречи'), {
      target: { value: 'Обсудили итоги квартала и решили не менять план.' },
    });
    await user.click(screen.getByRole('button', { name: /собрать итоги/i }));

    expect(await screen.findByText('На встрече не обсуждали задачи')).toBeInTheDocument();
    expect(screen.queryByText(/Срок:/)).not.toBeInTheDocument();
  });

  it('shows a clear error, keeps the transcript and lets the user retry', async () => {
    const user = userEvent.setup();
    let postAttempts = 0;

    fetchMock.mockImplementation(async (input: RequestInfo | URL, init?: RequestInit) => {
      if (isHistoryRequest(input)) {
        return jsonResponse({ items: [] });
      }
      if (String(input).endsWith('/api/meetings') && init?.method === 'POST') {
        postAttempts += 1;
        if (postAttempts === 1) {
          return jsonResponse(
            {
              status: 502,
              title: 'Bad Gateway',
              detail: 'LLM is unavailable',
              code: 'llm_unavailable',
            },
            502,
          );
        }
        return jsonResponse(BRIEF, 201);
      }
      return jsonResponse({}, 404);
    });

    render(<App />);
    const textarea = screen.getByLabelText('Текст расшифровки встречи');
    fireEvent.change(textarea, { target: { value: TRANSCRIPT } });
    await user.click(screen.getByRole('button', { name: /собрать итоги/i }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Сервис обработки временно недоступен');
    expect(alert).toHaveTextContent(/повторить запрос/i);
    expect(screen.getByText('Текст расшифровки остался в поле слева.')).toBeInTheDocument();
    expect(textarea).toHaveValue(TRANSCRIPT);

    await user.click(screen.getByRole('button', { name: /попробовать снова/i }));

    expect(await screen.findByRole('heading', { name: 'Резюме встречи' })).toBeInTheDocument();
    expect(postAttempts).toBe(2);
    expect(textarea).toHaveValue(TRANSCRIPT);
  });

  it('shows a friendly message on a network failure', async () => {
    const user = userEvent.setup();
    fetchMock.mockImplementation(async (input: RequestInfo | URL, init?: RequestInit) => {
      if (isHistoryRequest(input)) {
        return jsonResponse({ items: [] });
      }
      if (init?.method === 'POST') {
        throw new TypeError('Failed to fetch');
      }
      return jsonResponse({}, 404);
    });

    render(<App />);
    fireEvent.change(screen.getByLabelText('Текст расшифровки встречи'), {
      target: { value: TRANSCRIPT },
    });
    await user.click(screen.getByRole('button', { name: /собрать итоги/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Не удалось связаться с сервером');
    expect(screen.getByRole('button', { name: /попробовать снова/i })).toBeInTheDocument();
  });

  it('loads a saved brief from history', async () => {
    const user = userEvent.setup();
    const savedBrief: MeetingBrief = {
      ...BRIEF,
      id: HISTORY_ITEM.id,
      title: HISTORY_ITEM.title,
      summary: 'Команда обсудила запуск новой версии и договорилась о следующем шаге.',
      tasks: [{ title: 'Согласовать смету', assignee: 'Ирина', deadline: 'до пятницы' }],
    };

    fetchMock.mockImplementation(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes('/api/meetings?limit=')) {
        return jsonResponse({ items: [HISTORY_ITEM] });
      }
      if (url.endsWith(`/api/meetings/${HISTORY_ITEM.id}`)) {
        return jsonResponse(savedBrief);
      }
      return jsonResponse({}, 404);
    });

    render(<App />);

    const historyTitle = await screen.findByRole('heading', { name: 'Недавние встречи' });
    expect(historyTitle).toBeInTheDocument();

    const historySection = document.getElementById('history') as HTMLElement;
    await user.click(within(historySection).getByRole('button', { name: /открыть итоги/i }));

    expect(await screen.findByText('Согласовать смету')).toBeInTheDocument();
    await waitFor(() => {
      expect(within(historySection).getByRole('button', { name: /открыть итоги/i })).toHaveAttribute(
        'aria-current',
        'true',
      );
    });
    const taskCard = screen.getByText('Согласовать смету').closest('li') as HTMLElement;
    expect(within(taskCard).getByText('Ирина')).toBeInTheDocument();
    expect(within(taskCard).getByText('до пятницы')).toBeInTheDocument();
  });
});
