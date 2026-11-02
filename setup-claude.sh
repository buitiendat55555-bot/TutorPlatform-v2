#!/usr/bin/env bash
# Cài plugin Claude Code cho TutorPlatform (macOS/Linux/Git Bash). Chạy tại thư mục gốc repo.
claude plugin marketplace add anthropics/claude-plugins-official
claude plugin marketplace add flutter/agent-plugins
claude plugin marketplace add anthropics/skills
for p in \
  superpowers@claude-plugins-official code-review@claude-plugins-official \
  security-guidance@claude-plugins-official commit-commands@claude-plugins-official \
  pr-review-toolkit@claude-plugins-official frontend-design@claude-plugins-official \
  skill-creator@claude-plugins-official claude-code-setup@claude-plugins-official \
  csharp-lsp@claude-plugins-official typescript-lsp@claude-plugins-official \
  github@claude-plugins-official explanatory-output-style@claude-plugins-official \
  dart-flutter@dart-flutter document-skills@anthropic-agent-skills
do claude plugin install "$p" --scope project || echo "!! Lỗi khi cài $p - kiểm tra tên bằng /plugin"; done
claude plugin list; claude mcp list
