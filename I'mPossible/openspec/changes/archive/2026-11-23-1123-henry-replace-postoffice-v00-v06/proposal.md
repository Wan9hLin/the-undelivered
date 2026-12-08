## Why

团队已导入最终版 V00、V06。正式邮局场景仍引用旧剪辑，需要在对应入口播放最终版的完整画面和音轨。

## What Changes

- 正式 `PostOffice` 的新局入口改用 `V00_Final.mp4`，自然结束后直接进入 S01 首封信教程。
- 第一章最终落印后的黑场改用 `V06_final.mp4`，自然结束后直接进入 S06。既有 V06 配置工具默认选择同一片源。
- 两段使用源画面比例、自带音轨和现有播放控制。素材失败仍走既有回退。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `postoffice-s1-opening`：更新正式 V00 片源及自然播放时长。
- `postoffice-chapter-one-flow`：更新正式 V06 片源及自然播放时长，保留最后落印、等比显示及 S06 接续。

## Impact

- 预计写入正式 `Assets/Scenes/PostOffice.unity` 的 `video00Clip`、`video06Clip`，并同步 `Assets/Editor/PostOffice/H4V06BridgeSetup.cs` 的片源路径。两个最终版 MP4 及其导入配置沿用已交付资源。
- 新版视频轨约为 V00 45.233 秒、V06 14.483 秒。项目设计的约 18 秒／15 秒是早期制作时长，正式剪辑按实际媒体终点运行。早期 S05 设计还包含 V07，现行章一主规格已确认 V06 直接进入 S06。本次替换沿用现行接续，片内叙事内容以最终交付视频的实际呈现为准。
- 对应 S01.1→S01.2 及 S05.1→S06。已核对 Unity 6000.3.23f1，现有场景播放链可按片长自然结束。Unity 中的实际解码、声音和接缝留待 Editor 手动复查。 [游戏设计 §3–4](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md) · [开发计划 H4](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md) · [章一 S01](../../../../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md) · [章二 S05–S06](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)
