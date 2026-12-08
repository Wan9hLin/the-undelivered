## Context

`Chapter3PostOfficeTransfer` 只在 Take Ferry 分支启动 `Chapter3IslandCutscene`。播放器从 Resources 读取现有岛屿视频，用影片时间驱动一组硬编码字幕。影片自然结束后，交接进入本局的 Worth Delivering。回家使用相同的交接机制进入 Later。

## Goals / Non-Goals

将影片字幕的移除限定在岛屿视频播放器。选择便签、第三章 NPC 对白和 S10 对白继续使用各自当前的呈现方式。

## Decisions

- 从 `Chapter3IslandCutscene` 移除字幕时间表、字幕控件创建及逐帧更新，同时移除 `Begin` 的字幕样式参数及调用处的对应实参。字幕层由该播放器独立创建，直接移除可继续使用现有视频资源与场景引用。
- 保留 `Update` 中影片与音源的暂停／恢复。共用视频播放、淡黑、自然结束、失败与重开沿用现有的控制和清理。

## Risks / Trade-offs

去除的是 Unity 字幕底板。播放器的全屏黑底和交接失败提示由其他逻辑提供，实施时保留，并在两条结局路径上检查。
