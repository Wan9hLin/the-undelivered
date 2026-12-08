## Context

动机与范围见 proposal.md。当前 Unity 为 `6000.3.23f1`，沿用现有 uGUI／TMP、Input System 和 PlayerControlGate。

Ch2 的 `DistrictDeliveryHub.BeginEntry` 持有 All 输入租约并释放光标，当前只有 Waiting／Docking；`Q1DeliveryController` 在 Hub 结束前保持 Inactive。`DistrictStampedLetterInspectionController` 又要求剧情空闲、没有其他租约、打开前光标锁定，因此不能仅放开数字键就实现教学。Hub 的显隐也会在读信时自动隐藏。

Ch3 的 `Chapter3Foundation.CanExplore` 要求没有控制占用，`Chapter3LetterInspection` 只在 CanExplore 时打开，Hub 也仅在可探索且未读信时显示。现有 `continueButton` 是暂停菜单继续按钮，教学 Next 必须使用独立引用。Ch3 Restart 使用本章 generation，保留 Ch2 会话。

`CompactDistrictDemoController` 同时承担 Q1-only、暂停、片段配置和开发预览；`EnabledFor` 被 Q1、Q2 和双任务交接引用，不能以移除整个组件代替移除模式。

## Goals / Non-Goals

**Goals:**

- 两章共享教学阶段与居中／停靠行为，各自使用原有读信控制器及场景 Hub。
- 教学只接受本章当前指定信件的真实打开与玩家关闭，正常剧情互斥规则仍有效。
- 检查时 Hub 平滑淡出、收起后淡入并保留原布局；教学开启时仅在成功停靠后交还探索。Ch2 与 Ch3 各自由本章控制脚本的默认开启开关选择教学或直接探索，互不影响。
- 清除 Q1-only 配置、抑制 Q2 及单任务自动收尾的分支，保留暂停等现有能力。

**Non-Goals:**

- 不增加翻面／阅读时长门槛、业务已读标志、教学存档或任务进度补写。
- 不修改信封内容、模型摆放、Q1／Q2 内部任务合同、Ch3 九句对白／便签／结局。
- 不新增玩家运行中设置菜单；两章各自的 tut 开关在新入口／显式重开采样，不与媒体跳过、Q1-only 或另一章的开关共用。

## Decisions

### 1. 用同一套教学阶段和展示逻辑适配两章

从现有 Hub 开场提取或复用小型共用教学辅助，负责顺序、提示、Next 可见性和保存布局的居中／停靠；章节适配只提供 Hub、指定信件列表、真实检查入口、输入上下文和完成回调。Ch2 列表为 Q1／RoseBadge；Ch3 列表只有 BlueHouseLetter。避免复制两套独立计数逻辑，也不把 Ch3 接入街区 DeliveryTaskId 或任务状态。

阶段为：WaitingOpen(i) → WaitingClose(i) → 下一封 WaitingOpen，或 ReadyNext → Docking → Finished。Next 在 ReadyNext 前完全隐藏。只在“成功展示当前指定信件”时记录打开；只在该信由玩家同键或有效信外点击关闭后推进。键位按下沿触发；错序编号直接忽略，按住不反复开关，不能通过切到另一封信模拟收起。ReadyNext 与 Docking 阶段不再重新打开教学信件，普通查看在停靠后恢复。

提示建议复用两章文本格式：`Press {0} to open the letter and inspect it.`／`按 {0} 打开信件进行检查。`；打开后沿用已有翻面与同键收起提示。Next 继续使用现有本地化键。无需新增翻面成功条件。

替代方案：在每个 Update 中只看 IsOpen 从 true 变 false，无法区分重开／禁用／引用丢失，容易把清理当作完成，故不采用。

### 2. 为教学提供窄范围的检查授权，世界始终锁定

教学控制者保有自身输入占用。两章检查控制器增加明确教学上下文，校验同场景、当前入口 token／generation、当前指定信件、未暂停、无额外剧情／错误／切场景占用后，才允许越过“开场自身租约”“正常探索光标状态”“Ch2 Inactive／Ch3 CanExplore”这几项冲突。只豁免属于当前教学的占用，不更改普通 TryOpen 的剧情资格，不临时把整个世界标成可探索。

检查期间保留读信自身租约；关闭只释放该租约，教学仍持锁。Next 到位完成才释放教学租约并恢复正常探索光标。Ch2 的 Q1／Q2 世界选择、洗衣店提醒及双任务出口不在练习中启动。tut 开启时，现有提醒仍以实际 Next 确认为起点，不以读信练习开始替代；关闭 tut 的直接探索分支不伪造 Next 确认事件。

真实打开／玩家关闭通过带原因及信件身份的通知或等价回调传递。系统 Close、切换、重开、失效、禁用与离场只取消，不推进教程；打开资源失败保持本步骤并报告具体缺项，不能自动显示 Next。沿用现有菜单重开／离场恢复能力。

替代方案：教学时先释放 All 租约或强行设置 Q1 搜索／Ch3 可探索，会开放移动和任务输入，故不采用。

### 3. 两章信件检查共用平滑淡出／淡入

教学阶段由教学控制者拥有 Hub 布局；打开信件时同一 Hub 用约 0.25 秒 SmoothStep 缓入缓出平滑淡至透明，收起后从当前透明度平滑恢复。Ch2 双卡和 Ch3 单卡、教学与普通探索查看共用这一过渡。过渡只修改 CanvasGroup.alpha，不更改 RectTransform、激活状态或 Canvas 渲染模式；快速开关时从当前透明度反向过渡，不归零或突然设为一。教学状态刷新不得覆盖过渡中的 alpha。Hub 的 CanvasGroup、文本及预览不拦截射线；只有实际出现的 Next 接受点击。信封及提示保持原有可读性，不移动用户房屋、玩家或 NPC。

布局保存本章 Hub 原 anchoredPosition／localScale，居中按可见内容中心，停靠结束回到该保存布局。Ch2 沿用当前约 0.6 秒平滑停靠；Ch3 使用相同表现。下一帧正常显隐逻辑不得把教学布局覆盖回角落。普通探索读信仍隐藏角落 Hub。暂停菜单仍覆盖教学，底层不响应。

2026-11-13 用户将先前“信封显示在可见 Hub 前方”的决定更新为打开信件时隐藏 Hub，要求过渡自然。本次移除相机空间 Canvas 临时切换，沿用原 Overlay Canvas。暂停不累计渐变时间；剧情、截图、失效和禁用等必要硬隐藏不被读信渐变拖延，避免截图残影或离场残留。实际视觉、不同画幅和暂停显示仍列入用户手动验收。

### 4. 两章各自由控制脚本管理独立 tut 开关与生命周期

在 Ch2 的 `Q1DeliveryController` 增加序列化 `enableTutorial = true`（Inspector 标明 Tutorial／Tut），在 `Ch2_Dev` 显式保存为 true。现有导览／淡入结束后、开始 Hub 前读取本次入口的设置：true 走双封教学与停靠，false 直接调用正常探索恢复路径、显示保存的角落 Hub，既不居中放大也不显示 Next、不播放停靠、不获取教学输入租约、不等待教学专用引用。保留入口有效性和单次回调保护，不把直接探索报告为已执行练习，也不补写任务状态。

在 `Chapter3Foundation` 增加序列化 `enableTutorial = true`（Inspector 标明 Tutorial／Tut），并在 `Ch3_Dev` 显式保存为 true。开始本章或 RestartChapter 后读取设置：true 启动单封信教学，false 直接恢复既有探索和角落 Hub，不显示 Next，也不等待教学引用。使用单独 tutorialNextButton，不能复用暂停菜单 continueButton。

正式 Ch2 → Ch3 和独立 Ch3 开发入口均走同一本章决策。教学不清空 Ch2 会话；不在转场前要求检查。Pause／Resume 保留步骤、信封与停靠进度；Restart／禁用／离场先使旧 generation 失效再清理，只有新入口可以重新开始。完成状态仅属本次入口；两章开关独立，不把 Ch2 教学完成或 tut 关闭解释为 Ch3 自动跳过。Ch2 显式重开也重新读取本章设置，关闭时保持直接探索，开启时重新从第一封开始。

替代方案：在读信脚本临时加开关只隐藏提示，不能阻止探索或统一正式入口／重开，故不采用。

### 5. 删除 Q1-only 分支，保留承载暂停的组件身份

删除 demoEnabled／DemoEnabled／EnabledFor 和 Hub 的 demoOnlyQ1／SetDemoOnlyQ1 的模式用途及对应调用。清理 Q1-only 事件订阅、5＋5 秒计时状态、Q2 的禁止条件和双任务出口的 demo 抑制；Q1 的完成后离开回屋沿用完整双任务路径。旧序列化值即使为 true，也不能重新隐藏 Q2 或触发自动暂停。

保留现有脚本文件与组件身份，避免无关 GUID／场景引用迁移；`CompactDistrictDemoController` 继续承担 Tab 暂停、时钟、已有媒体开关和预览。更新 `ChapterTwo1026SceneSetup` 等直接引用已删除字段的配置工具，不能因使用旧工具恢复单任务模式。新教学 UI 必须随场景保存；若使用 Editor 配置，工具只改所属 UI 与绑定且可重复运行。

## Risks / Trade-offs

- [教学自有租约让检查仍被拒绝，或豁免过宽开放世界] → 显式区分当前教学与其他 owner，并验证所有 WaitingOpen／WaitingClose 阶段移动、环顾、E 都不能触发。
- [关闭第二封的同次点击落到刚出现的 Next] → 延用输入消耗与释放后重新按下门槛；Next 只接受出现后新的完整有效点击，菜单和动画点击不穿透。
- [渐变残留或刷新重新显示 Hub] → 两章统一渐变状态，教学刷新不写 alpha；检查快速开关的反向过渡、截图即时清理及两种语言／画幅的可读性。
- [失效或重开被算成完成] → 关闭原因、入口 token／generation 与当前信件共同验证，取消不发正常完成回调。
- [删除 Demo 误删暂停或开发预览] → 保留组件身份和独立开关；手动验证 Tab、开发开场跳过与已有独立结尾预览。
- [另一活跃 change 到达 Ch3 后直接释放控制] → 本章教学持有自身占用，交接方只完成场景到达；验收区分“已到达 Ch3”与“已完成默认教学后探索”。

## Migration Plan

实施前确认目标已有文件已 checkout；本阶段仅规划。先建立共用教学及检查回调，再接 Ch2 开关与双封适配，接 Ch3 开关和单封适配，最后清理 Q1-only 引用与保存相关场景／文本。移除旧模式时同步脚本与场景工具，避免字段悬空。

验证使用 tasks.md 的 Unity Editor 手动步骤，不由代理主动运行编译、自动化测试或构建。交付列出新建／修改文件与未验证项，用户审核并提交。若需要撤销本批，按用户审核的 Perforce 改动集恢复脚本和场景；Ch2 与 Ch3 均可在进入／重开前取消各自 tut 勾选以直接探索；这不改变原有开场媒体配置，也不重新启用 Q1-only。
