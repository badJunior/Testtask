#!/usr/bin/env node
/**
 * Local development helper: a tiny OpenAI-compatible mock endpoint so the UI
 * and the full request flow can be checked without spending real LLM tokens.
 * It is NOT used by the application in normal operation.
 *
 * Usage:
 *   node scripts/mock-llm.mjs
 *   then start the API with Llm__Provider=openai,
 *   Llm__BaseUrl=http://localhost:4010/v1 (or host.docker.internal from Docker),
 *   Llm__ApiKey=mock-key, Llm__Model=mock-llm.
 *
 * Markers in the transcript:
 *   [mock:error]     -> HTTP 503 to exercise the error + retry UI
 *   [mock:no-tasks]  -> a summary with an empty task list
 */
import http from 'node:http';

const PORT = Number(process.env.MOCK_LLM_PORT ?? 4010);
const DELAY_MS = Number(process.env.MOCK_LLM_DELAY_MS ?? 1800);

const SAMPLE_RESULT = {
  summary:
    'Команда договорилась выпустить первую версию личного кабинета в пятницу. Аня подготовит макет к четвергу, Борис проверит форму, Марина возьмёт на себя тексты на главной, а Сергей пришлёт аналитику за прошлый месяц до конца дня. Вопрос бюджета решили отложить до запуска. Перед релизом команда проверит контрастность, но ответственного пока не выбрали.',
  tasks: [
    { title: 'Подготовить макет', assignee: 'Аня', deadline: 'к четвергу' },
    { title: 'Проверить форму', assignee: 'Борис', deadline: null },
    { title: 'Согласовать тексты на главной странице', assignee: 'Марина', deadline: null },
    { title: 'Собрать аналитику по прошлому месяцу', assignee: 'Сергей', deadline: 'до конца дня' },
    { title: 'Проверить контрастность перед релизом', assignee: null, deadline: null },
  ],
};

function extractUserPrompt(body) {
  const messages = Array.isArray(body?.messages) ? body.messages : [];
  const user = messages.find((message) => message?.role === 'user');
  if (typeof user?.content === 'string') {
    return user.content;
  }
  if (Array.isArray(user?.content)) {
    return user.content.map((part) => part?.text ?? '').join('\n');
  }
  return '';
}

function buildResult(userPrompt) {
  if (userPrompt.includes('[mock:no-tasks]') || userPrompt.includes('обсудили итоги квартала')) {
    return {
      summary: 'Команда обсудила итоги квартала и решила не менять план до следующего обзора.',
      tasks: [],
    };
  }

  if (userPrompt.includes('Аня подготовит макет') && userPrompt.includes('Борис проверит форму')) {
    return SAMPLE_RESULT;
  }

  const match = userPrompt.match(/<transcript>\s*([\s\S]*?)\s*<\/transcript>/);
  const transcript = (match?.[1] ?? '').trim();
  const firstLine = transcript.split(/\n+/)[0] ?? 'Встреча завершена.';
  return {
    summary: firstLine.length > 240 ? `${firstLine.slice(0, 237).trimEnd()}…` : firstLine,
    tasks: [],
  };
}

const server = http.createServer((request, response) => {
  if (request.method !== 'POST' || !request.url?.endsWith('/chat/completions')) {
    response.writeHead(404, { 'Content-Type': 'application/json' });
    response.end(JSON.stringify({ error: 'Not found. Use POST /v1/chat/completions.' }));
    return;
  }

  let rawBody = '';
  request.setEncoding('utf8');
  request.on('data', (chunk) => {
    rawBody += chunk;
  });
  request.on('end', () => {
    let body;
    try {
      body = JSON.parse(rawBody || '{}');
    } catch {
      response.writeHead(400, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ error: 'Invalid JSON' }));
      return;
    }

    const userPrompt = extractUserPrompt(body);

    setTimeout(() => {
      if (userPrompt.includes('[mock:error]')) {
        response.writeHead(503, { 'Content-Type': 'application/json' });
        response.end(JSON.stringify({ error: { message: 'Mock provider is temporarily unavailable' } }));
        return;
      }

      const result = buildResult(userPrompt);
      response.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
      response.end(
        JSON.stringify({
          id: `mock-${Date.now()}`,
          model: 'mock-llm',
          choices: [
            {
              index: 0,
              message: { role: 'assistant', content: JSON.stringify(result) },
              finish_reason: 'stop',
            },
          ],
        }),
      );
    }, DELAY_MS);
  });
});

server.listen(PORT, () => {
  console.log(`Mock LLM is listening on http://localhost:${PORT}/v1/chat/completions`);
  console.log(`Response delay: ${DELAY_MS} ms`);
});
