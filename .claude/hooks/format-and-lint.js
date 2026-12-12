#!/usr/bin/env node
// PostToolUse (Edit|Write|MultiEdit): cheap, single-file feedback only. Never runs test suites.
//  - *.cs                       -> `dotnet format whitespace` on that file (if a solution exists)
//  - frontend *.ts/tsx/js/jsx   -> local `eslint --fix` on that file (if eslint is installed)
// Formatting problems never block. Remaining ESLint errors are returned to Claude (exit 2).
const fs = require("fs");
const path = require("path");
const { spawnSync } = require("child_process");

let input = {};
try {
  input = JSON.parse(fs.readFileSync(0, "utf8") || "{}");
} catch {
  process.exit(0);
}
const file = String((input.tool_input && input.tool_input.file_path) || "");
if (!file || !fs.existsSync(file)) process.exit(0);

const root = process.env.CLAUDE_PROJECT_DIR || process.cwd();
const rel = path.relative(root, file).replace(/\\/g, "/");
if (rel.startsWith("..") || /(^|\/)(node_modules|\.next|bin|obj|Migrations)\//.test(rel)) process.exit(0);

if (/\.cs$/i.test(rel)) {
  const sln = ["TaskManagement.sln", "TaskManagement.slnx"].map((n) => path.join(root, n)).find((f) => fs.existsSync(f));
  if (sln) {
    spawnSync("dotnet", ["format", "whitespace", sln, "--include", rel, "--no-restore"], { cwd: root, timeout: 45000, stdio: "ignore" });
  }
  process.exit(0);
}

if (/^src\/frontend\/.+\.(ts|tsx|js|jsx|mjs)$/i.test(rel)) {
  const feDir = path.join(root, "src", "frontend");
  const eslintBin = path.join(feDir, "node_modules", "eslint", "bin", "eslint.js");
  if (!fs.existsSync(eslintBin)) process.exit(0); // frontend not installed yet
  const r = spawnSync(process.execPath, [eslintBin, "--fix", path.relative(feDir, file)], {
    cwd: feDir,
    timeout: 45000,
    encoding: "utf8",
  });
  if (r.status === 1) {
    process.stderr.write(`ESLint reported problems in ${rel}:\n${(r.stdout || "") + (r.stderr || "")}`);
    process.exit(2);
  }
}
process.exit(0);
