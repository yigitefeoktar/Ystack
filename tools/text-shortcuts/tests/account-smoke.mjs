import assert from "node:assert/strict";
import { execFileSync, spawn } from "node:child_process";
import { mkdtemp, realpath, rm } from "node:fs/promises";
import { basename, dirname, join, resolve } from "node:path";
import { createInterface } from "node:readline";
import { once } from "node:events";

const dist = resolve(process.argv[2] ?? "dist");
const launcher = join(dist, "Text Shortcuts.exe");
const payload = "Bir örnek / synthetic 😀";
const crypt = (command, input) => execFileSync(launcher, [command], { input, encoding: "utf8", windowsHide: true });
const ciphertext = crypt("--protect", payload);
assert.ok(ciphertext && !ciphertext.includes(payload));
assert.equal(crypt("--unprotect", ciphertext), payload);

const scratch = await realpath(dirname(dist));
const profile = await mkdtemp(join(scratch, "text-shortcuts-smoke-"));
const worker = spawn(join(dist, "node.exe"), [join(dist, "auth", "worker.mjs"), launcher, profile], {
  stdio: ["pipe", "pipe", "ignore"], windowsHide: true,
});
const closed = once(worker, "close");
const lines = createInterface({ input: worker.stdout });
const send = (id, action) => worker.stdin.write(JSON.stringify({ id, action }) + "\n");
async function reply(id, action) {
  const line = once(lines, "line", { signal: AbortSignal.timeout(30000) });
  send(id, action);
  try {
    return JSON.parse((await line)[0]);
  } catch (error) {
    throw new Error("The account worker did not respond to " + action, { cause: error });
  }
}
try {
  assert.deepEqual(await reply(1, "status"), { id: 1, status: "disconnected", sharing: false });

  const { browser } = await reply(2, "connect");
  const target = new URL(browser);
  assert.equal(target.origin, "https://auth.openai.com");
  assert.equal(target.searchParams.get("code_challenge_method"), "S256");
  assert.equal(new URL(target.searchParams.get("redirect_uri")).hostname, "127.0.0.1");
  assert.ok(target.searchParams.get("scope").includes("chatgpt.tokens.use.direct"));
  assert.ok(target.searchParams.get("ext_agent_host_id")?.startsWith("urn:uuid:"));
  console.log("Windows DPAPI, worker startup and official browser sign-in initiation passed.");
} finally {
  worker.kill();
  await closed;
  const actual = await realpath(profile);
  if (dirname(actual) === scratch && basename(actual).startsWith("text-shortcuts-smoke-")) {
    await rm(actual, { recursive: true, force: true });
  }
}
