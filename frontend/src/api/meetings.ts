import type { MeetingBrief, MeetingBriefListItem } from '../types';

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/+$/, '');

export class ApiError extends Error {
  constructor(
    public readonly code: string,
    public readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

interface ProblemDetails {
  code?: string;
  detail?: string;
  title?: string;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;

  try {
    response = await fetch(`${API_BASE_URL}${path}`, init);
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error;
    }

    throw new ApiError('network_error', 0, 'Не удалось связаться с сервером.');
  }

  if (!response.ok) {
    let problem: ProblemDetails = {};

    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      // The server may return an empty or non-JSON error response.
    }

    throw new ApiError(
      problem.code ?? 'unknown_error',
      response.status,
      problem.detail ?? problem.title ?? 'Сервер не смог обработать запрос.',
    );
  }

  return (await response.json()) as T;
}

export async function processMeeting(transcript: string): Promise<MeetingBrief> {
  return request<MeetingBrief>('/api/meetings', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ transcript }),
  });
}

export async function fetchRecentMeetings(limit = 6): Promise<MeetingBriefListItem[]> {
  const response = await request<{ items: MeetingBriefListItem[] }>(`/api/meetings?limit=${limit}`);
  return response.items;
}

export async function fetchMeeting(id: string): Promise<MeetingBrief> {
  return request<MeetingBrief>(`/api/meetings/${encodeURIComponent(id)}`);
}
