# 回家后果便签交付记录

## 状态与可运行入口

代码实施及静态交付完成；tasks 2.1–2.4 由用户在 Unity Editor 手动执行，当前未执行、未标为通过。Unity 为 `6000.3.23f1`；本轮未主动运行 Unity 编译、EditMode／PlayMode 自动化测试或 Player 构建。

入口为已有 `Assets/Scenes/Ch3_Dev.unity`。由用户在 Editor 完成脚本导入／编译后进入 Play Mode，从原 Player 位置探索，完成蓝屋九句对话，再完成时间表或售票员中的一个信息来源。无需新增 Inspector 绑定或重新执行配置菜单。

第一张五条书写及字幕结束后，按用户追加要求先以 Hub 风格平滑缩小移至左侧，完整标题与五条持续保留；动画结束后才在中央打开「今天先回家」，连续播放五句并写入五条；阶段之间没有继续按钮。第一张完整内容也保存在只读快照中，供后续并排比较。第二张五条书写及末句全部结束后仅发出一次就绪事件；本 change 的终点是两张快照就绪，不实施最终选择或视频。

收边使用与 `DistrictDeliveryHub` 相同的默认 0.6 秒和 SmoothStep 插值，默认缩至 0.625 倍、左边距 24 Canvas 单位。视图只在运行时复制已绑定的 `Paper` 及其 TMP 子节点，副本名为 `UI/CostNote/CompletedFerryNote`，显示第一张快照；原 `Paper` 随后用于中央第二张。没有复制控制器或输入 owner，副本的 Graphic 均关闭 Raycast Target。窗口变化时重算侧边宽度，窄屏会进一步缩小以留出中央便签及间隔；切换语言会更新侧边完整文字。暂停冻结动画并隐藏两张，取消／禁用／重开清理副本并恢复原中央纸面，不留下旧动画继续触发第二张。

按用户后续“所有自言自语都使用 NPC 对话 script／prefab”的要求，第三章两组自言自语现统一显示在 `UI/TicketConversation`，复用售票员的 `UI_NPCSubtitlePanel.prefab` 实例、`DialogueSequencePlayer` 和 `DistrictConversationPanel`。显示 Bodhi 名称及原文，采用每页最多两句、Next 或八秒自动推进；不点击也能完整播放，预计每张约四十秒。第三章仍等待对应条目写完后才能进入下一句。旧 `CostNoteSubtitles` 在运行中始终隐藏，配置器不再生成该字幕条。NPC 面板显示时在同 Canvas 内置顶，防止便签背景遮挡文字及 Next。

已发现的其他自言自语入口也同步接入：Q1 坏信箱两句、洗衣店问路提醒，复用 Q1 已绑定的 NPC 面板；原触发条件、任务门槛、一次性提醒及取消逻辑保留，推进改为 NPC 面板的 Next／八秒自动翻页。该跨章节扩展来自本次用户明确补充，尚待 Ch2 手动回归。

尚无最终选择订阅者时，停留在第二张完整便签，可用 Esc／「收起便签」返回探索。这只是本阶段终点的开发查看出口，不是第一张到第二张的门槛。完成后再次查询信息不会重播或再次发出就绪。

## Inspector 与共用纸面

沿用场景根 `Ch3FerryCostNote` 上的 `Chapter3FerryCostNote`、`Chapter3NoteView`、`DialogueSequencePlayer`、`SubtitlePresenter`，不增加第二套播放组件。

| 字段／配置 | 现有引用与本次用途 |
| --- | --- |
| chapter | `Ch3Foundation/Chapter3Foundation`，章节代次、暂停及输入租约 |
| investigation／letters | `Ch3BlueHouseInvestigation` 上已有组件，沿用岛屿线索门槛 |
| timetableTarget／ticketSellerTarget | `SeashoreEnviroment/TimeSign`／`NPC_TicketMan`，任一来源完成即可推进 |
| noteView | 同根的 `Chapter3NoteView`，两张共用书写、字幕 cue 与安全区 |
| noteView.root／paper | `UI/CostNote`／`UI/CostNote/Paper` 的 RawImage |
| 纸面 | `Assets/SeashoreArt/Texture/Original Note.PNG`，现有资源 GUID `28a4616fee6397a42a324eaafa71891a` |
| title／rows | `UI/CostNote/Paper/Title`／`Entry1`–`Entry5`，第二张沿用相同 TMP 层 |
| ticketPanel | `UI/TicketConversation`，`UI_NPCSubtitlePanel.prefab` 实例；售票员和两组自言自语共用 SpeakerName／DialogueBody／NextButton |
| monologue／monologueBody | 仅保留旧序列化引用以隐藏 `UI/CostNoteSubtitles`；不再用于呈现，在 Inspector 中隐藏 |
| 分页／charactersPerSecond | NPC 原脚本每页最多两句、八秒自动推进／便签每秒 24 字；Next 同样不能绕过条目写完条件，旧 secondsPerThought 不再决定播放节奏 |
| dockDuration／dockScale／dockMargin | `Chapter3NoteView` 新增调节项，默认 0.6 秒／0.625／24，无需新增 Scene 引用；比例会按可用宽高进一步收缩 |
| 回家数据 | `Chapter3NoteDefinition.HomeConsequence()`，固定故事映射，无新增 Inspector 字段或资源引用 |

场景保存的纸面配置与 1280 × 720、Scale With Screen Size 的 CanvasScaler 保持原样。实际多比例可读性尚待手动检查，不将现有布局配置视为视觉验收通过。

运行时 Inspector 可观察 `phase`、`firstNoteCompleted`、`homeNoteStarted`、`homeNoteCompleted`、`completionNotifications`、`readyNotifications`。`DockingFirstNote` 表示第一张收边中，此时 `homeNoteStarted=false`；动画完成才进入 `WritingHome`，开始时 `homeNoteStarted=true`、`homeNoteCompleted=false`，全部完成后才变为 `Completed` 和 `homeNoteCompleted=true`。

## 本地化与内容映射

中英文各增加 11 个独立 key（五句字幕、标题、五条便签）。中文逐字匹配当前 Story 场景 15；英文为工程翻译，待团队语言审核。

标题 `ch3.note.home.title`：今天先回家。

| 字幕 key | 自言自语 | cue／条目 ID | 便签 key 与文案 |
| --- | --- | --- | --- |
| S08-HOME-01 | 也可以先回家，明天照常上班。 | home-work／work | ch3.note.home.work：今晚回家，明天照常上班 |
| S08-HOME-02 | 不用买船票，也不用在岛上过夜。 | home-travel／travel | ch3.note.home.travel：不增加船票和跨夜行程 |
| S08-HOME-03 | 等地址再准确一点，再去找。 | home-address／address | ch3.note.home.address：等待更准确的地址 |
| S08-HOME-04 | 可错过这一班，就得再等一周。 | home-week／week | ch3.note.home.week：下一班渡轮：一周后 |
| S08-HOME-05 | 这封信……又要先放着了。 | home-letter／letter | ch3.note.home.letter：这封信继续暂放 |

字幕与便签使用各自完整文案，不截短字幕，不提前呈现投递成功、回信、Later 信堆或收件人遭遇。

## 下游契约与生命周期

- `CompletedNote`／`FirstNoteCompleted`：第一张只读快照及完成标志，切换纸面或取消第二张不会覆盖第一张。
- `FirstNoteFinished(int generation, Chapter3NoteSnapshot first)`：第一张里程碑，仍仅通知一次；此时开始收边动画，动画结束后自动进入第二张。它现在是观察事件，下游最终比较应改用 `BothNotesReady`。已检查工程，当前没有其他脚本订阅旧事件或调用旧释放接口。
- `CompletedHomeNote`／`HomeNoteStarted`／`HomeNoteCompleted`：第二张快照与开始／完成标志；未完整结束时快照为空且完成标志为 false。
- `BothNotesReady(int generation, Chapter3NoteSnapshot first, Chapter3NoteSnapshot home)`：五条书写及末句结束后一次性通知，`ReadyNotifications` 为 1；`CompletionNotifications` 仍是第一张的计数。
- `AreNotesCurrent(first, home)`：验证两张均为当前持有的快照，并匹配章节及全局会话代次；重开、session reset 或 owner 禁用后旧快照无效。
- 两张快照继续使用已有 `Chapter3NoteSnapshot`，包含 note ID、两种代次、标题 key／完成时文本、只读条目 ID／key／完成时文本，供任务 5 直接比较，无需重写文字。
- 下游应在就绪回调中先检查 `AreNotesCurrent`，取得自己所属的 `chapter.AcquirePresentation(generation, ...)` 租约，保存两张快照，再调用 `ReleaseCompletedPresentation(generation)` 清理本演出；之后用下游视图呈现快照。该释放接口现在仅允许两张全部完成后调用，第一张结束时不能提前释放连续流程。若晚订阅，可读取两个完成标志和快照并验证代次；不要靠补发事件恢复。

两张连续使用同一主输入租约，不在第一张结束时解锁世界输入；NPC 面板另按原脚本管理自己持有的游标租约。取消、禁用及重开分别释放本演出和面板各自持有的租约，暂停菜单或下游自己的租约由其 owner 管理。旧操作 callback 受 operation token、phase、章节代次及全局会话代次校验；完成前设置去重标志，重复或重入完成不再次通知，通知期间如有重开则停止旧事件分发。

Tab 暂停隐藏本演出纸面与字幕，通过 Foundation 的缩放时间冻结收边进度、同一句及字符进度；恢复保留两张阶段状态，重新释放输入后才能接受点击。Esc 取消收边或第二张后，重新查询任一信息源会从保留的第一张快照恢复收边，再从第二张首句重试，不重播第一张自言自语，第一张计数仍为 1。禁用控制器／其根对象、场景退出、本章重开及全局 session reset 取消演出并清空两张状态、快照和计数；再次启用须重新走正常入口。若独立禁用播放或书写组件，控制器取消当前演出，不留下输入租约。

## 实际改动与 proposal 对照

本轮修改以下已有文件，全部在写入前核对为当前工作区 pending add／edit；保留原有本地修改：

- `Assets/Scripts/Chapter3/Chapter3NoteData.cs`：新增共用回家便签定义；原第一张定义和快照类型沿用。
- `Assets/Scripts/Chapter3/Chapter3FerryCostNote.cs`：增加第二张顺序阶段、共用播放方法、两张完成契约与生命周期处理。
- `Assets/Scripts/Chapter3/Chapter3NoteView.cs`：复制已有纸面与完整动态文字作侧边展示，添加 Hub 风格收边动画、窗口适配、语言更新及副本清理；中央视图继续供第二张书写。
- `Assets/Editor/Chapter3/Chapter3FerryCostNoteSetup.cs`：继续绑定已有 NPC prefab，不再生成独立自言自语字幕条；重配时停用旧字幕对象。
- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`：坏信箱两句和洗衣店提醒采用同一 NPC 对话路由，为自言自语按原入口状态提供翻页许可。
- `Assets/Scripts/CompactDistrict/CompactDistrictTestPlayer.cs` 中的 `DistrictConversationPanel`：面板由隐藏变显示时在同 Canvas 内置顶。
- `Assets/Resources/Localization/zh.json`、`en.json`：各追加 11 个 key，未重排其他条目。
- 本 change 的 proposal／design／spec／tasks：记录用户追加的统一自言自语呈现和第一张收边要求；五项实施和两项交付完成，四项用户手动验收保持未勾选。

本轮新增 `implementation-notes.md`（本文件，通过 `p4 add` 跟踪；OpenSpec 文档无 Unity `.meta`）。两个脚本相对本轮开始状态为修改，Perforce 中仍沿用前置 change 的 pending add，未重复新增脚本。

后续调整前再次核对已有待提交状态，Q1 控制器和共用 NPC 面板所在脚本原为未开单且无本地差异，已按用户持续授权执行 `p4 edit` 后写入。没有覆盖其他本地修改。

proposal 对照：共用数据／流程控制及第二张内容配置由便签数据和控制器覆盖；`Ch3_Dev` 的便签与 NPC prefab 实例、Q1 原 NPC 面板均直接复用，无需修改 Scene；新增的 Q1 调用点、共用面板层级及配置器更新属于用户本轮补充要求；本地化由两个 JSON 覆盖。本轮无新增或修改 Scene／Prefab，无新增脚本／贴图／字体／声音资产，无改动原纸图、Package、构建配置或引用设计文档。无 delete，无提交。

## 已执行检查、待验收与素材缺口

已执行静态检查：两份 JSON 可解析、各自无重复 key、全部新增 key 存在且非空；中文五句和五条与 `../docs/the-undelivered/zh.md` 逐字一致；检查本轮脚本差异与旧事件调用者；从保存的 Scene 核对原纸面 GUID、同一视图五行引用及 CanvasScaler 配置。静态检查不代表 Unity 编译或运行时验收通过。

收边增量已静态确认：Scene 中 Paper 为便签 CanvasGroup 的直接子物体，标题和五行均在 Paper 子层级，符合视觉复制前置；按原 1280 × 720、Match=0.5 的 CanvasScaler 计算，16:9 侧边比例 0.625、与中央纸面间隔 53.5 Canvas 单位，4:3 自适应至约 0.513、间隔 24，21:9 为 0.625、间隔约 146.7。以上仅为坐标计算核对，不代表实际窗口、字体或动画视觉通过。

用户在 Unity Editor 执行以下检查，结果待填写：

1. **2.1 连续流程与去重（未执行）**：打开 Ch3_Dev，完整听完蓝屋对话，仅查询一个信息源，然后不再点击。预期 NPC 对话框显示 Bodhi 和自言自语，旧字幕条不出现；每页八秒自动推进，第一张五句自然结束后自动切到「今天先回家」，没有阶段继续按钮；第二张五句与五条逐项对应。另一次重开用 Next 快速推进，核对按钮未被背景拦截且便签不漏写。第一张计数为 1；第二张开始时 ready 计数为 0，完整结束才变为 1。收起后查另一来源，两计数仍各为 1；当前终点不显示最终分支或视频。可另一次重开换另一来源验证。Ch2 中按正常路线完成洗衣店／便利店线索后检查坏信箱，两句应使用同一 NPC 面板、结束后才解锁公寓门口；单独重开进入 Ch2、未与洗衣店 NPC 交谈时等待既有提醒时长（默认四分钟），提醒应只在空闲时出现一次，显示相同 NPC 面板，并能暂停恢复或被正式交互取消。
2. **2.2 暂停、取消、禁用和重开（未执行）**：第二张第三条书写时 Tab 暂停十秒，再恢复；预期当前字幕和已写字符不跳进度、不漏写、第一张状态保留。Esc 后重新查询，预期第二张从首句重试，第一张不重播。随后在第二张中途从暂停菜单重开，预期回到章节起点，两张完成标志／快照清空、两计数归零，旧演出不再出现。正常路线可再次完成。独立禁用控制器或播放组件时核对 UI 隐藏、演出输入锁释放；若在暂停中禁用，暂停菜单自己的锁仍有效。
3. **2.3 共用纸面与屏幕比例（未执行）**：分别在 16:9、4:3、宽屏下播放或暂停恢复、缩放窗口并切换中英文。核对 RawImage 仍引用 Original Note.PNG，第二张与第一张纸面比例、标题／五行安全区一致，五条全部可读且不出纸边；NPC 对话文本与按钮同样完整可读，不能被纸面遮挡。切换语言保留当前条目书写比例，第一张完整快照仍可供下游读取。
4. **2.4 第一张收边交接（未执行）**：第一张末句结束后观察约 0.6 秒缩小移动至左侧，期间仅显示完整第一张；落位后才出现中央第二张并播放 HOME 首句，左侧标题及五条持续存在。动画中 Tab 暂停十秒后恢复，预期从原进度继续；暂停菜单重开后无侧边残留或旧 HOME 启动。第二张中途 Esc 再查任一来源，预期第一张快照重新收边、第二张从首句重试，第一张不重播、计数不增加。分别测试 16:9／4:3／宽屏及中英文、播放中缩放窗口：纸面比例保持、两张间隔合理、文字不裁切、NPC Next 不受副本拦截。可在 Hierarchy 观察运行时 `UI/CostNote/CompletedFerryNote`：只能有一个，取消或重开后消失。

尚未验证：Unity 编译、Play Mode 实际时序、事件运行时次数、输入与暂停／禁用边界、多比例及中英文动态文字视觉、Ch2 原入口回归。未主动执行自动化测试或 Player 构建。

素材缺口：现有纸面和字体继续复用，无新增替代纸面或文字烘焙图；本轮没有新增正式 HOME 配音或手写／书写音效，沿用前置的文字节奏。英文工程翻译及整体节奏待团队审核。最终双便签选择由 `1109-kx-ch3-final-choice` 接续；本轮未将其或媒体成片视为完成。
