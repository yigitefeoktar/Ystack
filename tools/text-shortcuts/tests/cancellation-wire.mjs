import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { copyFile, mkdir, mkdtemp, realpath, rm, writeFile } from "node:fs/promises";
import { basename, dirname, join } from "node:path";
import { createInterface } from "node:readline";
import { fileURLToPath } from "node:url";

const scratch = await realpath(dirname(fileURLToPath(import.meta.url)));
const fixture = await mkdtemp(join(scratch, "cancel-worker-"));
let worker, closed;
try {
  await copyFile(new URL("../auth/worker.mjs", import.meta.url), join(fixture, "worker.mjs"));
  await mkdir(join(fixture, "devkit"));
  await writeFile(join(fixture, "devkit", "index.js"), `
    export const CHATGPT_USAGE_URL = "https://chatgpt.com/settings/usage";
    export function createChatGPT() {
      return {
        async getSession() { return { status: "connected", sharing: true }; },
        async listModels() { return [{ slug: "gpt-6-luna" }]; },
        async streamResponse({ input, signal }) {
          if (input !== "slow test") return { text: "The next request worked." };
          console.error("stream started");
          await new Promise((resolve, reject) => {
            signal.addEventListener("abort", () => reject(signal.reason), { once: true });
          });
        },
      };
    }
  `);
  worker = spawn(process.execPath, [join(fixture, "worker.mjs"), "unused", fixture], {
    stdio: ["pipe", "pipe", "pipe"], windowsHide: true,
  });
  closed = once(worker, "close");
  const replies = createInterface({ input: worker.stdout });
  const trace = createInterface({ input: worker.stderr });
  const send = (message) => worker.stdin.write(JSON.stringify(message) + "\n");
  const nextLine = (source) => once(source, "line", { signal: AbortSignal.timeout(5000) }).then(([line]) => line);

  const warmed = nextLine(replies);
  send({ id: 0, action: "warmup" });
  assert.deepEqual(JSON.parse(await warmed), { id: 0 });

  const started = nextLine(trace);
  const aborted = nextLine(replies);
  send({ id: 1, action: "transform", mode: "rewrite", text: "slow test" });
  assert.equal(await started, "stream started");
  send({ id: 1, action: "cancel" });
  assert.deepEqual(JSON.parse(await aborted), { id: 1, cancelled: true });

  const next = nextLine(replies);
  send({ id: 2, action: "transform", mode: "grammar", text: "new test" });
  assert.deepEqual(JSON.parse(await next), { id: 2, text: "The next request worked." });
  console.log("The worker aborted a live stream and accepted the next edit.");
} finally {
  if (worker) {
    worker.kill();
    await closed;
  }
  const actual = await realpath(fixture);
  if (dirname(actual) === scratch && basename(actual).startsWith("cancel-worker-")) {
    await rm(actual, { recursive: true, force: true });
  }
}
