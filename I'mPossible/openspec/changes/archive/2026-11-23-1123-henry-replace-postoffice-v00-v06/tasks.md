## 1. 替换正式视频

- [x] 1.1 将正式 `PostOffice.unity` 的 `video00Clip` 和 `video06Clip` 分别绑定到 `V00_Final.mp4` 和 `V06_final.mp4`。核对序列化引用与两支资源的 GUID，检查场景差异只有这两处引用。
- [x] 1.2 将 `H4V06BridgeSetup.cs` 的 V06 默认路径指向同一 `V06_final.mp4`，核对工具默认值与场景配置一致。

## 2. Unity Editor 手动验收

- [x] 2.1 从正式 `PostOffice` 菜单按 Play，观察 V00 最终版完整播放约 45.233 秒，听到片内音轨，自然结束后直接进入 S01 首封信教程。走到第一章最终落印，观察 V06 最终版完整播放约 14.483 秒并有音轨，随后只交接一次 S06。用 16:9 和非 16:9 窗口核对原比例、片内黑框及占位 UI。手动检查视频暂停和恢复、已有开发跳过及重开后的清理，记录实际验收结果和任何解码／音轨问题。

验收记录（2026-11-23）：用户确认本次 Unity Editor 手动验收通过。

## 改动文件供审核

- `Assets/Scenes/PostOffice.unity`
- `Assets/Editor/PostOffice/H4V06BridgeSetup.cs`
