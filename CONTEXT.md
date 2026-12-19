# FFXIVQuickLauncher 本地工作规范

> 本文件位于 `.ai/`（已通过 `.git/info/exclude` 忽略），仅用于本机协作约定，不提交到上游业务分支。

## Git 协作与 PR 开发流程（GitHub / `gh`）

- **托管与 Fork 模型**：本仓托管在 GitHub，采用个人 Fork 模式：
  - `origin`：`Aizen232503/FFXIVQuickLauncher`（个人 Fork）
  - `upstream`：`AtmoOmen/FFXIVQuickLauncher`（上游主仓）
  - 默认主分支：`CN`
- **开发前必做检查**：
  - 开发新功能或修复前，先检查 `git status` 与当前分支，避免误在旧特性分支或未清理的改动上直接开发。
  - 若改动涉及跨仓库联动（如 `Dalamud`），动手或提 PR 前先告知用户确认跨仓策略。
- **标准流程**：
  1. **同步上游**：`git fetch upstream`，切回 `CN` 并对齐 `upstream/CN`（按需同步 `origin/CN`）。
  2. **拉分支开发**：从最新 `CN` 创建新分支（如 `git checkout -b feat/<name>` 或 `fix/<name>`），不在 `CN` 上直接堆积业务提交。
  3. **推送到 Fork**：提交后推送到 `origin`（`git push -u origin <branch>`）。
  4. **使用 `gh` CLI 提 PR 到上游**（多行正文统一走 `--body-file` 避免 PowerShell 转义问题）：
     - 创建 PR：`gh pr create --repo AtmoOmen/FFXIVQuickLauncher --base CN --head Aizen232503:<branch> --title "<标题>" --body-file <文件路径>`
     - 编辑正文：`gh pr edit <id> --repo AtmoOmen/FFXIVQuickLauncher --body-file <文件路径>`
     - 查看/管理 PR：`gh pr list --repo AtmoOmen/FFXIVQuickLauncher`、`gh pr view <id> --repo AtmoOmen/FFXIVQuickLauncher`、`gh pr checks <id> --repo AtmoOmen/FFXIVQuickLauncher`
  5. **跨仓 PR 双向关联**：若存在跨仓前置依赖，先提底层仓 PR，在上层 PR 正文顶部写明 `前置依赖：<PR 链接>`，并把上层 PR 链接回填至底层仓 PR。

## PR 文本写作规范

- **标题克制**：`<模块/组件名>: <核心概括>`，一句话收住，不把所有细分边角料全塞进标题。
- **主次分明（短结论 + 缩进短句）**：一级列表只用简短一句话写明「修复/实现了什么问题」；具体成因、修改方式或顺手修的关联点拆成简短的二级缩进子项，禁用带分号的超长难句与公文/AI 腔。
- **串联因果、不抄代码**：有关联的改动直接点明因果（如「修复存在……（如上述情况引发）时……」）；不罗列函数名、常量值等 diff 中一眼可见的细节。
- **验证范围按需如实写**：默认不加验证段；用户明确说明验证范围后，直白写清已测项与未测边界（如偶发问题基于日志定位、暂未实测边界）。

## 代码风格约定

- **最小 diff 优先**：尽量不动已有方法的无关函数体；仅在新增代码自身重复、或重构确实能减少总 diff 时才抽共享 helper，避免为抽 helper 把原本只需改几行的旧方法整段卷入 diff。
- **严格遵守 `.editorconfig`（尤其是 `resharper_*` 规则）**：本机无 ReSharper / Rider 自动格式化，且 `dotnet format` 不会应用 `resharper_*` 规则；编写或修改代码时须人工对照 `src/.editorconfig` 遵守其格式、垂直对齐、命名与语法风格约定，保留原文件换行符与 UTF-8 无 BOM 编码。

## `.ai/` 跨设备同步说明

- 本目录通过个人 Fork 的孤儿分支 `origin/ai-context` 以 `git worktree` 挂载到 `.ai/`，主仓经 `.git/info/exclude` 忽略 `.ai/`，外层切分支或提 PR 均零污染。
- **注意**：禁止在外层主仓执行 `git clean -fdx` / `-ffdx`（带 `-x` 会清除被忽略的 `.ai/` 目录；若误删可 `git worktree prune` 后重新挂载）。
- 日常同步：`git -C .ai pull` / `git -C .ai add -A` → `commit` → `push`。
- 新设备拉取：clone 个人 Fork 后执行 `Add-Content .git/info/exclude "`n/.ai/"` 与 `git worktree add .ai ai-context`。
