## Why

正式场景引用与多点抽帧确认 V00、V06 和渡轮结局三段片源均无固定边条。最新画面要求是 V00 全画面播放，V06 和渡轮结局的构图参考其他影片的横向黑边。

## What Changes

- `V00_Final.mp4` 铺满窗口，移除程序黑边。`V06_final.mp4` 和搭渡轮播放的 `Ch3IslandEnding.mp4`（V10_A）只显示上下黑边，每边约窗口高度的 8%，中间影片铺满宽度。
- 三段需要填满相应播放区域时居中裁切，保持对象比例。核对 V00 邮筒招牌、V06 信封特写和渡轮关键画面。V03、V04、V05 和 V08 继续显示各自片内已有的黑边，三段调整保留原音轨、暂停、跳过、回退及自然接续。

## Capabilities

### New Capabilities

### Modified Capabilities

- `postoffice-s1-opening`：V00 开场成片铺满窗口，随后进入 S01 桌面。
- `postoffice-chapter-one-flow`：V05 沿用片内黑边，V06 最终片源仅显示上下黑边并直接进入 S06。
- `ch3-dual-endings`：搭渡轮的 V10_A 影片使用播放黑边，原无影片字幕和 Worth Delivering／Later 路由保持。

## Impact

影响 `S1VideoPlayback` 和 V00、V06、V10_A 三个入口的呈现参数。计划复用已有视频画面和生命周期。影片文件、音频路由、Timeline、场景摆放和游戏剧情保持。

对照 [游戏设计文档](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md) 的 S01、S05 与 S09-A，以及 [开发计划](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md) 的 H2／H4／H5。 [04a S01](../../../../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md) 的 V00 18 秒是旧草案，正式入口沿用约 45 秒的最终素材。 [04b S05](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md) 仍列 V07，正式 V06 按现有实现直接进入主管场景 S06。 [04c S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md) 写两条影片分支，正式实现以现行 `ch3-dual-endings` 规格为准，搭渡轮先播 V10_A 再进入 Worth Delivering，回家直达 Later。此次调整以现行路由和素材为基线。

