# Cài plugin Claude Code cho TutorPlatform (Windows PowerShell). Chạy tại thư mục gốc repo.
# Plugin cài ở scope "project" để ghi vào .claude/settings.json và đi theo repo.
$ErrorActionPreference = "Continue"

claude plugin marketplace add anthropics/claude-plugins-official
claude plugin marketplace add flutter/agent-plugins
claude plugin marketplace add anthropics/skills

$plugins = @(
  "superpowers@claude-plugins-official",        # quy trình: brainstorm -> plan -> TDD -> subagent -> review
  "code-review@claude-plugins-official",
  "security-guidance@claude-plugins-official",
  "commit-commands@claude-plugins-official",
  "pr-review-toolkit@claude-plugins-official",
  "frontend-design@claude-plugins-official",
  "skill-creator@claude-plugins-official",
  "claude-code-setup@claude-plugins-official",
  "csharp-lsp@claude-plugins-official",          # cần: dotnet tool install -g csharp-ls
  "typescript-lsp@claude-plugins-official",      # cần: npm i -g typescript typescript-language-server
  "github@claude-plugins-official",
  "explanatory-output-style@claude-plugins-official",
  "dart-flutter@dart-flutter",                   # MCP Dart/Flutter chính thức + skill Flutter
  "document-skills@anthropic-agent-skills"       # docx/pptx/pdf/xlsx cho báo cáo + slide
)
foreach ($p in $plugins) { claude plugin install $p --scope project }

claude plugin list
claude mcp list
