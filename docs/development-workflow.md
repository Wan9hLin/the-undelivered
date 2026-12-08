# 开发工作流

## Unity 工程

[根 README](../README.md)提供从克隆到运行的步骤。完整工程目录为 `I'mPossible/`。贴图、动画、影片、音频和其他大型 Unity 文件使用 Git LFS，更新分支后可以运行 `git lfs pull`。提交 Unity 资源时带上对应的 `.meta`，以保存 Scene、Prefab 和 Timeline 的 GUID 引用。

| 内容 | 路径 |
| --- | --- |
| 运行代码、Editor 工具、游戏资源和正式场景 | [Assets](../I'mPossible/Assets/) |
| 包清单和固定版本 | [manifest.json](../I'mPossible/Packages/manifest.json)、[packages-lock.json](../I'mPossible/Packages/packages-lock.json) |
| 游戏设计、章节说明和开发计划 | [docs](./) |
| 配音、场内演出与场景交接 | [Unity 工程 Docs](../I'mPossible/Docs/) |
| 美术制作源文件 | [Art-source-files](../Art-source-files/) |
| 原有作品集摘选 | [samples](../samples/)、[实机录屏](../media/post-office-gameplay.gif) |

可在 **Window → General → Test Runner** 运行已有的 EditMode 和 PlayMode 测试。测试代码位于 [Assets/Tests](../I'mPossible/Assets/Tests/)。安装 Unity CLI 后，也可从仓库根目录执行：

```powershell
unity test "I'mPossible" --mode EditMode --output "../undelivered-editmode.xml"
unity test "I'mPossible" --mode PlayMode --output "../undelivered-playmode.xml"
```

## OpenSpec

在 Unity 工程目录运行 OpenSpec 1.11.0：

```powershell
cd "I'mPossible"
npx @fission-ai/openspec@1.11.0 list --json
```

1. 阅读 [游戏设计](ImPossible_TheUndelivered_GameDesign_ZH.md)、[DevPlan](ImPossible_TheUndelivered_DevPlan_Simple.md)与 [场景设计](undelivered-design-bible/)；核对相关场景、C# 和现行规格。
2. 用 [impossible_dev](../.agents/skills/impossible_dev/SKILL.md)选择 discuss、propose、apply 或 archive。每项 change 用 `proposal.md`、`design.md`、增量 `specs/` 和 `tasks.md` 保留范围、约束与验收。
3. 实施后记录核对结果，按确认的范围同步规格、归档变更。GitHub 检出使用 [当前 OpenSpec 配置](../I'mPossible/openspec/config.yaml) 和 Git 工作流。

[历史工作流参考](workflow-reference/)保留了团队使用的 Perforce 规则、原 OpenSpec 配置与 Copilot 设置。老交接记录中的 CL 可用于回查原项目历史。
