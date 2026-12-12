#!/usr/bin/env node
// PreToolUse (Edit|Write|MultiEdit|NotebookEdit): protect sensitive and "approved" files.
//  - deny : env/secret/key files, .git internals, secrets pasted into content
//  - ask  : existing EF migrations, approved requirements/ADRs, Claude config (self-protection)
const fs = require("fs");
const path = require("path");

let input = {};
try {
  input = JSON.parse(fs.readFileSync(0, "utf8") || "{}");
} catch {
  process.exit(0);
}
const ti = input.tool_input || {};
const rawPath = String(ti.file_path || ti.notebook_path || "");
if (!rawPath) process.exit(0);

const p = rawPath.replace(/\\/g, "/");
const base = path.posix.basename(p);
const content = [ti.content, ti.new_string, ...(Array.isArray(ti.edits) ? ti.edits.map((e) => e.new_string) : [])]
  .filter((s) => typeof s === "string")
  .join("\n");

function emit(decision, reason) {
  process.stdout.write(
    JSON.stringify({
      hookSpecificOutput: {
        hookEventName: "PreToolUse",
        permissionDecision: decision,
        permissionDecisionReason: reason,
      },
    })
  );
  process.exit(0);
}

// ---- deny ----
const isEnvTemplate = /^\.env\.(example|sample|template)$/i.test(base);
if ((/^\.env(\..+)?$/i.test(base) && !isEnvTemplate) || /^secrets\.json$/i.test(base) || /\.(pfx|pem|key|p12)$/i.test(base)) {
  emit("deny", `Protected secret/environment file (${base}). Ask the user to edit it; use user-secrets or host environment variables.`);
}
if (/(^|\/)\.git\//.test(p)) emit("deny", "Do not edit .git internals.");
if (/-----BEGIN ([A-Z ]+)?PRIVATE KEY-----/.test(content)) emit("deny", "Content looks like a private key. Never write keys into the repository.");
if (/"(SigningKey|Jwt__SigningKey)"\s*:\s*"[^"]{8,}"/i.test(content) || /Password\s*=\s*[^;"'\s]{4,}\s*;/i.test(content)) {
  emit("deny", "Content looks like a real secret/connection-string password. Use user-secrets or environment variables.");
}

// ---- ask ----
if (/(^|\/)Migrations\/[^/]+\.cs$/i.test(p) && fs.existsSync(rawPath)) {
  emit("ask", "Editing an existing EF migration/snapshot. Applied migrations must never be edited; get approval first.");
}
if (/(^|\/)docs\/requirements\//i.test(p) && !/Acceptance-Criteria\.md$/i.test(p)) {
  emit("ask", "Approved requirements document. Changes need the user's approval.");
}
if (/(^|\/)docs\/architecture\/Architecture-Decisions\.md$/i.test(p)) {
  emit("ask", "Approved ADRs are binding. Changes need the user's approval (add a superseding ADR).");
}
if (/(^|\/)\.claude\/(settings[^/]*\.json|hooks\/)/i.test(p)) {
  emit("ask", "Editing Claude Code permissions/hooks changes safety behaviour.");
}
process.exit(0);
