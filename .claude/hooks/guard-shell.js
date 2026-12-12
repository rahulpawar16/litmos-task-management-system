#!/usr/bin/env node
// PreToolUse (Bash|PowerShell): warn before destructive / outward-facing / dependency-changing commands.
// Output contract: JSON on stdout with hookSpecificOutput.permissionDecision = "ask" | "deny".
// Fails open on parse errors (permissions in settings.json remain the primary control).
const fs = require("fs");

let input = {};
try {
  input = JSON.parse(fs.readFileSync(0, "utf8") || "{}");
} catch {
  process.exit(0);
}
const cmd = String((input.tool_input && input.tool_input.command) || "");
if (!cmd.trim()) process.exit(0);

const DENY = [
  [/\bgit\s+push\b[^|;&]*(--force\b|--force-with-lease\b|\s-f\b)/i, "Force-push is not allowed. Ask the user to run it themselves."],
  [/\brm\s+-[a-z]*r[a-z]*f?[a-z]*\s+(\/|~|\/\*|\$HOME)(\s|$)/i, "Refusing to recursively delete a root/home path."],
];

const ASK = [
  [/\brm\b|\brmdir\b|\bdel\b|\berase\b|Remove-Item|\brd\s+\/s/i, "Deletes files or folders."],
  [/\bgit\s+(reset|clean|restore|rebase|filter-branch)\b|\bgit\s+checkout\s+(--|\.)|\bgit\s+branch\s+-D\b/i, "Destructive or history-rewriting git command."],
  [/\bgit\s+push\b/i, "Git push publishes work outside this machine."],
  [/\bdrop\s+(database|table|schema)\b|\btruncate\s+table\b|\bdelete\s+from\b/i, "Destructive SQL (drop/truncate/delete)."],
  [/\bdotnet\s+ef\s+database\s+(drop|update)\b/i, "Applies or drops database schema (requires approval)."],
  [/\bdotnet\s+ef\s+migrations\s+remove\b/i, "Removes an EF Core migration (requires approval)."],
  [/\bdotnet\s+ef\s+migrations\s+add\b/i, "Creates an EF Core migration (must be reviewed and approved)."],
  [/\b(docker\s+push|kubectl|terraform\s+(apply|destroy)|az\s+(webapp|deployment|group)|gh\s+(release|pr\s+merge)|vercel|netlify|npm\s+publish|dotnet\s+nuget\s+push|dotnet\s+publish)\b/i, "Deployment / publishing action."],
  [/\bdotnet\s+add\s+package\b|\bnpm\s+(install|i|add)\s+\S|\bnpm\s+i\s+\S|\byarn\s+add\b|\bpnpm\s+add\b|\bdotnet\s+tool\s+install\b/i, "Adds a dependency: only packages on the approved allow-list (docs/architecture/System-Architecture.md §11)."],
  [/(\.env\b|secrets\.json|user-secrets\s+(set|remove|clear))/i, "Touches environment/secret files or user-secrets."],
  [/\bsqlcmd\b/i, "Direct SQL Server command execution."],
  [/\b(curl|wget|Invoke-WebRequest|Invoke-RestMethod|iwr|irm)\b/i, "Downloads or calls an external URL."],
];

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

for (const [re, why] of DENY) if (re.test(cmd)) emit("deny", why);
const hits = ASK.filter(([re]) => re.test(cmd)).map(([, why]) => why);
if (hits.length) emit("ask", "Needs your approval: " + [...new Set(hits)].join(" "));
process.exit(0);
