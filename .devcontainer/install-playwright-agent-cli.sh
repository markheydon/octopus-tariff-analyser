#!/usr/bin/env bash
# Installs Playwright Agent CLI for coding agents (not Playwright Test).
# Idempotent; safe to re-run on container rebuild.
set -euo pipefail

require_node_major() {
  local version major
  version="$(node -v | sed 's/^v//')"
  major="${version%%.*}"
  if [[ "${major}" -lt 20 ]]; then
    echo "Playwright Agent CLI requires Node.js 20 or newer; found v${version}." >&2
    exit 1
  fi
}

require_node_major

npm_global_bin="$(npm prefix -g)/bin"
export PATH="${npm_global_bin}:${PATH}"

if ! command -v playwright-cli >/dev/null 2>&1; then
  npm install -g @playwright/cli@latest
  export PATH="$(npm prefix -g)/bin:${PATH}"
fi

playwright-cli install-browser --with-deps

if [[ ! -f "${HOME}/.agents/skills/playwright-cli/SKILL.md" ]]; then
  playwright-cli install --skills=agents -g
fi

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
if [[ -d "${repo_root}" ]]; then
  (cd "${repo_root}" && playwright-cli install)
fi

profile_snippet='# Playwright Agent CLI (global npm)'
if ! grep -q 'Playwright Agent CLI' "${HOME}/.bashrc" 2>/dev/null; then
  {
    echo ''
    echo '# Playwright Agent CLI (global npm)'
    echo 'export PATH="$(npm prefix -g 2>/dev/null)/bin:${PATH}"'
  } >>"${HOME}/.bashrc"
fi

echo "Playwright Agent CLI ready (playwright-cli --help)."