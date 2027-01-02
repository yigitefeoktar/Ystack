import assert from "node:assert/strict";
import { streamResponse } from "../auth/devkit/responses.js";

const input = "Bir örnek. Keep this phrase.";
let completed = true;
let calls = 0;
globalThis.fetch = async (url, init) => {
  assert.equal(String(url), "https://api.openai.com/v1/responses");
  const headers = new Headers(init.headers);
  assert.equal(headers.get("authorization"), "Bearer synthetic-test-token");
  const body = JSON.parse(init.body);
  assert.equal(body.model, "gpt-6-luna");
  assert.deepEqual(body.reasoning, { effort: "low" });
  assert.equal(body.store, false);
  assert.equal(body.stream, true);
  assert.deepEqual(body.input, [{ role: "user", content: input }]);
  calls++;
  const delta = 'data: {"type":"response.output_text.delta","delta":"An example. Keep this phrase."}\n\n';
  const end = completed ? 'data: {"type":"response.completed"}\n\n' : 'data: {"type":"response.incomplete"}\n\n';
  return new Response(delta + end, { headers: { "Content-Type": "text/event-stream" } });
};

const options = { model: "gpt-6-luna", input, instructions: "Translate only the Turkish sentence.", reasoning: { effort: "low" } };
assert.deepEqual(await streamResponse("synthetic-test-token", options, AbortSignal.timeout(5000)),
  { text: "An example. Keep this phrase." });
completed = false;
await assert.rejects(streamResponse("synthetic-test-token", options, AbortSignal.timeout(5000)),
  { code: "response_incomplete" });
assert.equal(calls, 2);
console.log("Luna Low, OAuth bearer, store:false, mixed-language input and incomplete-response handling passed.");
