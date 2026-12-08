# PostOffice 暂停页

游戏中按Esc打开暂停页，再次Esc或点击Resume恢复；Quit在Player退出程序，在Unity Editor只停止Play。开始页显示与实际出街区Loading期间不叠加暂停页。界面暗化当前画面，只有Resume／Quit两个按钮，沿用现有Alegreya字体与开始页按钮风格。

PostOfficePauseMenu在剧情与交互之前处理Esc，取得独立控制租约并冻结游戏时间、音频和视频；恢复原时间缩放、音频设置及原本正在播放的视频，不重开当前段落。当前读信／手机、自动分信、镜头和S10感谢／回菜单等待保留。Esc不同时关闭信或推进下层交互。Restart／禁用／场景卸载释放自有占用，避免影响下一局或街区。

配置沿用 `ImPossible > PostOffice > Configure Start Menu`，现在同时配置开始页和暂停页；需先checkout场景，Edit Mode运行并保存，重复执行不增加组件或EventSystem。开发直达和正式S10到达优先级保持。S01纸鹤独立计时及视频超时计时已适配暂停。

手动核对：分别在游戏桌面、读信、手机、走动、自动演出、正式视频与S10结尾按Esc，停留后检查画面／声音／计时冻结；用两种方式恢复，当前状态应继续而不跳过。视频暂停超过15秒后仍应正常续播，无占位回退。测试开始页／Loading、重复开关、Restart和Quit。运行时出现暂停后，Quit不应关闭Unity编辑器。

2026-11-12验收：Unity 6000.3.23f1编译0错误／0警告，十组最终Play共103531次逐帧断言通过，包含13段完整状态冻结检查。V00实际暂停16.2秒后继续原播放，无超时回退；读信拿起／阅读、纸鹤回正／下落、周一工作／周二转镜头／周五手机、S06对话与行走、S10工作／渐黑／感谢返回均保持暂停状态。重复Esc不累积租约，Restart／禁用／卸载清理通过；雨声PCM游标保持70225不变、DSP时间差0，Resume后继续；真实点击Quit退出Editor Play。16:9／16:10截图已目视核对。未构建Player，Player的Application.Quit仅静态核对。

方法界限：实际影片验证在激活并刷新的Game视图完成，早期后台未起播探针另存，不作为最终通过记录。S06与Loading采用现有阶段边界的定向准备，清理从开发跳过进入的桌面验证；不冒称从V00重跑整个故事或Kx。十组为Video／Letter／Crane／WeekPhone／S06／Ending／Cleanup／Unload／Audio／Quit。证据在实际`Library/CodexPostOfficePause_20261112/verification.md`。

当前已恢复原S10／Later直达与4K视图。场景已保存，相比开工作者副本只增加暂停组件与引用；3333个原Transform、11路音源配置及437份保护文件保持。共享动态字体缓存本轮字节未变，仍按此前决定保留本地、排除change提交。未构建、提交或归档。

本批改动文件：

- 新增 `Assets/Scripts/PostOffice/Common/PostOfficePauseMenu.cs`、对应`.meta`、本说明`Docs/PostOfficePauseMenu.md`（三项Add）。
- 修改 `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`、`S1VideoPlayback.cs`：纸鹤独立等待及视频暂停看门狗适配。
- 更新既有Add的 `Assets/Editor/PostOffice/PostOfficeStartMenuSetup.cs` 与 `Docs/PostOfficeStartMenu.md`；修改已Edit的 `Assets/Scenes/PostOffice.unity`，配置暂停组件。
- 更新本change的proposal／design／tasks及`specs/postoffice-chapter-one-flow/spec.md`，保留原71项，当前74/74；S10增量spec及已归档H5不改。
