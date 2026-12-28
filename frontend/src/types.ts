export interface MeetingTask {
  title: string;
  assignee: string | null;
  deadline: string | null;
}

export interface MeetingBrief {
  id: string;
  title: string;
  summary: string;
  tasks: MeetingTask[];
  model: string;
  createdAt: string;
  durationMs: number;
}

export interface MeetingBriefListItem {
  id: string;
  title: string;
  summaryPreview: string;
  taskCount: number;
  model: string;
  createdAt: string;
}

export type FailureContext = { kind: 'process' } | { kind: 'history'; id: string };

export interface SubmitError {
  message: string;
  context: FailureContext;
}
