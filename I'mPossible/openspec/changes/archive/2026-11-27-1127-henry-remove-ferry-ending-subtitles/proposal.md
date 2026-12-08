## Why

正式场景 `Ch3_Dev_withNPCs` 的 Take Ferry 结局视频在播放时叠加字幕和半透明底板。用户希望该片沿用其他正式视频的呈现方式，让画面和原声承担叙事。

## What Changes

- 移除 Take Ferry 的岛屿视频上由 Unity 生成的字幕与底板。
- 沿用现有 `Ch3IslandEnding.mp4`、音轨与暂停流程。岛屿视频结束后继续进入本局的 Worth Delivering，回家选择仍直接进入 Later。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `ch3-dual-endings` 将规格对齐现有渡轮视频交接，规定播放时不生成字幕叠层。

## Impact

- 预计涉及 `Chapter3IslandCutscene.cs` 和其调用方 `Chapter3PostOfficeTransfer.cs`，Unity 版本为 6000.3.23f1。正式场景继续使用已有脚本和视频绑定。
- 游戏设计第 6 节及开发计划 K5／H5 记录 A／B 视频方案，历史 S09 还描述了有字幕的旧版 V10。现有工程仅在 Take Ferry 播放 `Ch3IslandEnding.mp4`，之后接 Worth Delivering。主规格中两路均直接进邮局的旧描述早于该视频接入。本次沿用工程中的已接入流程，仅调整渡轮视频的显示。[游戏设计第 6 节](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md#6-双结局同一张桌子两种未来) · [开发计划](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md) · [S09 场景历史说明](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)
