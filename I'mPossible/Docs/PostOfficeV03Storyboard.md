# V03 East 3rd 故事板

2026-10-30 第14批接缝：出门→V03、留下工作→V04，默认先0.6秒渐黑、黑底停留0.25秒再开始原完整视频。正式V03自然结束／开发跳过时保留当前末帧并渐黑，再停留0.25秒接V04，不闪回邮局。参数在H3 Chapter Flow的PostOfficeChapterVideoController → Video entry transitions调整；V04→S04的Monday准备保持。暂停冻结、中断清理；本批不修改片源、场景摆放或旧回退节奏。


2026-10-30 当前优先级：正式Assets/PostOffice/Video/V03.mp4已交付，本批在refine-postoffice-chapter-one-experience中优先接入，实际约15.042秒及自身音轨。下文20秒静图节奏保留为缺源／解码失败的回退与历史制作记录，正式播放时不叠占位文字；新接入与复查见ChapterOneFormalVideos.md，不据正式短片长宣称旧全稿验收。

## 对应游戏流程

GameDesign S02.4a：V02 后玩家起身出门，选择跟随 Emilia → V03，远远看她找到收件人 → S03／V04。坐椅留下仍走原自动分信和消息，直接进入 V04。临时试玩结束卡仍在 V05 完整结束后出现。

本次完整 script 明确无对白。动作由故事板表达，不增加下方动作说明、对白、旁白、配音或音乐；沿用进入异地点后释放邮局房间声的行为。本批未交付室外录音。

## 图片节奏

| 原图 | 时间 | 停留 | 表现 |
| --- | --- | --- | --- |
| V03/01.png | 0–2 秒 | 2 秒 | 邮局空桌，短过渡 |
| V03/02.png | 2–6 秒 | 4 秒 | 临时住宅远景，Emilia 走近 |
| V03/03.png | 6–10 秒 | 4 秒 | Emilia 在居民面前停下 |
| V03/04.png | 10–15 秒 | 5 秒 | 看信封，确认收件人 |
| V03/05.png | 15–20 秒 | 5 秒 | Emilia 回头，小幅挥手 |

18–20 秒最后一图沿用原两秒渐隐到黑色过渡，20 秒后进入原 V04。原图为静态画面，不声称已实现人物读名字、点头或挥手的连续动画。01 实际为邮局画面，Henry 已确认作为两秒过渡；这是对旧镜头表细分节奏的覆盖，总时长与无对白保持。

## 挂载与调时

已通过 Editor 配置后无需手动挂脚本。

- `PostOfficeChapterVideoController` 的 **Optional V03 storyboard** 保存 `V03Storyboard` 和专用 RawImage 引用；该组件位于现有 H3 Chapter Flow 下。
- 图片对象名为 **V03 Storyboard**，位于该组件所引用的 `presenter.panel` 下；编辑态隐藏，运行时 V03 才显示。RawImage 关闭 Raycast Target，AspectRatioFitter 使用 Fit In Parent，源图片保持完整比例。
- 时间轨：`Assets/PostOffice/H3/V03Storyboard.asset`。每段的 Start／End 必须连续，从 0 覆盖到 20 秒，图片非空且 Aspect Ratio 大于 0。修改受控资源前按项目规则 checkout。
- 菜单 **ImPossible → PostOffice → Configure V03 storyboard** 可重新配置默认五图节奏。它只在已打开 PostOffice、非 Play 且目标文件可写时执行；先用 P4 CLI 核对已 checkout。重复执行复用同一图片对象和配置资产，会恢复上述默认节奏。
- 缺时间轨、图片或显示引用时，安全回退原 V03 编号占位和 20 秒流程；不添加跳过／继续按钮。

## Unity 验证

1. 在 PostOffice 从 V02 后的选择阶段起身、走向原门口。应进入 V03，按表中顺序自动换图，不能移动或与桌面交互，没有旧 V03 编号／进度和新增字幕。
2. 观察第 05 张在第 18 秒开始渐隐，第 20 秒进入原 V04；V04 的字幕、道具和后续流程正常。选择留下时应只看到原工作／消息，再进入 V04，不出现本次图片。
3. 用 16:9 和较窄 Game 画幅观察：图片完整、比例正确，允许黑边，不拉伸或裁切。
4. 在首图、中图和末图分别 Restart。新局不残留图片，旧播放不推进新局；再次跟随仍能正常播放。

## 本轮文件

- Edit：`Assets/Scripts/PostOffice/H3/PostOfficeChapterVideoController.cs`、`Assets/Scenes/PostOffice.unity` 及 `refine-postoffice-experience` 四份规划。
- Add：`Assets/Editor/PostOffice/V03StoryboardSetup.cs`／`.meta`、`Assets/PostOffice/H3/V03Storyboard.asset`／`.meta`、本文。
- 原五张 PNG 与其 Importer、V02、本地化、原 V03／V04 定义、Kx 和共享实现保持。

## 2026-10-08 授权验证结果

Unity 6000.3.23f1 编译通过；V03 专项 Play 的 30 项检查通过，完整自然播放实测 **20.003 秒**。五图换图点约为 0.011／2.004／6.001／10.002／15.000 秒，第 19.001 秒最后一图 alpha 约 0.500。实际 16:9 和 16:10 Game 画幅均保持源比例且完整显示。

Follow 自然结束接 V04，原 V04 对白、道具与 55 秒定义恢复；Stay 通过原分支接口直接接 V04，不出现 V03 图片或提前试玩卡。首／中／末图 Restart、旧票据拒绝、取消／禁用、缺轨道／缺图／未绑定显示回退、重复进入与章节取消均通过。现有邮局房间在进入 Follow 后沿用原 0.4 秒释放淡出，随后三路邮局源停止；本次没有新增室外录音。

V03 自身采用自然计时；进入本段的准备跳过已验收 V00／S01，并快进 V02，Stay 工作和 V04 字幕／道具窗口使用有效阶段或时钟准备，不将其写成完整主线自然游玩。V05 试玩接管逻辑本轮保留，未重复上一轮完整星期／V05／街区切换测试。

首次辅助脚本误把场景未绑定的可选 progress 当作必需引用，导致辅助脚本空引用；已修正验证脚本并保留原始诊断，未因此改游戏实现。缺图测试产生一条预期回退 Warning；最终 Console 新增错误为 0。30 项有效结果和截图索引见本地 `Library/CodexV03StoryboardValidation/verification.md`。

已退出 Play，恢复动态输入、后台关闭、Time Scale 1 和原 Game View；无临时设备，图片编辑态隐藏且纹理为空，PostOffice 未标记脏，文件哈希与挂载保存后相同。121 份保护文件与本轮起点一致，场景原物件几何未变化；新增五份文件均已 P4 Add，提交由 Henry 审核执行。

本轮未运行 Player 构建，未推进暂停 H3 的任务。图片为静态故事板，最终节奏／美术观感仍可由 Henry 在上述短流程确认；原声音任务 6.2 的最终响度／循环接缝仍由 Henry／Sound Designer 试听。
