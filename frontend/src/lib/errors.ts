import { ApiError } from '../api/meetings';

const MESSAGES_BY_CODE: Record<string, string> = {
  empty_transcript: 'Добавьте текст встречи: поле не должно быть пустым.',
  transcript_too_long: 'Текст получился слишком длинным. Сократите расшифровку до 30 000 символов и попробуйте снова.',
  llm_unavailable: 'Сервис обработки временно недоступен. Обычно помогает повторить запрос через несколько секунд.',
  llm_timeout: 'Языковая модель отвечает дольше обычного. Попробуйте повторить запрос — текст встречи остался на месте.',
  llm_invalid_response: 'Модель вернула ответ в неожиданном формате. Попробуйте повторить запрос ещё раз.',
  llm_error: 'Не удалось обработать ответ модели. Попробуйте повторить запрос ещё раз.',
  network_error: 'Не удалось связаться с сервером. Проверьте подключение к интернету и повторите попытку.',
  meeting_not_found: 'Эта встреча не найдена. Возможно, её удалили или она ещё обрабатывается.',
  bad_request: 'Сервер не принял запрос. Обновите страницу и попробуйте ещё раз.',
  internal_error: 'На сервере произошла ошибка. Мы уже записали детали в журнал — попробуйте повторить запрос.',
  unknown_error: 'Не удалось собрать итоги. Попробуйте повторить запрос ещё раз.',
};

export function getFriendlyErrorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    return MESSAGES_BY_CODE[error.code] ?? MESSAGES_BY_CODE.unknown_error;
  }

  return MESSAGES_BY_CODE.unknown_error;
}
