// opencode (V2) has no Stop hook. This plugin runs the gate when a session is about to go idle
// and, when it is red, sends the result back as a new message. The hook is marked experimental.
// Docs: https://opencode.ai/docs/build/plugins/server
import { Plugin } from "@opencode/plugin"
import { execFile } from "node:child_process"

const MAX_RETRIES = 5

const runGate = (cwd: string) =>
  new Promise<{ ok: boolean; out: string }>((resolve) =>
    execFile("dotnet", ["run", "gate.cs", "--", "--fast"],
      { cwd, timeout: 300_000, maxBuffer: 16 * 1024 * 1024 },
      (err, stdout, stderr) => resolve({ ok: !err, out: `${stdout}${stderr}` })))

export default Plugin.define({
  id: "quality-gate",
  async setup(ctx) {
    const retries = new Map<string, number>()
    await ctx.session.hook("experimental.idle", async ({ sessionID, background }) => {
      if (background.length > 0) return
      const { ok, out } = await runGate(ctx.location.directory)
      if (ok) { retries.delete(sessionID); return }
      const n = (retries.get(sessionID) ?? 0) + 1
      retries.set(sessionID, n)
      if (n > MAX_RETRIES) return
      const tail = out.trimEnd().split("\n").slice(-60).join("\n")
      await ctx.session.synthetic({
        sessionID,
        text: `Quality gate is red. Fix the code, then finish.\n\n${tail}`,
      })
    })
  },
})
