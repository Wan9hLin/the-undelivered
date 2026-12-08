# Codex 工作区规则

## 作用范围

本文件适用于 `Im_Possible` 目录及其所有子目录，包括 `I'mPossible`、`docs`、`Art-source-files` 和 `Multilanguage-doc-platform`。即使当前任务从某个子目录启动，修改本范围内的文件时也必须遵守以下规则。

## Perforce checkout 与只读文件

- Perforce 是本工作区的权威版本管理系统；提交由用户审核并亲自执行。
- 所有 Perforce 版本管理操作统一使用 `p4` 命令行，包括状态查询、checkout、add、delete、revert、reconcile 和 changelist 操作。不得使用 Computer Use、鼠标键盘模拟或 P4V 图形界面自动化；本规则只改变操作方式，不扩大已有授权范围。
- P4V 的 Mark for Add 对应 `p4 add`，Mark for Delete 对应 `p4 delete`，checkout 对应 `p4 edit`；通过 `p4 opened` 或 `p4 fstat` 核对待提交状态。命令行与 P4V 使用相同的 server、user 和 client，P4V 仅供用户自行查看和提交。
- 修改已纳入 depot 的文件前，必须确认该文件在当前 Perforce 工作区已 checkout（open for edit）。文件可写不等于已 checkout；不能仅凭可写属性判断可以修改。
- 用户授权 Codex 为上述检查执行针对目标文件的只读 Perforce 查询（例如 `p4 set`、`p4 where`、`p4 fstat`、`p4 opened`），无需每次另行询问。此授权不包含修改文件或 changelist 的 Perforce 状态。
- 如果文件未 checkout、处于只读状态，或无法确认 Perforce 状态，停止对该文件的写入，并明确列出需要用户 checkout 或处理的路径。可以继续不依赖该文件写入的工作。
- 不得通过清除只读属性、`attrib -R`、强制覆盖、删除后重建、临时文件替换或其他工具绕过上述限制；脚本、补丁工具和 Unity Editor 写入同样受此约束。
- 除非用户明确授权 checkout，否则不得自动执行 `p4 edit`。普通的功能实现或文件编辑请求不自动视为 checkout 授权。
- 新建尚未纳入 depot 的文件不要求预先 checkout；处于当前工作区 pending add 状态的新文件可以继续编辑。删除或移动已跟踪文件必须先完成已获授权的 Perforce delete/move 操作，不得直接绕过文件状态。
- `I'mPossible` 项目的 OpenSpec propose/archive 已授权的 `p4 add` / `p4 delete` 操作继续按 `I'mPossible/openspec/config.yaml` 执行；修改已有文件时仍须遵守先 checkout 的要求。这里的只读状态检查是该配置中 Perforce 命令限制的明确例外。
- 发现已有本地修改但未 checkout 时，保留用户修改并报告状态，不得自动 revert、sync 覆盖或 reconcile。不得自动提交。

## 打开工作区

- VS Code 共享入口是本目录的 `Im_Possible.code-workspace`；也可以直接打开本目录，以加载本目录 `.vscode/settings.json` 的只读限制。
- 单独打开子目录不会自动加载父目录的 VS Code 配置。Codex 从子目录启动时，必须先读取父目录的本文件；子目录 `AGENTS.md` 仅作为共享规则入口，不维护另一套 checkout 规则。
