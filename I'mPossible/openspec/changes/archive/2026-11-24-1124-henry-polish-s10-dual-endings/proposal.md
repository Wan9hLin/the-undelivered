## Why

正式第三章把渡轮选择带回同一间邮局。现在两种 S10 共用旧的同事问候、等待回头和长回拉，分类篮之外的结局节奏相同。本次让 Worth Delivering 收束于继续投信，让 Later 通过新对白表现 Bodhi 仍在拖延。

## What Changes

- 两条路线均保持上下黑框和自动镜头。第五篮标签与便条的亮场停留缩为约 2 秒，渐黑后切回玩家桌面视角，再渐亮。
- 两条路线按盖章入公篮、未盖章入第五篮、盖章入公篮、未盖章入第五篮的顺序处理四封剧情信。两个第五篮道具随各自实际落信依次显示。
- 两条路线从开场把三封旧版备用信放在剧情信下面。Worth Delivering 回拉时无声盖章、投递其中两封到公篮，最后一封留桌到全黑。Later 在对白和回拉时将三封备用信留在原位。
- 第五篮使用三种新信封贴图，沿用纸纹、手写地址和红色批注。两条路线共用第 2／4 封的两个样式，Worth Delivering 开场信堆顶层使用第三个样式。
- Worth Delivering 在第二封实际进入新篮后稍作停留，从桌面接入与 Later 共用的慢回拉和渐黑。结尾画面由桌面逐步展开到办公室。
- Later 从第一次实际落信到第五篮开始同事进场。四封都已投递且同事到位后立即开口，镜头同步对准。同事走停、讲话及聆听之间使用连续动画，字幕复用章一演出的彩色说话人名与白色正文。
- Later 同事在 Bodhi 整段应答期间保持站立待机，等他说完后轻点一次头，接入结尾回拉。
- 两条路线的开场时间卡统一到 S01 的 `8:43 a.m.` 样式。
- 两条路线从入场起低声播放秒针。回拉时秒针逐渐升回原音量，办公室背景和残余动作声渐出。全黑后致谢并回到开始页。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `postoffice-s10-epilogue` 规定 Worth Delivering 和 Later 各自的演出、配音、镜头与结束时机。

## Impact

- 涉及正式 `PostOffice` 内的 S10 同事走位与分信调度、镜头锚点、字幕、英中本地化、配音绑定及现有结束组件。素材复用现有办公室、同事动画、各结局篮内道具、秒针和用户导入的两段录音。Unity 版本为 6000.3.23f1。
- 项目设计和新版 H5 开发计划记录的是 `V10_A`／`V10_B` 各自直达片尾，历史 S10 另有转椅操作。正式工程已由 `Chapter3PostOfficeEndingReceiver` 和 `Chapter3PostOfficeTransfer` 将渡轮结局参数传给 S10。本次依用户确认细化这两段正式 S10 演出，沿用第三章的选择、分支参数和加载接口，范围止于 S10。
- 录音按项目中的 `Coworker_1.wav` 和 `Coworker_2.mp3` 规划，具体说话人、词句及停顿时间在挂载前听辨核对。

[游戏设计双结局](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md#6-双结局同一张桌子两种未来) · [开发计划 H5](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md) · [场景说明 S10](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md#s10--同一个早晨尾声)
