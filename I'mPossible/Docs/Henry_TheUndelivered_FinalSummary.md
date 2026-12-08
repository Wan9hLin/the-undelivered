---
title: "The Undelivered｜Henry 王鹤霖最终项目档案"
type: "团队游戏项目｜求职与作品集事实底稿"
project_code: "I'mPossible"
period: { start: "2026-08", end: "2026-12" }
status: "项目开发完成，Henry 于 2026-12-07 确认"
engine: "Unity 6.3，6000.3.23f1（09d2ecc7fb28）"
render_pipeline: "Universal Render Pipeline 17.3.0，PC_RPAsset"
language: { programming: "C#", game_text_verified: ["English", "简体中文"], voice_verified: "英语" }
platform: "Windows PC，键盘与鼠标"
team:
  size: 5
  members:
    - "Helin (Henry) Wang／王鹤霖：Gameplay Programmer，邮局玩法、叙事流程、共用能力整合"
    - "Kexiang (KX) Shuai：Programmer，街区、投递、码头与章节发送端，启动材料另列 Co-Producer"
    - "Jung Hwan (Felix) Choi：UI/UX、故事与叙事、场内演出，与 Ivy 共同呈现美术方向"
    - "Nanqing (Ivy) Hu：美术，参与视觉与环境制作、共同呈现美术方向"
    - "Zhimiao (Sun) Sun：Producer、Video Producer、Sound Designer"
my_role: "Gameplay Programmer — Post Office Gameplay, Narrative Systems & Integration"
course:
  institution: "Carnegie Mellon University, Entertainment Technology Center"
  project: "Fall 2026 ETC Interdisciplinary Project，团队项目 I’mPossible，作品 The Undelivered"
  instructors: ["Charles Johnson", "Drew Davidson"]
  course_number: null
  client_or_sponsor: null
tags: [Unity, CSharp, GameplayProgramming, NarrativeSystems, Timeline, AudioIntegration, OpenSpec, Perforce]
links:
  project_website: "https://projects.etc.cmu.edu/im-possible/"
  university_listing: "https://etc.cmu.edu/our-work/projects/finder/impossible"
  festival_listing: "https://festival.etc.cmu.edu/floor-3/"
  official_media: "https://projects.etc.cmu.edu/im-possible/media/"
  henry_personal_website: "https://www.henrywang.online/"
  project_portfolio_case_study: null
  gameplay_video: null
  public_build_download: null
  itch_io: null
  public_source_repository: null
evidence_cutoff: "2026-12-07"
---

# The Undelivered｜Henry 王鹤霖最终项目总结

## 1. 项目概况（最终版）

玩家扮演处理退信的邮局职员 Bodhi。他习惯把信分对、把工作做完，也习惯把重要的事推到「以后」。未婚妻 Emilia 去世后，他带着她留下的信走出办公室，寻找地址背后的收件人。作品用检查、盖章、送信和是否搭船这些可执行的动作，讨论一个人愿意把时间留给谁。街区里的老放映员 **Henry 是虚构 NPC**，与程序员王鹤霖无关。[ETC 项目介绍](https://etc.cmu.edu/our-work/projects/finder/impossible)

**最终游玩路线**为 `PostOffice` 的开场、分信、工作周和取包 → `Ch2_Dev_withNPCs` 的两项街区投递 → `Ch3_Dev_withNPCs` 的蓝屋与码头选择 → 返回同一个 `PostOffice` 播放对应 S10 尾声 → 致谢后回开始页。三章、三个启用的 Unity 场景，邮局承担开场和结尾。设计编号把 S05／S06 列入第二章开头，两段实际上都在邮局播放，出门后才加载街区。Windows 键鼠版有可执行文件和外部试玩记录。设计目标约 **15 分钟**，原预算约 10 分钟互动与场内叙事、5 分钟视频。最终两路线完整通关的实测时长、最终发布包版本号及公开下载地址均**未找到，待 Henry 确认**。工程依据为 `ProjectSettings/EditorBuildSettings.asset`、`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md`、`../Builds/I'mPossible.exe`（本地文件日期 10-09）及 Mike 对 11 月两份 build 的反馈。

**公开与展示。** 团队官网、海报及项目介绍可公开查阅。团队记录了 Halves 展示和 10 月 31 日的两场试玩，2026 ETC Festival 官方节目单也列有本项目，地点为三楼 3105。现场实际接待人数和公开发行日期未找到，待 Henry 确认。启动材料 `Impact_Impossible__Game_Project_Kickoff.pdf` 第 1、17、36 页与 Final Presentation 可交叉核对课程和成员分工。团队访谈过 The School for Moral Ambition 的 Laura Clancy，正式客户或资金赞助关系未找到，待 Henry 确认。[团队周志](https://projects.etc.cmu.edu/im-possible/blog/) · [Festival 节目单](https://festival.etc.cmu.edu/floor-3/) · [团队与导师](https://projects.etc.cmu.edu/im-possible/team/)

**取证口径。** 按 Henry 的最终确认，DevPlan 各工作包按项目交付完成处理。以下以最终场景绑定、运行脚本和较晚的验收记录判断玩家实际看到的内容。旧方案、仍未勾选的测试和公开发布资格各自注明。本文未重新运行 Unity。仓内路径以 Unity 工程 `I'mPossible/` 为根，`../docs/` 是上一级设计目录。下文 `CL` 表示已提交的 Perforce changelist，日期均为 2026 年。

## 2. 最终完成范围表

### 2.1 开发工作包与叙事段落

| 工作包／段落 | 最终状态与日期依据 | 负责与交付 |
|---|---|---|
| H1 共用能力 | 10-01 归档 | Henry 复用 Kx 的会话、检查、对白和截图接口，补邮局适配、控制权管理与两个独立示例。 |
| H2／S01 邮局晨间 | 09-28 初版归档，11-24 交互定稿 | Henry 负责五封信的检查、正确盖章后自动飞篮、落篮计数和演出交接。Felix 提供场内演出。 |
| H3／S02 傍晚选择 | 10-29 归档，11-20 玩法修订归档 | Henry 接入 5:47 傍晚演出、首次起身、出门或坐回工作。留下可阅读 Emilia 的手机消息。 |
| H3／S03 晚餐 | 10-29 主流程归档，11-20 接缝修订归档 | Henry 让出门经 V03 再进 V04，留下直接进 V04，两路在晚餐合流。成片由团队制作。 |
| H3／S04 工作周 | 11-20 整合归档，11-24 打磨归档 | 正式 Review Week 每个工作日处理一封信，周五成绩页点击进周六或按 R 重玩。Felix 提供新版玩法和演出，Henry 合并邮局状态、手机、声音与 V05 出口。49 秒自动周是较早版本。 |
| K1 街区基础 | 09-25 归档 | Kx 建街区灰盒、通行路线和地点锚点，后续整合团队环境与 NPC。 |
| H4／S05 周日 | 11-03 基础归档，11-23 最终片源归档 | Henry 接最后盖章、V06 与 S06。曾用的 V07 空屋静帧已撤出正式路线。 |
| H4／S06 Emilia 的包 | 11-03 基础归档，11-24 交互修订归档 | Henry 实现主管谈话、起身、开包、逐封检查及收起三封信、自动开门与街区加载。 |
| K2／Q1 电影院 | 10-01 初版归档，11-20 正式场景复核 | Kx 主导洗衣店、便利店、坏信箱到老放映员的投递。Henry 负责后期对应配音及最终场景核验。 |
| K3／Q2 玫瑰石与 Hub | 10-30 任务归档，11-20 正式场景复核 | Kx 主导 Madeleine、Theo 的信与徽章。最终街区有两项可自由排序的主投递。 |
| K4／S07 章际转场 | 11-13 V08 接线归档，11-20 记录自然切章 | Kx 接双任务完成、V08 与第三章入口，Henry 在正式场景联合验收中复核。 |
| K5／S08 蓝屋与码头 | 11-11 至 11-12 归档，11-20 蓝屋修复验收 | Kx 主导旧址调查、岛屿线索、时刻表／售票员和费用便条，Henry 修复正式场景对白序列阻断开门。 |
| K5／S09-A、S09-B 最终选择 | 11-12 选择归档，11-27 视频交接验收 | Kx 负责首次有效选择锁定、分支发送与渡轮影片接线。搭船播 V10_A 再去 Worth Delivering，回家直接去 Later。Henry 对接邮局，处理影片字幕与画幅。旧 Noah／南站路线已替换。 |
| H5／S10 双尾声 | 11-10 基础、11-24 双结局归档，11-26 最终演出入库 | Henry 建参数入口、第五篮、分信状态、同事对白、声画和结束逻辑。Felix 的两条 Anim02 Timeline 接管正式版本画面，见第 3.3 节。 |
| H6、共同验收与发布配置 | 项目级完成由 Henry 于 12-07 确认 | H6 负责人为 Henry，共同验收由 Henry、Kx 和团队参与。可核实英中资源、同局状态、重开、Windows 试玩包及场景交接。退出进程后从磁盘续玩、全量语言验收和发布签核记录未找到，待 Henry 确认。 |

依据为 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md`、`../docs/undelivered-design-bible/` 下的 `04a_scenes_ch1.zh-CN.md`、`04b_scenes_ch2.zh-CN.md`、`04c_scenes_ch3_epilogue.zh-CN.md`、正式场景和下表对应 change。11-04 的旧个人档案 `../docs/The_Undelivered_Project_Profile_Henry.md` 可查早期分工，其当时未实施的 H5 已由后续交付取代。

### 2.2 OpenSpec 全部 change 索引

每行对应一份实际存在的 `tasks.md`。归档可按 `openspec/changes/archive/YYYY-MM-DD-<ID>/` 找回，活跃项在 `openspec/changes/<ID>/`。日期列默认是归档目录日期，进度为留存的已勾／总数。`†` 表示 CLI 还列出同名的无任务活动目录，进度只计归档一次。早期无署名 ID 按工作包、交接说明和归档 proposal 的 P4 提交人归类。标星的 Kx 归属为**（推断）**，专指该 change 的工程侧。

| 归档日／活动状态 | Change ID | 任务 | 负责人 | 交付内容 |
|---|---|---:|---|---|
| 09-25 | `add-json-localization-manager` | 8/8 | Kx＊ | JSON 文本目录、语言切换和回退。 |
| 09-25 | `build-k1-compact-district-graybox` | 12/12 | Kx | 街区灰盒、标牌与路线。 |
| 09-28 | `implement-postoffice-s1-opening` | 34/34 | Henry | 邮局晨间分信与纸鹤接缝。 |
| 09-30 | `refine-postoffice-s1-mail-sorting` | 17/17 | Henry | 检查、盖章、分信手感修订。 |
| 10-01 | `add-shared-session-state-and-capture` † | 11/11 | Kx | 同局状态和截图服务。 |
| 10-01 | `extract-shared-dialogue-presentation` † | 10/10 | Kx | 抽取通用对白播放与字幕。 |
| 10-01 | `extract-shared-world-inspection` † | 10/10 | Kx | 抽取通用物件检查。 |
| 10-01 | `implement-h1-shared-gameplay-foundation` | 28/28 | Henry | 共用能力的邮局适配和双场景示例。 |
| 10-01 | `implement-k2-q1-delivery` † | 15/15 | Kx | 首个街区投递任务。 |
| 10-02 | `add-delivery-letter-inspection` † | 8/8 | Kx＊ | 查看投递信件。 |
| 10-02 | `add-district-delivery-hub` † | 6/6 | Kx＊ | 街区投递 Hub。 |
| 10-02 | `enable-free-order-district-deliveries` † | 11/11 | Kx＊ | 任务可自由排序。 |
| 10-03 | `replace-q1-convenience-clue-with-theatre-sign` | 10/10 | Kx＊ | 用剧院招牌替换旧问路线索。 |
| 10-07 | `add-convenience-owner-entrance-animation` | 14/14 | Kx＊ | 便利店老板出场。 |
| 10-07 | `add-laundry-owner-interaction-animation` | 12/12 | Kx＊ | 洗衣店老板互动演出。 |
| 10-07 | `refine-district-delivery-hub-canvas` | 11/11 | Kx＊ | 调整投递 Hub 界面。 |
| 10-07 | `simplify-q1-door-collider-interactions` † | 10/10 | Kx＊ | 简化 Q1 门口交互碰撞。 |
| 10-08 | `add-compactdistrict-demo-controls` | 12/12 | Kx＊ | 街区独立演示控制。 |
| 10-23 | `add-q1-projectionist-interaction-animation` † | 21/21 | Kx＊ | 老放映员交信演出。 |
| 10-23 | `add-street-action-sounds` † | 19/19 | Kx＊ | 街区动作声音。 |
| 10-23 | `add-street-chapter-two-intro` † | 16/16 | Kx＊ | 章二街区开场导览。 |
| 10-26 | `refine-postoffice-experience` | 103/103 | Henry | 邮局玩法、桌面资产和声音打磨。 |
| 10-29 | `1029-replace-ch2-entry-memo-with-hub-intro` | 15/15 | Kx＊ | 以 Hub 引导替换章二入口便条。 |
| 10-29 | `implement-h3-postoffice-chapter-one` | 85/85 | Henry | 章一分支、工作周、V05 与出口。 |
| 10-30 | `1026-add-q2-rose-badge-delivery` † | 22/22 | Kx＊ | 玫瑰石徽章投递。 |
| 10-30 | `1026-expand-district-deliveries-to-four` † | 15/15 | Kx＊ | 收束为两项投递，ID 保留旧“四项”字样。 |
| 10-30 | `1026-rename-close-stamp-to-undelivered` † | 9/9 | Kx＊ | 玩家可见的 Close 改为 Undelivered。 |
| 10-30 | `1026-sync-q1-henry-clara-story` † | 12/12 | Kx＊ | 对齐老放映员 Henry 与 Clara 的故事。 |
| 10-30 | `1026-sync-q1-neighborhood-clues` † | 10/10 | Kx＊ | 同步邻里问路线索。 |
| 10-30 | `1028-refactor-ch2-letter-inspection` | 18/18 | Kx＊ | 改进街区读信与翻面。 |
| 10-30 | `1029-add-ch2-font-manager` | 10/10 | Kx＊ | 街区字体管理。 |
| 10-30 | `1030-add-ch2-camera-motion-and-reticle` | 20/20 | Kx＊ | 街区第一人称镜头与准星。 |
| 10-30 | `1030-add-ch2-ending-slideshow` | 18/18 | Kx＊ | 早期章末十图演出，后由 V08 接替。 |
| 10-30 | `1030-add-npc-dialogue-click-advance` | 13/13 | Kx＊ | 点击推进 NPC 对话。 |
| 10-30 | `1030-polish-dialogue-subtitles-and-player-label` | 7/7 | Kx＊ | 字幕与玩家说话人标记。 |
| 10-30 | `refine-postoffice-chapter-one-experience` | 13/13 | Henry／Kx | 手机阅读卡样式，Henry 提需求、Kx 归档。 |
| 11-03 | `1103-kx-add-player-sprint` | 5/5 | Kx | 街区冲刺。 |
| 11-03 | `1103-kx-allow-q1-knock-without-mailbox` | 9/9 | Kx | 放宽 Q1 敲门前置。 |
| 11-03 | `1103-kx-refine-ch2-npc-conversations` | 11/11 | Kx | 街区 NPC 对话修订。 |
| 11-03 | `1103-kx-toggle-letter-inspection` | 5/5 | Kx | 切换读信状态。 |
| 11-03 | `1103-kx-update-ch2-slide-subtitles` | 8/8 | Kx | 街区图片字幕修订。 |
| 11-03 | `implement-h4-postoffice-chapter-two-entry` | 41/41 | Henry | 主管、三信开包与街区入口。 |
| 11-06 | `1105-kx-street-world-interaction-tags` | 13/13 | Kx | 街区物件交互标记。 |
| 11-08 | `1108-kx-add-ch2-laundry-reminder` | 10/10 | Kx | 洗衣店提示。 |
| 11-08 | `1108-kx-add-ch2-tram-patrol` | 12/12 | Kx | 街区电车巡行。 |
| 11-10 | `1104-henry-implement-h5-postoffice-epilogue` | 50/50 | Henry | 独立 S10、入口参数与两套道具。 |
| 11-11 | `1109-kx-ch3-blue-house-investigation` | 8/8 | Kx | 蓝屋旧址调查。 |
| 11-11 | `1109-kx-ch3-ferry-cost-note` | 10/10 | Kx | 渡轮费用便条。 |
| 11-11 | `1109-kx-ch3-foundation` | 10/10 | Kx | 第三章运行基础。 |
| 11-11 | `1110-kx-improve-world-anchored-interaction-tags` | 17/17 | Kx | 世界空间交互提示。 |
| 11-12 | `1106-kx-optimize-town-colliders` † | 28/28 | Kx | 街区场景碰撞体整治。 |
| 11-12 | `1109-kx-ch3-dual-endings` | 11/11 | Kx | 码头双结局接线。 |
| 11-12 | `1109-kx-ch3-final-choice` | 10/10 | Kx | 最终选择锁定。 |
| 11-12 | `1109-kx-ch3-home-consequence-note` | 11/11 | Kx | 回家后果便条。 |
| 11-13 | `1112-kx-connect-ch2-ch3-placeholder` | 13/13 | Kx | 双任务后经 V08 加载第三章。 |
| 11-13 | `1112-kx-interactive-chapter-instructions` | 26/26 | Kx | 章节互动引导。 |
| 11-13 | `1113-kx-ch2-ch3-audio-manager` | 20/28 | Kx | 两章声音管理。8 项手动验收按原样留白。 |
| 11-13 | `refine-postoffice-chapter-one-experience` | 82/82 | Henry | 章一长线优化、菜单、暂停和视频衔接。 |
| 11-20 | `1113-henry-refine-postoffice-chapter-one-gameplay` | 28/28 | Henry | 合并场内演出与 Review Week、修复输入和场景接缝。 |
| 11-20 | `1113-henry-refine-postoffice-event-audio` | 22/22 | Henry | 邮局事件音和 Premiere 配音接入。 |
| 11-20 | `1119-henry-add-ch2-ch3-npc-voiceover` | 13/13 | Henry | 街区和码头逐句配音、修复正式蓝屋。 |
| 11-23 | `1123-henry-replace-postoffice-v00-v06` | 3/3 | Henry | 替换 V00 与 V06 最终片源。 |
| 11-24 | `1123-henry-polish-postoffice-experience` | 24/24 | Henry | 桌面道具、分信、跨日反馈和主管对白。 |
| 11-24 | `1124-henry-polish-s10-dual-endings` | 32/32 | Henry | 双尾声流程、四封交替投递、角色演出与混音。 |
| 11-24 | `1124-kx-add-interaction-hint-visibility-mode` | 6/6 | Kx | 交互提示显示模式。 |
| 11-27 | `1127-henry-remove-ferry-ending-subtitles` | 2/2 | Henry | 搭船影片关闭叠加字幕，保留音轨与结局交接。 |
| 实施中，11-20 有验收记录 | `1106-kx-add-ambient-npcs` | 15/28 | Kx，Henry 参与 | 街区人群。Henry 在本项完成两个正式场景的暂停一致性 9.1–9.2。 |
| 待 apply，单项完成日未找到 | `1109-kx-ch3-chapter-handoff` | 0/8 | Kx | 原跨章联验清单。正式 V08 接线及自然切章另有 11-13、11-20 的记录。 |
| 11-30 完成，待归档 | `1130-henry-add-missing-video-letterbox` | 7/7 | Henry | V00 满幅，V06 与 V10_A 仅上下黑边，两种画幅通过专项验收。 |

## 3. Henry 的贡献

### 3.1 邮局桌面与共用能力（截至 11-04 的基础）

Henry 把读信、可选翻面、盖章判定、触纸、飞篮和实际落篮拆成独立状态。任务只在邮件到达目标篮后计一次，错误印章可回弹重试。这套桌面行为能由玩家触发，也能被剧情调用。最终 S01 的五封信依次为 L01、L02、L03、L05、L08，正确盖章自动送篮，前两封承担教学。负责实现与接入的是 `Assets/Scripts/PostOffice/S1/{S1OpeningController,S1RunState}.cs` 和 `Assets/Scripts/PostOffice/Common/{PostOfficeMailDeck,PostOfficeAutomaticWork}.cs`。依据为 H2、`1123-henry-polish-postoffice-experience` 与 CL 335391。

H1 复用 Kx 的移动、检查、对白、状态和截图接口。Henry 增加邮局接入层、可分别释放的输入占用、同局段落切换和显式重开，交付两个示例场景供另一位程序独立接入。关键路径为 `Assets/Scripts/Shared/State/SharedGameSession.cs`、`Assets/Scripts/Shared/Interaction/PlayerControlGate.cs`、`Assets/Scenes/H1SharedGameplay{Sample,Continuation}.unity`。Kx 的基础见 CL 331473，Henry 的交付见 CL 331534、331570 和 `Docs/H1SharedGameplayHandoff.md`。

### 3.2 把可玩流程与团队演出接在一起

Henry 负责让第五封落篮、`8:43 a.m.` 时间卡、V01 → Anim01 → V02、首次起身构成同场景内的一次连续交接。进入演出时交出镜头和输入并处理已有音源，退出后恢复正确的可交互阶段。S02 的出门／留下分支在晚餐合流。S06 用主管两句对白、黑场起身、三封信逐封收走和开门替代早期储物柜流程。关键实现为 `Assets/InGameAnimation/Flow/InGameFlowBridge.cs`、`Assets/Scripts/PostOffice/H3/{PostOfficeS02Controller,PostOfficeChapterVideoController}.cs` 和 `Assets/Scripts/PostOffice/H4/PostOfficeS06Controller.cs`。Felix 提供场内动画及原桥接，Henry 将它们合进持续更新的正式场景。依据为 CL 339815、341373、341390 和 `Docs/H4SimplifiedS06.md`。

11 月的 S04 合并保留了玩家可起身、桌面物品、雨声和周五手机。Henry 将新版每天一封、笑／哭反馈、R 重玩和点击成绩页接周六合入原流程，修正周四反馈被换日遮掉、方便面挡章以及周五来电过晚。负责整合的代码集中于 `Assets/InGameAnimation/Week/Scripts/WeekGame*.cs`、`Assets/Scripts/PostOffice/H3/PostOfficeS04PhoneMessage.cs`。原版 WeekGame 及后续调整有 Felix 的提交，最终实现为协作成果。依据为 `1113-henry-refine-postoffice-chapter-one-gameplay`、`1123-henry-polish-postoffice-experience` 和 CL 341373、342729。

### 3.3 H5／S10 双结局与跨场景协议（11-04 后重点）

- **让选择随玩家进入下一场景。** Henry 提供 `LoadPostOfficeAtS10(ending, expectedGeneration)`，带入 `Later` 或 `WorthDeliver` 及当前局代次。普通入口仍能开新局，Editor 可以独立预览，正式请求优先且在邮局消费一次。Kx 管理码头选择、锁定与加载发送端。对应 `Assets/Scripts/PostOffice/H5/{PostOfficeS10Entry,PostOfficeS10Controller}.cs` 和 `Assets/Scripts/Chapter3/{Chapter3FinalChoice,Chapter3PostOfficeTransfer}.cs`。依据为 `Docs/H5PostOfficeEpilogue.md`、`../docs/Chapter3_DualEndings_Handoff.md`、CL 337173、338801。
- **让两条路线共用邮局，又有可见差别。** Henry 绑定互斥的便条、信堆和第五篮留信。11-24 验收的底层节拍为四封剧情信，依次「盖章进公篮 → 未盖章进第五篮 → 公篮 → 第五篮」。第 2、4 封实际落定后才显示相应留信。另预摆三封余信，Later 保持桌面，Worth 的工作逻辑可继续处理两封公篮信。负责该层的目录 `Assets/Scripts/PostOffice/H5/` 共 8 个运行脚本，另复用 S01 的邮件动作。依据为 `1124-henry-polish-s10-dual-endings` 第 11–13 批。
- **把人物、台词、镜头和结尾放在同一节奏上。** Henry 实现 Later 同事从右前方走近，等两次新篮投递与到位后说话，Bodhi 回答时同事保持待机，末句后点头。使用实际录音停顿组织说话人字幕，跳过第二个音频文件中重复的问句。Worth 无同事来访。两路共用桌钟、环境声渐出、黑场、致谢和回菜单。关键实现为 `PostOfficeS10Coworker.cs`、`PostOfficeS10Response.cs`、`PostOfficeS10EventAudio.cs` 和 `PostOfficeS10Ending.cs`，均在 H5 目录。依据为同一 change 第 5–10 批及录音复核记录。
- **最终画面的署名与时长。** Felix 在 CL 342848 提交 `Assets/InGameAnimation/Anim02/Scripts/Anim02Bridge.cs` 和两条 Anim02 Timeline。正式 `PostOffice.unity` 中 `replace: 1`，两条 Director 均已绑定。它们在 H5 的阶段、落篮与结束事件上播放手部、信件和镜头，沿用 H5 的对白、秒针和完成边界。Worth／Later 的 Timeline 固定时长分别为 **20／26 秒**，场景结尾淡黑配置为 **2 秒**。11-24 的「12 秒回拉＋3 秒渐黑」是 Henry 独立呈现层当时的验收值。归因时可写「实现两种尾声的玩法与交接，供最终场内演出复用」。依据为上述脚本、`TL_Anim02_Worth.playable`、`TL_Anim02_Later.playable` 和正式场景。

### 3.4 对白、声音与视频集成

Henry 将声音设计师在 Premiere 配好的 **28 个 WAV** 对齐到三条 Unity Timeline。V01 有 14 条对白、配乐和一次叹气，Anim01 有配乐，V02 有 11 条对白。保留既有 112 个音频片段，按演出暂时启用 MUSIC，在退出时恢复两层路由。还整合周二交谈、脚步与门声、周三循环雨雷、手机、S06 主管与开包、S10 秒针等事件声。路径为 `Assets/InGameAnimation/Anim01/Audio/CH1_SoundCues.json`、`Assets/Scripts/PostOffice/{H3/PostOfficeS04EventAudio,H4/PostOfficeS06EventAudio,H5/PostOfficeS10EventAudio}.cs`。依据为 `Docs/PostOfficeEventAudio.md`、`1113-henry-refine-postoffice-event-audio` 第 15 批和 CL 341498。Premiere 配音与配乐来自声音设计师，Henry 负责素材编辑、映射、混音接入和验证。11 月末又接入门外街声、起身、坐下、手机落桌四个 WAV，并为 Anim01 的喝咖啡动作复用 `WK_SFX_CupSip.wav`。可查 `Assets/Resources/Sounds/PostOffice_*.wav`、上述时间码清单及 `S1AudioFeedback.cs`。

Henry 还把六名互动 NPC 的 31 段配音和 Bodhi 的 20 段发言接入正式 Ch2／Ch3，按实际对话键、说话人和播放顺序核对音频，修正英中字幕，并移除缺录且可省略的蓝屋追问。共 51 段不同录音，Ch2 为 36 段、Ch3 为 15 段。素材在 `Assets/Resources/Sounds/NPCDialogue/`，逐句表在 `1119-henry-add-ch2-ch3-npc-voiceover/tasks.md`。任务逻辑属 Kx，配音表演不计为 Henry 贡献。依据为 CL 341584、341778。

### 3.5 操作一致性、工具与发布准备

Henry 接入开始页、Esc 暂停／恢复、视频暂停续播、开发起点与结尾返回菜单，并将两个正式外景的 Esc 行为与邮局对齐。维护可重复运行的 Editor 配置工具，把已有场景摆放、已有音源和团队正在替换的模型纳入检查。11 月末调整 V00／V06／渡轮影片在不同窗口比例下的显示。依据为 `Assets/Scripts/PostOffice/Common/{PostOfficeStartMenu,PostOfficePauseMenu}.cs`、`Assets/Scripts/PostOffice/S1/S1VideoPlayback.cs`、`Assets/Editor/PostOffice/`、CL 339308、343146 及 `1130-henry-add-missing-video-letterbox`。

## 4. AI 辅助开发流程

**OpenSpec 快照。** 基于 `openspec list --json`、全部活跃项的 status／apply instructions、归档任务文件及 P4 清单，得到以下结果。计数限于当前工程可追溯的记录。

| 指标 | 数值 | 口径 |
|---|---:|---|
| Change 总数 | 68 个不同 ID | 65 个不同归档 ID 加 3 个有任务且未归档的 ID。 |
| 归档 | 66 份 | `refine-postoffice-chapter-one-experience` 有两个日期的归档，均保留。 |
| CLI 活跃目录 | 20 个 | 1 个待 apply、1 个实施中、1 个完成待归档，另 17 个为同名历史残留，缺必需产物，状态 blocked。 |
| 有任务清单 | 69 份 | 66 份归档加 3 份活跃，与 `p4 files -e openspec/changes/.../tasks.md` 对上。 |
| 任务复选框 | 1,256 项，1,227 项已勾 | 归档 1,205／1,213，活跃 22／43。按各期留存任务计，同一功能可多轮出现。归档的 Kx 两章音频项明确保留 8 条未记录的人工验收。 |
| Henry 归属 | 16 份，571／571 项 | 15 份由 Henry 提交归档 proposal 的记录，加已完成的 1130。571 指这些清单内的工作项数量，含协作与验收。内含 9 个符合 `MMDD-henry-…` 的 ID、181 项，以及 7 份早期无个人前缀的记录、390 项。 |
| 明确的跨负责人贡献 | 另有 2 项 | Henry 完成 Kx 人群 change 的 9.1–9.2 暂停一致性。10-30 阅读卡为协作归档。两者均未并入 571 项。 |

**工作方式与证据。** Henry 把体验目标和反馈改写成有玩家可见结果的验收条件，确认范围后让 Codex 辅助拆解、实现和排错，再根据 Unity 记录或本人试玩决定是否接受。团队以 proposal、增量 spec、design、tasks 保存决定，完成后同步主规格并归档。`.agents/skills/impossible_dev/SKILL.md` 负责查询进度、选择 discuss／propose／apply／archive、独立确认实施或归档目标和规范命名，Perforce 的 checkout 与提交归属另由 `../AGENTS.md` 和 `openspec/config.yaml` 管理。

项目 skill 没有语义版本号。可复查的最终 Codex 入口为 **P4 修订 #2、CL 337021**，最初 #1 为 CL 329070，均由 Kx 提交，Henry 在 CL 336304 增加 Claude 端入口，并将流程用于邮局及双结局迭代。实证效果是可以从问题追到规划、改动、验收与归档，也能看出哪些测试未做。没有可归因的开发提速、节省工时或 AI 代码占比数据。证据还包括本机 Codex 聊天《实际开发》（`01a0cf6a-f325-73d3-a4a9-850735ab2f62`）、11-24 规格核对记录（`01a20f75-66d9-7983-a3ad-2f95676e4e17`）与团队 Final Presentation 的 Programming 讲稿。

## 5. 技术难点与解决

| 问题 | 原因 | Henry 的处理 | 有记录的结果 |
|---|---|---|---|
| S02 留下路线在黑屏前露出物件切换 | 阶段退出先复位手机、同事或桌面，遮罩稍后才盖住画面 | 在过渡开始时锁输入，待全黑再清理旧阶段并准备 V04 | 主动坐回和坐姿超时两入口均纳入逐帧验收，出门仍经 V03 汇入晚餐。见 `1113-henry-refine-postoffice-chapter-one-gameplay` 第 1–4 节。 |
| 从旧场景复制新演出会丢掉正式场景的玩法和声音 | 队友从较早版本分支制作，正式邮局已新增声音、手机、暂停和出口 | 选择性合并 Director 与演出对象，在现有流程边界接管相机和输入，重新绑定周事件音 | 三段演出在同一邮局运行，成绩页仍可 R 重玩，11-18 两轮 S04 检查共 64 项通过。见同一 change 第 6 批、CL 341373。 |
| Premiere 配音接入后，音乐可能仍静音或与原效果重叠 | 场景和全局管理器共用 Mixer，原 Timeline 已有大量动作音 | 按时间码只加新录音，以演出生命周期控制并恢复两层 MUSIC 状态 | 28 个新 WAV 接入，原 112 个片段与轨道序列化一致，86 项专项 Play 检查通过。见音频 change 第 15 批。 |
| 正式 Ch3 按 E 后蓝屋不开门 | 删除缺录追问后，复制出的 withNPCs 场景仍保留过时序列，运行校验在开门前拒绝交互 | 同步场景、生成器、运行检查、英中字幕和相关 VO 引用，用实际对白键比对 Dev 与正式场景 | 按 E 开门、NPC 出场、取消、重试均通过，八句结束后写入岛屿线索，售票员和时刻表均可继续。见配音 change 第 6 批及 11-20 验收。 |
| 同一邮局需兼容新游戏、两个尾声和 Editor 直达 | 跨场景加载与调试预览共用入口，重开和延迟回调可能消费旧选择 | Henry 在接收端检查本局代次、参数与一次性阶段票据，Kx 在发送端锁定首次选择，给演出暴露阶段与落篮事件 | 两条正式路线分别进入匹配尾声一次，预览不覆盖实参。Felix 随后直接订阅这些事件制作最终镜头。见 H5 第 19 批、双结局 change 第 5 批、CL 342848。 |

## 6. 测试与验证

**自动化套件。** 对 `Assets/Tests/` 的项目自有测试逐项计数，`Editor/S1RunStateTests.cs` 有 23 个展开后的 NUnit case，`Editor/LocalizationCatalogTests.cs` 有 6 个，合计 **29 个 EditMode case**，`PlayMode/LocalizedTMPTextPlayModeTests.cs` 有 **1 个 PlayMode case**。参数化测试按各条 TestCase 计数。10-29 H3 有 23/23 邮件状态 EditMode 通过记录。最终 revision 上同时执行全部 29＋1 的报告未找到，待 Henry 确认。

**Unity Editor 专项验证。** H3 归档记录 841 条运行检查，覆盖两路合流、暂停、重开等。11-20 双正式场景以临时站位和模拟键鼠检查 51 段 VO 的正确片段、监听器输出、分页和取消，并验证 V08 自然进入第三章。11-27 从码头最终选择开始的专项有 41 项，渡轮片自然播放约 82 秒，核对 4,848 帧、15 个旧字幕区间，并测试暂停和返回分支。11-30 又在 16:9／16:10 检查 V00、V06、V10_A，开发起点曾出现 V00 首帧解码超时，正式菜单入口及其重开复测通过。这些数值都是各次运行中的检查项或采样帧。来源为 H3、`1119-henry-add-ch2-ch3-npc-voiceover`、`1127-henry-remove-ferry-ending-subtitles`、`1130-henry-add-missing-video-letterbox` 的 `tasks.md`。

**玩家与评审反馈。**

| 日期 | 可核实的活动、人数范围与跟进 |
|---|---|
| 10-04 至 10-10 | 团队完成 Halves 展示。反馈表中至少一项标有 5 位教授提出，整场总人数未找到，待 Henry 确认。分信教学、输入一致性及演出接缝进入后续迭代。[团队周志](https://projects.etc.cmu.edu/im-possible/blog/) |
| 10-31 | 团队明确举办 **2 场试玩**，记录指引、寻路、对白长度、视听风格和视频接玩法的问题。本机留有 `TheUndelivered_Playtest_Bilingual_Notes_2026-10-31.docx` 作为带场说明。两场去重人数及完整通关数未找到，待 Henry 确认。[团队周志](https://projects.etc.cmu.edu/im-possible/blog/) |
| 11-19、11-20 | Mike Christel 留下连续两天、两个 build 的反馈，他在 11-20 版本中玩了两次，覆盖两个渡轮选项。团队 Soft 表有 **6 个具名反馈来源**。两次游玩属于同一个人，表中姓名也不能当作全项目玩家总数。来源为 Mike 的 Softs 邮件与团队内部 [Playtest 反馈表](https://docs.google.com/spreadsheets/d/1w2NOfUep0J5QcWs5ECBw1d-CWHY6g7Z1RyY95ynDiUU/edit#gid=1902901225)。 |

**可以直接对照的修改**包括错章提示统一为 Undelivered、时间卡显示 `8:43 a.m.`、去掉工作日标题句号、周五台灯亮场即开、降低方便面对印章的点击遮挡、周四反馈显示后才换日、正确盖章后自动入篮。Mike 提到两结局只换篮子难以区分，随后版本给两条路线不同人物行为与最终画面，具体制作决定还见 Henry 的开发记录。来源为 `1123-henry-polish-postoffice-experience`、`1124-henry-polish-s10-dual-endings` 和上述反馈表。

## 7. 可量化的事实

| 数值 | 可用于什么表述 | 来源 |
|---|---|---|
| 5 人、2 位程序 | 跨职能团队规模与程序分工 | ETC 项目名册、启动材料第 36 页、Final Presentation |
| 3 个正式场景、2 种结局 | 相同邮局既作开场也接收两种尾声 | `EditorBuildSettings.asset`、`PostOfficeS10Entry.cs` |
| 5 封开场信、4 个分类篮 | S01 完成边界，其中前 2 封有引导 | DevPlan H2、S01 主规格、11-24 邮局打磨 |
| 3 条章内 Timeline、28 个新增 WAV、112 个保留音频片段 | 从 Premiere 到 Unity 的接入范围 | 11-20 邮局音频归档第 15 批 |
| 6 名互动 NPC、51 段不同录音 | 31 段 NPC 与 20 段 Bodhi 的对白集成 | 11-20 配音归档与 `Assets/Resources/Sounds/NPCDialogue/` |
| 55 个邮局运行脚本、其中 H5 有 8 个，35 个邮局 Editor 脚本 | 工程目录规模，含多人协作与历次保留代码 | 分别递归计 `Assets/Scripts/PostOffice/`、其 `H5/` 子目录及 `Assets/Editor/PostOffice/` 中的 `.cs` |
| 66 份归档、40 个主规格目录、Henry 保守归属 16 份记录 | 规格与交付规模，详见第 4 节 | `openspec/changes/`、`openspec/specs/`、P4 文件历史 |
| 29 个 EditMode case、1 个 PlayMode case | 自有测试清单规模 | `Assets/Tests/Editor/` 与 `Assets/Tests/PlayMode/` |
| 20 秒／26 秒 | Worth／Later 最终 Anim02 Timeline 配置时长，不含渡轮前片或菜单 | `Assets/InGameAnimation/Anim02/TL_Anim02_{Worth,Later}.playable` |
| 590 → 0 个建筑 MeshCollider | Kx 的 Town 碰撞体整理记录。最终全游戏 FPS、P95 帧时间、内存和加载收益未找到，待 Henry 确认。 | `Docs/TownColliderOptimization.md` |

## 8. 时间线

| 日期 | 里程碑与依据 |
|---|---|
| 08-23 至 08-29 | ETC 秋季项目启动，探索 Moral Ambition，08-31 有 Henry 的首批 P4 提交 CL 324835／324836。[团队周志](https://projects.etc.cmu.edu/im-possible/blog/) |
| 08-30 至 09-19 | 团队访谈 Laura Clancy、确定受众，逐渐形成邮递员的互动叙事与低多边形方向。09-16 Henry 提交开发计划／设计文档 CL 328896、328899。[团队周志](https://projects.etc.cmu.edu/im-possible/blog/) |
| 09-21 至 10-01 | Kx 提交项目 skill，本地化、街区灰盒、S01 和 H1 相继归档。Henry 交付五封流程的前身与共用示例。见 CL 329070、330768、331570。 |
| 10-04 至 10-31 | Halves 展示，H2 邮局打磨和 H3 章一串场归档，街区范围收束为两项投递，10-31 完成两场试玩。见 CL 335391、335431、336439 和团队周志。 |
| 11-03 至 11-13 | H4 取包出门归档。Henry 从 11-04 规划 H5，11-10 归档独立尾声与参数接口，Kx 完成码头选择并接 V08，章一菜单、暂停及声音陆续整合。见 CL 336921、337173、338801、339308、339566。 |
| 11-18 至 11-20 | Henry 合并队友的三段场内演出与新版 Review Week，完成逐句 VO、蓝屋修复和两个正式场景核验。见 CL 341373、341498、341584、341778、341817。 |
| 11-23 至 11-27 | V00／V06 最终片源替换，邮局打磨和双尾声归档，Felix 提交最终双 Timeline，搭船片无字幕并自然接 Worth。见 CL 342193、342729、342848、342880。 |
| 11-30 至 12-07 | Henry 完成视频画幅与声音收尾（CL 343082、343146），12-03 仍有 Kx 的碰撞调整（CL 343859）。12-07 最终展示稿可查，Henry 确认开发完成。最终发行包签发日未找到，待 Henry 确认。 |

## 9. 对外信息

- **公开项目页、团队页与活动节目单**可以直接引用，可供招聘方核对项目、团队角色和展位。官网媒体页提供海报和团队照入口，核对时游戏视频栏显示 Coming soon。Henry 个人网站由团队页列出，专属项目案例页 URL 未找到，待 Henry 确认。[项目官网](https://projects.etc.cmu.edu/im-possible/) · [官方媒体](https://projects.etc.cmu.edu/im-possible/media/) · [Festival 展位](https://festival.etc.cmu.edu/floor-3/)
- **内部作品集候选素材**包括 `Library/CodexProgrammingGIF/Connecting-Gameplay-and-Cinematics.gif` 和同目录的 `Final-Choice-Ferry-Original.png`、`Final-Choice-Home-Original.png`。选用时应与 11-26 接入 Anim02 后的正式场景核对。公开转载这些文件、原始演出、角色模型、第三方资产、音乐或配音的授权未找到，待 Henry 确认。
- **源码、完整工程、构建与研究材料**在 Perforce 或团队共享空间中。公开源码许可、最终包分发许可、个人转发试玩邮件／参与者信息的同意记录均未找到，待 Henry 确认。内部 Slides 和反馈表只作为本档案的证据。对外介绍合作关系可写实际发生的访谈与指导。

## 10. 简历素材

**英文项目简介**

A first-person narrative game about a postal worker who follows undelivered letters back to the people behind them.

**英文 bullets（按岗位选用）**

- Built a first-person mail system that carries five letters from inspection through stamping to delivery.
- Connected three Unity Timeline sequences to live gameplay in one continuous post office scene.
- Developed two epilogues that consume the player's ferry choice once when the post office loads.
- Integrated 51 voiced lines for six NPCs and the player across two playable chapters.
- Mapped 28 audio files from Premiere to three Unity timelines while preserving 112 existing clips.
- Integrated a five-day sorting game with optional phone messages, replay, and a cinematic exit.
- Unified pause and resume across three scenes while preserving dialogue, video, and reading progress.
- Delivered two Unity sample scenes for shared input, dialogue, and session-state integration.

**中文 bullets**

- 负责邮局核心玩法，把五封信的检查、翻面、盖章、自动入篮与三段场内演出接成连续流程。
- 实现跨场景结局接收接口与两套邮局尾声状态，支持同局选择只消费一次，并向最终镜头提供阶段事件。
- 为正式街区与码头按字幕逐句接入 51 段配音，将 Premiere 的 28 个音频文件接入三段 Unity Timeline。
- 整合五日分信、三封取信及跨章暂停恢复，并交付两个可运行的共用系统接入示例。

## 11. 待 Henry 确认的清单

1. 最终 Windows 包文件名、构建日、对应 CL 或校验值、公开下载／itch.io／演示视频／个人案例页链接。
2. 两条路线完整通关的实测时间、样本数、是否含阅读和重玩时间，10-31 两场与其他场次的去重人数、Festival 实际参展与接待记录。
3. 正式课程号，客户或赞助合同关系，以及角色头衔如需与学校或个人简历完全一致时的写法。
4. H6 的磁盘检查点、退出进程后的恢复、全量语言与最后发布包验收范围，目标硬件上的 FPS、帧时间和内存基线。
5. 可公开的截图／GIF／录音、源代码和第三方资产许可，以及团队共享盘中成片和演示包的对外授权。

**复核入口。** 先看 `ProjectSettings/ProjectVersion.txt`、`ProjectSettings/GraphicsSettings.asset`、`ProjectSettings/EditorBuildSettings.asset`、`Packages/manifest.json` 和对应正式场景，再按第 2 节定位各 change 的 `proposal.md`、`design.md`、`specs/` 与 `tasks.md`。分工和版本沿革可与 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md`、`../docs/The_Undelivered_Project_Profile_Henry.md`、`Docs/H1SharedGameplayHandoff.md`、`Docs/H5PostOfficeEpilogue.md` 以及列出的 CL 交叉核对。团队身份与演示以 [ETC 官方条目](https://etc.cmu.edu/our-work/projects/finder/impossible)、[团队页](https://projects.etc.cmu.edu/im-possible/team/) 和内部 [最终展示稿](https://docs.google.com/presentation/d/1boED9IVDNAnPjoDkhnVUS3wJoita8BFu/edit) 为据。
