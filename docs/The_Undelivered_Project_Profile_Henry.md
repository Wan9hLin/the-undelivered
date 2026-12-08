---
title: "The Undelivered — 第一人称叙事游戏与可复用玩法系统"
type: "团队项目"
period: "2026 – Present（开始月份待补充）"
status: "进行中"
engine: "Unity 6（6000.3.23f1），URP"
language: "C#"
platform: "Windows PC，键盘与鼠标"
team: "跨职能团队；已确认程序分工为 Henry / Kx，团队总人数待补充"
role: "Gameplay Programmer / Narrative Systems & Technical Integration"
tags: [Unity, CSharp, GameplayProgramming, InteractiveNarrative, ReusableSystems, OpenSpec, AIAssistedDevelopment, AgentWorkflows, DeveloperTooling, Perforce]
links:
  demo: null
  repo: null
last_updated: 2026-11-04
---

# The Undelivered

## 概述

**The Undelivered** 是一款正在开发的第一人称叙事游戏，工程代号为 **I'mPossible**。玩家扮演未送达信件办公室的职员 Bodhi，在未婚妻 Emilia 去世后接手她尚未完成的投递，通过分信、检查物件、与人交流，以及停下、起身、回头等实际行为推进故事。游戏围绕“是否愿意为眼前的人停下来”展开，尽量让玩家的行动承担选择，而非依赖选项菜单或善恶评分。

项目采用低多边形美术，结合 Unity 场内玩法、角色演出、预渲染视频、故事板与字幕。整体设计包含办公室、紧凑街区和码头，目标体验约 15 分钟；这是设计目标，尚不能当作最终实测时长。我的主要职责是**办公室玩法、叙事流程和共用能力整合**，与负责街区、投递任务和码头内容的程序同伴 Kx 协作。

项目开发的一项重点是：**使用 OpenSpec 组织规范驱动的 AI 辅助开发**。我将故事需求和 playtest 反馈拆成可审查的规格、设计、任务及验收条件，再借助 Codex 等 AI 编程工具推进实现与排错，并通过 Unity 集成、运行验证和版本管理约束控制改动范围。团队还在 OpenSpec 之上共同搭建了项目定制的 **`impossible_dev` Agent Skill**，统一查询开发状态、选择工作流和确认目标 change，使项目规则能在后续 AI 协作中重复使用。项目强调可追溯的设计决策与可观察的游戏结果。

### 当前完成范围

| 范围 | 截至 2026-11-04 的状态 | 说明 |
| --- | --- | --- |
| 共用能力与交接示例 H1 | 已交付并归档 | 复用并适配现有团队接口，提供可独立运行的示例与接入说明。 |
| 邮局开场与分信 H2 / S01 | 已交付，持续优化 | 五封手动信、检查与盖章、飞篮、纸鹤、视频和自动工作段。 |
| 第一章串场 H3 / S02–S04 | 已交付，持续优化 | 起身／继续工作分支、手机消息、视频衔接、跨日演出及自动分信蒙太奇。 |
| 第二章办公室入口 H4 / S05–S06 | 按已确认的简化范围完成并归档 | V06／V07 接入、主管对话、开包、检查并收取三封信、出门加载街区。部分正式叙事素材待替换。 |
| 章一体验优化 | 当前任务记录 59/59 | 包含自动蒙太奇、声音、手机交互、主管对话框和黑框等多批次迭代；素材听感与最终内容验收有单独边界。 |
| 尾声 H5 / S10 | 已完成 proposal，实施尚未开始 | 规划第五篮、主动转椅和最终镜头，不作为已完成成果。 |
| 全局发布／最终素材／完整后续主线 | 尚未整体完成 | 各模块技术验证不等于全游戏正式交付。 |

## 我的贡献 / 技术实现

### 1. OpenSpec 与 AI 辅助开发流程

我以 OpenSpec change 为迭代单位组织需求，将故事稿、设计文档和试玩反馈转成 `proposal.md`、增量 `spec.md`、`design.md` 与可分批执行的 `tasks.md`。规格记录玩家能看到的行为和验收场景，设计记录实现方式与取舍，任务清单用于逐项开发、验证和交接；完成后再同步主规格并归档。

AI 参与代码实现、原型、场景配置工具、问题定位和验证准备。我负责明确体验目标、确定取舍与任务边界、确认重要交互变化，并结合 Unity 验证结果和试玩反馈持续修订。需求变化会同步到规划与验收口径，使后续开发能了解“为什么改、现在应该怎样表现、如何判断完成”。

实际迭代包括：将多步骤分信简化为点击正确章直接落印、点击已盖章信自动送篮；将读信关闭从键盘改为点击信外；把 S04 手动分信改成自动蒙太奇，同时保留周五可忽略的手机互动。这些改动都围绕明确的玩家反馈和叙事目标展开。

与 Perforce 工作流配合时，保留文件归属、checkout 和提交审核边界，限制 AI 对既有文件、队友逻辑、场景摆放和共享资源的修改。这里的技术重点是**需求结构化、AI 输出审查、引擎集成与验证闭环**，而非仅生成代码。

#### 项目定制 Agent Skill：`impossible_dev`

参与团队共建并在日常开发中使用 `impossible_dev`，将项目约定整理为可重复调用的 AI 开发流程入口。该 skill 通过 Markdown 指令连接现有 OpenSpec CLI 和各阶段技能，入口为 `/impossible_dev`。

- **状态驱动的工作流路由：**读取 CLI 返回的 schema、产物依赖、apply 状态和任务进度，将活跃 change 区分为规划受阻、待实施、实施中和待归档，并给出适用操作；查询失败或状态不明时明确报告。
- **明确的目标与阶段边界：**将 discuss、propose、apply、archive 路由到对应技能；实施或归档前要求用户单独选定目标 change，选定后重新核对状态。proposal 完成后等待新的实施请求，实施完成后等待归档选择。
- **按数据判断完成度：**区分“规划文件齐备”和“功能已完成”，不将空任务清单或单纯的文件存在当作完成依据；只把真正符合条件的 change 列为下一步候选。
- **团队协作约定：**按日期、工程师简称和变更描述统一新 change 命名，并沿用 CLI 解析的项目路径／store，方便多位开发者识别任务归属及上下文。

这项工作的价值在于把日常协作约定转成 AI 可以持续遵循的流程说明，减少每次会话重新交代状态判断、任务选择和阶段边界的需要。它体现的是**项目级 Agent 工作流定制与开发工具整合**；核心规划／实施／归档能力继续复用 OpenSpec 及对应技能，Perforce 和 Unity 操作边界由项目规则共同约束。此处按团队共建描述，不将整个 OpenSpec 框架归为个人开发成果。

### 2. 可复用的第一人称分信系统

负责办公室核心循环：点击拿信、镜头前检查、鼠标拖动翻面、放回桌面、选择印章、落印及送入对应篮子。当前 S01 使用五封固定信件；信件原 ID、内容、类别和美术材质保持稳定，盖章前后通过对应材质切换表达状态。

交互实现关注状态与动画的一致性：

- 当前信必须先被打开才可盖章，翻面作为可选阅读动作；点击正确章直接播放飞向信件、下压接触和回位。
- 点击已盖章信，复用飞行和落入篮子的动画，实际到达后才提交一次完成，避免直接消失、重复计数或连点触发并行动作。
- 信件检查保留左右翻面方向、吸附及最大旋转速率，点击模型外放下，不把翻面拖动误识别成关闭。
- 信件模型放在交互根的子对象，内容、分类和美术表现分开，便于后续替换模型、调整 Collider 与材质。

将有限信组、分类判定、阅读记录和桌面表现分开组织；同一组落印／材质／飞篮表现既支持玩家操作，也支持叙事中的自动工作。对应实现主要位于 `S1OpeningController`、`S1RunState`、`PostOfficeMailDeck` 和 `PostOfficeAutomaticWork`。

### 3. 共用能力适配与跨程序协作

负责 H1 共用能力的盘点、补齐、办公室接入和交接示例，**复用 Kx 已有的移动、检查、对白及会话接口**，通过适配层扩展生命周期和调用方式，保留其业务逻辑。

相关工作包括：

- 通过 `SharedGameSession` 与状态存储组织同一局的剧情标志和段落边界，区分普通切场景与显式新局；结合本局代数避免旧回调影响重开后的游戏。
- 通过 `PlayerControlGate` 的独立占用句柄协调移动、环顾、交互与光标状态，支持读信、视频、手机等多个系统接管和释放输入。
- 将对白、字幕、静帧／视频呈现、条件显示与五路音频路由接入办公室流程，沿用现有 EN／ZH JSON 和稳定文本 ID。
- 提供 `H1SharedGameplaySample` 与 `H1SharedGameplayContinuation` 两个示例场景、调用示例和挂载说明，让团队能在独立环境中验证接入。

这部分贡献体现为**共享能力的适配、扩展和交接**；共用检查、对白和状态系统包含队友的既有实现，不能归为我个人从零独立开发的全部成果。

### 4. 叙事状态与场内演出编排

负责将办公室故事流程串成可玩的连续段落，协调桌面交互、自由行走、视频、手机、NPC 和场景加载。

S02 中，玩家从坐姿进入可行走状态，通过走向门口或点击工作区坐回表达选择，两路分别经过外出片段或继续工作后汇入晚餐。留下路线的 Emilia 手机消息可点击拿到镜头前阅读，也可忽略；阅读与关闭有独立状态，避免重复触发或阻塞剧情。

S04 中，将周一至周五制作成约 49 秒的自动分信蒙太奇：按日驱动跨日黑幕、同事交谈与离场、雨天背景与光照、看窗和左右寻找等镜头。自动工作、周时钟和玩家读手机分别控制：离桌时不启动新盖章，已开始的章安全回位后等待；回桌时恢复；周五拿起手机后停止后续工作，完全放回后继续，周时钟仍正常推进。

S06 中，整合主管走近与逐句确认的对话、黑幕起身、推车开包、三封信的拿起／翻面／收取，以及收齐后自动开门和加载街区。该出口沿用当前街区入口，正式同局状态和重复导览旁路等扩展已从本批范围取消，不能视为已实现。

### 5. 视频、镜头、环境与声音集成

将正式视频、故事板和静帧占位纳入同一叙事流程，处理片源结束、开发跳过、失败回退、暂停、取消和重开。利用全屏遮挡准备下一阶段的信件、纸鹤或站位，避免玩家先看到空桌／空包，再看到物件突然出现。

按叙事需要实现平滑回正、回正后短暂停留、视频前渐黑及电影黑框，协调演出接管和玩家自由环顾。S01 时间变化联动桌面钟针与轻微阳光变化；S02 傍晚和 S04 周三雨天采用相应环境状态，并管理白天体积光的显隐与恢复。

接入声音设计师交付的房间环境、远处脚步、走路、纸张、盖章、转针、手机震动／拿起和雨雷声音，按 SFX／AMBIENT 等现有分路组织，处理循环、暂停、视频静音、阶段退出和 Restart 清理。保留最终响度、音色和循环接缝的人工听感验收，不以程序能播放等同声音设计已经完成。

同步整合美术替换后的信件、章、篮子、家具和 NPC，校准点击区域、行走碰撞及动画目标，维护玩法可达性与模型可替换性。

### 6. Editor 工具、迭代与验证

编写／维护 Unity Editor 配置工具，用于生成并挂接场景对象、字体、视频、声音及必要引用，降低复杂叙事场景的重复手动接线；配置需可重复执行，并尽量保留美术已有摆放。

提供开发起点和可关闭的视频跳过功能，让办公室后续段落能独立调试；这些开发入口与正式流程区分。每批交付结合现有邮件状态 EditMode 测试、专项 Play 验证、实际输入与画面／声音检查，覆盖正常流程、重复点击、中断、暂停、取消、Restart 和两路合流。

针对共享工作区，使用场景内容、Transform 或受保护资源的对比记录，检查改动是否波及非目标内容。验证报告区分独立准备、开发跳过、自然播放和真实主线运行，避免把局部通过描述为全流程通过。

## 简历 Bullets（English）

以下为候选句，正式简历按岗位选择其中 3–4 条；它们描述当前已完成工作，不包含尚未实施的 H5 尾声。

- Drove specification-driven, AI-assisted gameplay development with OpenSpec and Codex, translating narrative requirements and playtest feedback into scoped changes, implementation tasks, and Unity acceptance criteria.
- Co-developed a project-specific AI agent skill that integrates OpenSpec status queries, workflow routing, and explicit change selection to standardize AI-assisted development across the team.
- Developed a reusable first-person mail-handling system in Unity/C#, supporting physical letter inspection, mouse-driven flipping, stamp validation, material changes, and animated delivery to matching trays.
- Reused the mail-handling pipeline across player-controlled sorting and scripted narrative sequences, coordinating animation completion, interaction state, and one-time progression callbacks.
- Implemented branching post-office sequences that connect seated and walking interactions, optional phone messages, NPC encounters, cutscenes, and scene loading, with pause and restart handling.
- Built a five-day narrative montage that coordinates automatic mail sorting, camera direction, coworker actions, weather, and optional phone interaction through separate timing and control states.
- Integrated and extended shared gameplay services for input ownership, dialogue, presentation, and session state, collaborating with another programmer and delivering standalone integration samples.
- Created Unity Editor configuration tools and development entry points for scene setup and focused iteration, and used scoped runtime checks to verify transitions, repeated input, cancellation, and restart behavior.
- Integrated video, storyboard, UI, lighting, and audio assets into playable narrative sequences, coordinating presentation handoffs and restoring scene state across interruption and replay.

## 进度日志

以下日期摘自现有交付与验收记录，最新在上；不代表在撰写本文时重新运行了对应测试。

- **2026-11-04**：当前章一体验优化任务记录为 59/59；完成 S04 周一至周四黑框／周五撤框及 S06 主管背景对话框与 Next 接入。H5／S10 已建立分批 proposal，尚未开始实施。
- **2026-11-03**：完成 S04 自动分信蒙太奇及相关镜头、印章安全回位、雨雷循环和持手机停工／放回恢复等迭代；H4 按确认范围完成并归档，保留正式素材缺口。
- **2026-10-29**：H3 第一章串场 change 完成并归档，覆盖门／工作区两路、手机、周流程、视频接缝和中断／重开验收；后续体验改动继续在独立 change 中推进。
- **2026-10-26**：S01 邮局体验优化完成并归档，当前五封流程、前两封教程、鼠标关闭、直接落印与点击信飞篮等交互形成稳定基础。
- **2026-10-01**：H1 共用能力与示例交付并归档，复用团队接口，完成办公室桥接及独立示例的集成验证。

## 备注 / 待补充

### 使用本文生成简历或作品集时的口径

- **个人身份：** 本文的“我”指开发者 Henry；故事中的 Q1 NPC 也叫 Henry，是另一身份，不能混淆。法律姓名、学校／课程正式名称和岗位头衔以本人后续信息为准。
- **职责边界：** 我主要负责邮局及共用能力整合；Kx 负责街区、投递任务与码头。角色、视频、模型、贴图及录音来自团队协作，我的贡献主要是玩法实现、工具、接入和迭代，不能将其制作全归个人。
- **AI 的含义：** AI 用于开发过程中的规划、编码、排错和验证辅助；当前没有依据将项目描述为“使用 LLM 驱动 NPC 的 AI 游戏”。OpenSpec 是使用的开发工具；`impossible_dev` 是团队在其基础上共同搭建的项目定制 skill，可描述为 Agent 工作流定制／开发工具整合，不将其扩大为从零开发 OpenSpec、通用 Agent 平台或已实现自动安全审查系统。
- **完成度：** 可以写已完成的办公室核心循环、叙事段落和共享集成；H5 尾声、完整后续主线、全局存档／发布及部分最终素材仍在规划或等待，不写成已发布完整游戏。
- **成果数据：** 尚无可靠的用户数量、商业成绩、性能提升百分比或开发提速统计。现有检查项数量也不等于独立测试用例或自动化覆盖率；正式简历不据此制造量化成果。
- **可突出方向：** Gameplay Programming、Narrative Systems、Technical Integration、可复用玩法架构、Unity Editor 工具、项目定制 Agent Skill，以及受规格和验收约束的 AI 辅助开发。

### 待本人补充的信息

- 项目准确起止月份、团队总人数、学校／课程或赞助方正式名称。
- 对外展示链接、可公开的演示视频、作品集页面与源码开放范围；当前 Perforce 工程不能直接作为公开仓库链接。
- 个人最有代表性的演示片段、最终游戏名称／发布平台、测试参与人数及最终发布状态。
- 后续完成的 H5／完整主线和正式素材验收结果，应按日期增补，保持当前事实与历史版本分开。

### 事实依据与后续更新入口

本文按 2026-11-04 的项目设计、DevPlan、交付说明及相关脚本整理；没有为本文重新运行 Unity 或 Player 构建。设计目标与实际交付有差异时，以较新的体验 change 和具体实现／验收记录为准。

- [GameDesign](ImPossible_TheUndelivered_GameDesign_ZH.md)：游戏定位、主题、角色和目标结构。
- [DevPlan](ImPossible_TheUndelivered_DevPlan_Simple.md)：Henry／Kx 分工、已交付范围及后续任务。
- [impossible_dev Skill](../I'mPossible/.agents/skills/impossible_dev/SKILL.md)：项目定制的 OpenSpec 状态查询、工作流路由、目标选择及命名约定。
- [H1 交接说明](../I'mPossible/Docs/H1SharedGameplayHandoff.md)：共享能力、适配方式、示例与归属边界。
- [H3 第一章说明](../I'mPossible/Docs/H3PostOfficeChapterOne.md)与[S04 自动蒙太奇](../I'mPossible/Docs/H3S04AutomaticMontage.md)：办公室串场及当前周流程。
- [H4 简化 S06](../I'mPossible/Docs/H4SimplifiedS06.md)：主管、开包、三封信与街区出口。
- [当前章一体验任务](../I'mPossible/openspec/changes/refine-postoffice-chapter-one-experience/tasks.md)：多批次实施和验证记录。
- [H5 任务规划](../I'mPossible/openspec/changes/1104-henry-implement-h5-postoffice-epilogue/tasks.md)：尚未实施的尾声范围。
- 实现参考：`Assets/Scripts/PostOffice/`、`Assets/Scripts/Shared/`、`Assets/Editor/PostOffice/`；技术版本以 `ProjectSettings/ProjectVersion.txt` 与 `Packages/manifest.json` 为准。
