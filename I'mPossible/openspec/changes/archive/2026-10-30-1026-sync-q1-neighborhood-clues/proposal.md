## Why

最新版 `Docs/Chapter2_DeliveryQuests_Story.md` 中，Henry 的信寄往已拆除的剧院，302 必须由街坊提供。现有信封直接写 302，便利店还强制玩家查看信封确认房号，破坏了新版寻找过程。

## What Changes

- **BREAKING**：将 Q1 内部线索顺序改为洗衣店问路 → 便利店确认黄色公寓／302 → 检查坏信箱 → 公寓公共入口；不再允许跳过问路直接查信箱完成投递。不同投递任务之间仍可自由排序。
- 同步洗衣店 8 句、便利店 7 句、坏信箱 2 句英文对白及对应中文；移除便利店强制打开信封和旧结尾对白。
- 信封改为 Henry／Clara／Rue Berri · Central Theatre · Upstairs Projection Room／UNDELIVERED；Emilia 的 Note 只提示到旧址问人，不透露新住址。
- 校正可选告示牌的旧背景文字，避免“二十年前毁损、一直没搬家”等旧设定泄漏；告示牌不替代问路。
- 保留实际信箱检查、两句独白、朝公共入口转视角及原截图提交机制。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `q1-delivery`：修改问路、信箱与公共入口的前置条件、线索文本和导航。
- `delivery-letter-inspection`：Q1 信封与 Note 不再提前透露公寓／302。

## Impact

- 预期涉及 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`、`Assets/Resources/Localization/en.json`、`zh.json`；如需制作态文字／导航锚点修订，再涉及 `Assets/Scenes/CompactDistrict_dev.unity` 及实际引用的可读资产。apply 时先逐项列出已有文件供用户 checkout。
- 依赖现有 K1、共用检查／对白／状态能力。此模块不改老人 20 句演出、任务数、Hub 布局或邮局分信；可先独立验证，再实施 `1026-sync-q1-henry-clara-story`。
- 依据：GameDesign §4 S06／Q1、DevPlan §3 K2、`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 S06／Q1。这些旧来源规定店主可跳过、手写信箱揭示 302，与最新 Story 相冲突；以用户明确指定的 Story 为本次修订依据，提案阶段不改上级设计文档。
- 保持 Unity `6000.3.23f1` 和现有 Package。验收采用用户在 Editor 的手动流程；提案及默认 apply 均不主动编译、运行自动化测试或构建。
