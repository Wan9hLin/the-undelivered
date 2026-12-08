## Why

现有老人段落仍是 17 句旧对白，接信、回忆和完成动作绑定旧行号。最新 Story 已改为 Henry 与 Clara 共同经营剧院、卖剧院筹治疗费的 20 句故事，仅替换文字会导致递信和情绪节拍错位。

## What Changes

- 按 Story 的 20 句顺序同步 EN／ZH；人物名统一 Bodhi、Henry、Clara。
- 将确认身份、Bodhi 第 3 句递信、第 4 句辨认 Clara、共同经营回忆、治疗与搬家背景、第 20 句感谢重新绑定到语义 cue。
- 复用已有 `ProjectionistInteractionAnimation`，保留出门／站稳／接信／双手持信／返回的恢复机制，替换旧行号时序。
- 持信姿态稳定且 `CAP_Q1_DOOR` 成功后才一次提交完成；Henry 不拆信，Bodhi 不追加总结，不交代 Clara 的治疗结果。
- 保持现有 Demo 完成约 5 秒回屋、再约 5 秒打开暂停菜单；完整模式离开交谈范围才回屋。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `q1-delivery`：老人新版故事、演出节拍、完成条件和离场行为。

## Impact

- 主要涉及 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`、`ProjectionistInteractionAnimation.cs`、`Assets/Resources/Localization/en.json`、`zh.json`；仅实际需要调参／引用时编辑 `CompactDistrict_dev.unity`。apply 前逐项确认 checkout。
- 实施顺序依赖 `1026-sync-q1-neighborhood-clues`，使门口的“旧剧院地址、向店主问路”已有真实前置支撑。
- 现有活跃 `add-q1-projectionist-interaction-animation` 提供可复用基础，但其旧行 04／05／06／14–17 的验收预期将被本 change 新节拍取代；不修改其任务勾选，不把旧实现或静态检查视作新版演出通过。两个 change 不同时改同一控制器。
- 依据：GameDesign §4 Q1、DevPlan §3 K2、`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 Q1.2；这些来源的老人背景、固定旧停顿、看信箱与结尾均较旧，最新 `Docs/Chapter2_DeliveryQuests_Story.md` 的 Q1 §4–5 优先。保留温暖、克制、不哭、不说教的共同要求。
- Unity `6000.3.23f1`；无需新 Package、通用对白框架或新动画系统。用户在 Editor 验收 EN／ZH、取消／重开、持信构图及两种收尾；不默认运行编译、自动化测试或 Player 构建。
