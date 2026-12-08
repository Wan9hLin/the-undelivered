## Why

Ch2 目前只把 Letter Inspection Hub 放大居中并显示 Next，玩家无需实际使用读信操作即可进入街区。本次按用户确认，把 Ch2 开场改为依次练习两封信的打开与关闭，Ch3 提供一致的单封蓝屋信教学，并移除已不需要的 Q1-only Demo 模式。

## What Changes

- Ch2 控制脚本增加可在 Inspector 保存的 tut 开关，默认勾选，与 Ch3 开关独立。开启时使用下述双封教学；关闭时在现有开场媒体结束后直接进入普通探索及角落 Hub，不显示居中教学、Next 或停靠动画。开关在进入本章／显式重开时读取，开场媒体仍由原有设置控制。
- tut 开启时，现有 Hub 放大居中后，隐藏 Next，先显示“按 1 打开第一封信进行检查”的引导。
- 第一封信真实打开并由玩家关闭后，才切换为“按 2 打开第二封信进行检查”；提前按 2 直接忽略。第二封同样完成打开与关闭后才显示 Next。
- 教学检查期间，同一份 Hub 保留居中放大的布局，打开信件时约 0.25 秒平滑淡出，收起后从当前透明度平滑淡入；保留现有信封查看、横向拖动翻面、同数字键及信外点击收起操作。完成条件仅为打开与关闭，不要求翻面、阅读计时或业务已读。
- 玩家点击 Next 后，沿用 Hub 缩小并移到左上角的动画，到位后开放街区探索。教学期间保持世界操作锁定并支持 Tab 暂停／继续；重开按本章 tut 设置重新进入教学或直接探索。
- Ch3 控制脚本增加可在 Inspector 保存的 tut 开关，默认勾选。开启时，现有单封蓝屋信 Hub 居中放大，读信时平滑淡出、收起后平滑淡入，玩家按 1 打开并关闭蓝屋信后才显示 Next；点击后缩小归位并开放探索。关闭 tut 时直接进入原有探索状态，不显示教学或 Next。开关在进入本章／显式重开时读取，不新增运行中设置界面。
- **BREAKING** 移除 Q1-only Demo 开关、只显示 Q1／屏蔽 Q2 的分支，以及 Q1 完成后约 5 秒回屋、再约 5 秒自动暂停的专属收尾。Ch2 统一使用两项投递，完成顺序仍由玩家选择；保留现有暂停、开发跳过开场和独立结尾预览能力。

### 设计依据、冲突与边界

- 已参考 [游戏设计 §4 S06、两封信查看与双任务规则](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K2／K3 与街区联调](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)及 [04b · S06／Q1／Q2](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)。受影响的是 Ch2 街区开场和 Q1／Q2 演示分支；S05 媒体与 S07 内容不改。
- 文档允许自由查看、不要求翻面，且目前保留 Q1-only。用户这次明确增加默认开启、可关闭的两次打开／关闭练习，并删除 Q1-only，优先采用本次决定；教学不替代真实任务线索或投递，也不改变双任务自由完成顺序。旧文档中的 Esc 收起描述与当前代码／主规格的同键或信外收起存在历史差异，本次沿用当前代码，不扩大为关闭键改造。引用文档本次不修改。
- Ch3 S08 对照 [游戏设计 §5 与 Ch3 开发任务 1／2／7](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)和 [04c §1／§2](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。文档原定 V08 后直接交还探索，本次用户确认默认先进行可关闭的 Ch3 教学；此变化发生在进入 Ch3 之后，不恢复 S07 视频前／转场前的物件检查门槛。
- 与活跃的 `1112-kx-connect-ch2-ch3-placeholder`／`1109-kx-ch3-chapter-handoff` 共享入口边界：Ch2 出口仍等待两项真实完成；到达 Ch3 后由 Ch3 控制者按 tut 设置决定教学或直接探索。旧 change 中“进入 Ch3 即可探索”在 tut 开启时须调整为“到达后教学，完成再探索”；不改它们的占位时长、媒体或场景加载实现，不重复建立交接组件。

## Capabilities

### New Capabilities

无。复用现有 Hub、信封检查和街区控制。

### Modified Capabilities

- `district-delivery-hub`：默认开启的 Ch2 tut 开关、关闭后直接探索；开启时依次练习 1／2 打开与关闭，教学检查保留居中 Hub，完成后显示 Next 并停靠；移除单卡模式。
- `delivery-letter-inspection`：允许受控教学在开场占用下查看当前指定信封，并区分玩家关闭、切换与系统清理；普通探索行为保持。
- `street-chapter-two-intro`：导览结束后按 Ch2 tut 分派；开启时教学并点击 Next、停靠后探索，关闭时直接探索。
- `compactdistrict-demo-controls`：移除 Q1-only 配置与自动收尾，保留街区暂停、恢复及已有场景操作。
- `free-order-district-deliveries`：统一两项投递，删除 Q1-only 世界任务范围。
- `q1-delivery`：入口按 Ch2 tut 决定等待交互教学或直接恢复进度；删除 Q1-only 定时回屋／自动暂停和其特写暂停特例，保留完整双任务行为。
- `rose-badge-delivery`：移除 Q1-only 对 Q2 交互的禁止，保留原资格与单目标选择。
- `ch3-gameplay-foundation`：默认开启的 tut 开关、单封信教学与探索交接、暂停和重开恢复。
- `ch3-blue-house-investigation`：教学期间允许查看蓝屋信；教学与普通查看均平滑隐藏／恢复 Hub，保留各自布局。

## Impact

- 脚本：`DistrictDeliveryHub`、`DistrictStampedLetterInspectionController`、`Q1DeliveryController`、`CompactDistrictDemoController`、`Q2DeliveryController`、`DistrictDeliveryHandoff`、`Chapter3Foundation`、`Chapter3LetterInspection`，以及必要的共用教学辅助与场景配置工具。`CompactDistrictDemoController` 同时承担暂停等能力，删除的是模式及其分支，不直接删除整个组件。
- Scene／UI：`Assets/Scenes/Ch2_Dev.unity` 的 tut 默认勾选值、教学提示、Next、检查组件引用及旧模式字段；`Assets/Scenes/Ch3_Dev.unity` 的 tut 默认值、同款提示及 Next。若旧街区开发场景仍引用相同模式，仅清理相关绑定。复用已保存 Hub 与真实场景信件；教学提示和信封须同时可读，Hub 不截获信封操作。
- 资源：新增 EN／ZH 教学提示文本键；无需新信封、材质、Prefab、媒体或音频。PostOffice、角色摆放、Ch3 调查／便签／结局行为不在改造范围。
- Unity 已核对为 `6000.3.23f1`；不升级 Editor／Package，不引入依赖，不变更构建配置。本次只新增 OpenSpec 规划产物；后续由用户在 Editor 手动验收，不要求代理运行编译、自动化测试或 Player 构建。
