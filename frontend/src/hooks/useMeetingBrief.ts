import { useCallback, useEffect, useRef, useState } from 'react';
import { fetchMeeting, fetchRecentMeetings, processMeeting } from '../api/meetings';
import { MAX_TRANSCRIPT_LENGTH, SAMPLE_TRANSCRIPT } from '../data/sampleTranscript';
import { getFriendlyErrorMessage } from '../lib/errors';
import { toListItem } from '../lib/format';
import type { MeetingBrief, MeetingBriefListItem, SubmitError } from '../types';

const EMPTY_FIELD_MESSAGE = 'Введите текст встречи — без него не получится собрать итоги.';
const MAX_HISTORY_ITEMS = 6;

export type LoadingKind = 'process' | 'history' | null;

export function useMeetingBrief() {
  const [transcript, setTranscript] = useState('');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [brief, setBrief] = useState<MeetingBrief | null>(null);
  const [error, setError] = useState<SubmitError | null>(null);
  const [loadingKind, setLoadingKind] = useState<LoadingKind>(null);
  const [history, setHistory] = useState<MeetingBriefListItem[]>([]);
  const textareaRef = useRef<HTMLTextAreaElement>(null);

  useEffect(() => {
    let cancelled = false;

    fetchRecentMeetings(MAX_HISTORY_ITEMS)
      .then((items) => {
        if (!cancelled) {
          setHistory(items.slice(0, MAX_HISTORY_ITEMS));
        }
      })
      .catch(() => {
        // History is an enhancement: the main scenario keeps working without it.
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const handleTranscriptChange = useCallback((value: string) => {
    setTranscript(value.slice(0, MAX_TRANSCRIPT_LENGTH));
    setFieldError(null);
  }, []);

  const submit = useCallback(async () => {
    if (loadingKind !== null) {
      return;
    }

    if (transcript.trim().length === 0) {
      setFieldError(EMPTY_FIELD_MESSAGE);
      textareaRef.current?.focus();
      return;
    }

    if (transcript.trim().length > MAX_TRANSCRIPT_LENGTH) {
      setFieldError(`Текст длиннее ${MAX_TRANSCRIPT_LENGTH.toLocaleString('ru-RU')} символов. Сократите расшифровку.`);
      textareaRef.current?.focus();
      return;
    }

    setFieldError(null);
    setError(null);
    setBrief(null);
    setLoadingKind('process');

    try {
      const result = await processMeeting(transcript.trim());
      setBrief(result);
      setHistory((previous) => [
        toListItem(result),
        ...previous.filter((item) => item.id !== result.id),
      ].slice(0, MAX_HISTORY_ITEMS));
    } catch (requestError) {
      setError({ message: getFriendlyErrorMessage(requestError), context: { kind: 'process' } });
    } finally {
      setLoadingKind(null);
    }
  }, [loadingKind, transcript]);

  const openHistoryItem = useCallback(async (id: string) => {
    if (loadingKind !== null) {
      return;
    }

    setError(null);
    setFieldError(null);
    setBrief(null);
    setLoadingKind('history');

    try {
      const result = await fetchMeeting(id);
      setBrief(result);
    } catch (requestError) {
      setError({ message: getFriendlyErrorMessage(requestError), context: { kind: 'history', id } });
    } finally {
      setLoadingKind(null);
    }
  }, [loadingKind]);

  const retry = useCallback(() => {
    if (!error || loadingKind !== null) {
      return;
    }

    if (error.context.kind === 'process') {
      void submit();
    } else {
      void openHistoryItem(error.context.id);
    }
  }, [error, loadingKind, openHistoryItem, submit]);

  const insertExample = useCallback(() => {
    setTranscript(SAMPLE_TRANSCRIPT);
    setFieldError(null);
    setError(null);
    textareaRef.current?.focus();
  }, []);

  const clearTranscript = useCallback(() => {
    setTranscript('');
    setFieldError(null);
    textareaRef.current?.focus();
  }, []);

  return {
    transcript,
    fieldError,
    brief,
    error,
    loadingKind,
    isProcessing: loadingKind === 'process',
    isBusy: loadingKind !== null,
    history,
    textareaRef,
    handleTranscriptChange,
    submit,
    retry,
    insertExample,
    clearTranscript,
    openHistoryItem,
  };
}
