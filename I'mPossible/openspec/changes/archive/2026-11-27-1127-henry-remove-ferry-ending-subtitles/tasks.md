## 1. 移除字幕叠层

- [x] 1.1 删除岛屿视频的字幕和底板及其样式依赖。检查播放器没有字幕时间表、控件或逐帧字幕更新，影片和音源的暂停／恢复、完成及失败交接路径仍在。

## 2. 玩家路径验收

- [x] 2.1 在 Unity Editor 手动打开正式场景 `Ch3_Dev_withNPCs`，到码头选择 Take Ferry。确认影片原声可听，全程无字幕与字幕底板，暂停后从原位置续播，播完只进入一次 Worth Delivering。另一次游玩选择回家，确认直接进入 Later 且对白仍显示。检查视频中途重开清理。

## 改动文件供审核

- `Assets/Scripts/Chapter3/Chapter3IslandCutscene.cs`
- `Assets/Scripts/Chapter3/Chapter3PostOfficeTransfer.cs`

## Unity Play 验收（2026-11-27）

- 在正式 `Ch3_Dev_withNPCs` 使用实际最终选择按钮，专项共通过 41 项检查。Take Ferry 的原片自然播完约 82 秒，检查 4,848 帧及全部 15 个原字幕时段，无影片字幕或底板。原音轨和监听端均有实际信号，播放至 5 秒时暂停，恢复后继续同一影片。
- 正常结束只交接一次 Worth Delivering，保留本局。影片中途重开清理播放器和已选分支。回家直接交接 Later，其对话字幕仍实际显示。
- 游戏路径采集零错误，场景加载报告 BoxCollider 负缩放警告。专项从最终选择阶段开始。退出 Play 后恢复原 PostOffice 编辑场景与未保存状态，正式场景文件和原视频的校验值一致。
