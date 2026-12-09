"use strict";
const { execFileSync } = require("node:child_process");
const fs = require("node:fs");
const run = (file, args) => execFileSync(file, args, { encoding: "utf8", maxBuffer: 10 * 1024 * 1024 });
const git = (...args) => run("git", args);
const rules = [
  /-----BEGIN (?:[A-Z]+ )*PRIVATE KEY-----/,
  /\b(?:gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|AKIA[A-Z0-9]{16}|sk-(?:proj-)?[A-Za-z0-9_-]{20,})\b/,
  /\b(?:password|passwd|client[_-]?secret|api[_-]?key|access[_-]?token|cookie)\s*[:=]\s*["']?[^\s"',;]{8,}/i,
  /\b(?:postgres(?:ql)?|mysql|mongodb(?:\+srv)?|redis|smtp):\/\/[^\s/@]+:[^\s/@]+@/i,
  /[A-Z]:[\\/](?:Users|Work)[\\/]|\/(?:Users|home)\/[a-z][\w.-]*\//i
];
const privatePath = /(?:^|\/)(?:\.env(?:\..*)?|id_rsa|credentials(?:\.[^/]+)?)(?:$|\/)|\.(?:pfx|p12|pem|xlsx|sqlite|db)$/i;
function scan(path, value) {
  if (privatePath.test(path) || value.includes("\0") || rules.some(rule => rule.test(value))) {
    throw new Error("Review flagged file: " + path);
  }
}
function scanProject(revisions) {
  for (const path of git("ls-files", "-z", "--cached", "--others", "--exclude-standard").split("\0").filter(Boolean)) {
    if (fs.existsSync(path)) scan(path, fs.readFileSync(path, "utf8"));
  }
  const objects = git("rev-list", "--objects", "--all", ...revisions);
  for (const line of objects.trim().split("\n")) {
    const [oid, ...parts] = line.trimEnd().split(" ");
    if (!oid || git("cat-file", "-t", oid).trim() !== "blob") continue;
    scan(parts.join(" "), git("cat-file", "blob", oid));
  }
  console.log("Tracked files, pending files and Git history passed the sensitive data scan.");
}
try {
  if (process.argv[2] === "--scan") {
    scanProject([]);
  } else {
    const policy = JSON.parse(fs.readFileSync(".codex/git-policy.json", "utf8"));
    if (!["PRIVATE_SAFE", "PRIVATE_SANITIZED"].includes(policy.mode)) throw new Error("Policy blocks remote pushes.");
    const url = process.argv[3] || "";
    const match = /^(?:https:\/\/github\.com\/|git@github\.com:|ssh:\/\/git@github\.com\/)([\w.-]+\/[\w.-]+?)(?:\.git)?\/?$/i.exec(url);
    if (!match) throw new Error("Only GitHub repository URLs are authorized.");
    const repo = JSON.parse(run("gh", ["repo", "view", match[1], "--json", "visibility", "--jq", "."]));
    if (repo.visibility !== "PRIVATE") throw new Error("The GitHub repository must be private.");
    if (policy.mode === "PRIVATE_SANITIZED") {
      const refs = fs.readFileSync(0, "utf8").trim().split("\n").filter(Boolean);
      scanProject(refs.map(ref => ref.split(/\s+/)[1]).filter(oid => oid && !/^0+$/.test(oid)));
    }
  }
} catch (error) {
  console.error("Push protection: " + error.message);
  process.exitCode = 1;
}
