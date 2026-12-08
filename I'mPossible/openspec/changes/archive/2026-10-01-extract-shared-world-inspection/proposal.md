## Why

K2／Q1 需要沿用办公室的点击命中、物件特写和关闭后复位能力，但现有实现封装在 `S1OpeningController` 内，依赖分信状态。将已有机制提取为共用类并让 S01 回接，可以避免街区复制一套检查逻辑，也给 H1 留下明确的复用入口。

## What Changes

- 从 `S1OpeningController.Update` 的射线命中与 `LiftLetterForInspection`、`MoveLetter`、`RestoreActiveLetter` 中提取 `WorldInteractionQuery` 与 `ObjectInspectionPresenter`，放入 `ImPossible.Shared`；S01 保留分类、翻面业务和拖拽决策，调用共用机制。
- 支持桌面指针命中与街区视线中心命中两种配置；街区使用近距离、有遮挡判断的检查，桌面保留当前输入行为。
- 检查支持移动物件和固定物件代理两种呈现；信箱不能被整块搬到镜头前。特写期间通过调用方适配器管理输入，关闭、禁用和取消后恢复姿态与输入。
- 提供稳定显示通知、最短停留时间和完成／取消通知，供 Q1 在信箱内容稳定可见后截图；共用类不设置 Q1 标志、不控制门、不判断信件分类。
- 不扩展到视频播放、门口模板或全部第一人称控制器；本 change 不修改街区任务逻辑，K2 在后续 change 消费这些类。

## Capabilities

### New Capabilities

- `shared-world-inspection`: 两种命中模式、可复位特写、输入恢复和明确生命周期的跨模块检查能力。

### Modified Capabilities

无。现有 S01 业务行为保持，K1 白模在本 change 中保持原状。

## Impact

- 预计新增 `Assets/Scripts/Shared/Interaction/WorldInteractionQuery.cs`、`ObjectInspectionPresenter.cs`、最小输入适配契约及对应 `.meta`；修改 `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`，必要时调整 `S1WorldTarget.cs` 的适配。保持场景序列化引用；优先运行时绑定，不要求改 `PostOffice.unity`。
- 不新增 Package；版本依据 `ProjectSettings/ProjectVersion.txt` 为 Unity `6000.3.23f1`，复用现有 Input System、TMP、uGUI。
- 设计依据：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §3 S01、§4 Q1、§7 检查；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` H1／K2；`../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md` S01；`04b_scenes_ch2.zh-CN.md` Q1.1；`05_systems.zh-CN.md` §2。S01 回归同时参考已归档 `2026-09-28-implement-postoffice-s1-opening` 规格。
- 差异处理：开发计划分工表中的“小地图”与游戏设计的禁用小地图冲突，本 change 不引入小地图；共用检查不把 S01 特有的 Archive／Return 按钮复制到街区。`05` 对距离／视角的条件表述不够统一，街区拟采用距离不超过 3 米且对准视线约 ±5°，记为原型参数而非已验证手感。
- 交付包含 S01 检查、翻面、盖章／拖拽和重开的 Editor 手动步骤；不会主动运行 Unity 编译、自动化测试或 Player 构建。完整第一章未验收的问题不视为本次提取已修复。
