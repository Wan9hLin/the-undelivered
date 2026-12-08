# 渡轮信息与第一张便签交付记录

## 状态与入口

实施及静态交付完成；tasks 2.1–2.4 由用户在 Unity Editor 手动验收，尚未执行、未标为通过。

- Unity：6000.3.23f1。直接打开已保存的 `Assets/Scenes/Ch3_Dev.unity` 进入 Play Mode，从原 Player 位置探索。
- 蓝屋九句对白完整结束后，任选时间表或售票员。时间表阅读至少 1 秒后按 E／Esc 或点「结束查看」；售票员使用与 Ch2 同一 `UI_NPCSubtitlePanel.prefab` 的 Next、两句分页和 8 秒自动推进。
- 两个来源允许提前查询；提前查询不积累完成状态。获得岛屿线索后，必须重新完成任一来源，才自动进入同一五句自言自语与便签。
- 第一张完成后保留中央纸面，发出一次 `FirstNoteFinished`。本 change 未装配第二张或结局；开发入口可用 Esc／「收起便签」返回探索。该按钮只收起已完成显示，不是主线阶段间的继续门槛。再次查询只提供信息，不重播或改写快照。
- Esc 中断售票员或书写中的便签，取消本次操作；重新查询可从头重试。Tab 暂停／继续，暂停菜单可本章重开。
- 配置菜单：`ImPossible/Chapter3/Configure ferry cost note in Ch3_Dev`。本轮已执行并保存，运行不需要再次执行；菜单要求场景已 checkout，只调整本模块引用及 UI，不自动 checkout。

## Inspector 引用

根对象 `Ch3FerryCostNote`：`Chapter3FerryCostNote`、`Chapter3NoteView`、独立 `DialogueSequencePlayer` 和 `SubtitlePresenter`。

| 字段／来源 | 实际绑定 |
| --- | --- |
| chapter | `Ch3Foundation/Chapter3Foundation` |
| investigation／letters | `Ch3BlueHouseInvestigation` 上已有两个组件 |
| timetableTarget | `SeashoreEnviroment/TimeSign/Chapter3InteractionTarget` |
| 时间表 Collider | `SeashoreEnviroment/TimeSign/BoxCollider`，原有、enabled、非 Trigger |
| 时间表提示 | `SeashoreEnviroment/TimeSign/Ch3PromptAnchor` |
| ticketSellerTarget | `NPC_TicketMan/Chapter3InteractionTarget` |
| 售票员 Collider | `NPC_TicketMan/Character_Male_Police/BoxCollider`，原有、enabled、非 Trigger |
| 售票员提示 | `NPC_TicketMan/Ch3PromptAnchor` |
| ticketLookAnchor | `NPC_TicketMan/Ch3ConversationLook`，新增朝向参考，无 Collider |
| ticketConversationFacing | `Ch3FerryCostNote/TicketConversationFacing`，记录交谈原点 |
| ticketPanel | `UI/TicketConversation`，Ch2 字幕 prefab 独立实例；SpeakerName／DialogueBody／NextButton |
| timetable | `UI/FerryTimetable`，动态标题、完整五项事实、关闭按钮 |
| monologue | `UI/CostNoteSubtitles`，独立 `ch3-go` 字幕通道 |
| noteView.root／paper | `UI/CostNote`／`UI/CostNote/Paper` 的 RawImage |
| 纸面资源 | `Assets/SeashoreArt/Texture/Original Note.PNG`，1024 × 1024；未改原图或导入设置 |
| title／rows | `UI/CostNote/Paper/Title`、`Entry1`–`Entry5`，独立 TMP 文本 |

两来源沿用原提示锚点、3 米距离和现有 LayerMask（-1）；共用选择器从命中的子层级映射唯一目标，提示与 E 分发使用同一候选，复查距离和遮挡。Foundation 只有一个 FerryTimetable 注册，指向 TimeSign；不回退旧 TimeBoard。配置器兼容父级的 `SeashoreEnvironment`／`SeashoreEnviroment` 拼写。

装配前后，TimeSign 与售票员各只有 1 个原 Collider；对象坐标、Collider bounds 保持：

| 对象 | 世界坐标 | Collider bounds center／size |
| --- | --- | --- |
| TimeSign | (-159.25510, 0.89244, 68.26758) | (-159.28990, 1.78432, 68.24419)／(1.06046, 1.78377, 1.26538) |
| NPC_TicketMan | (-164.92470, 1.08500, 77.36681) | (-164.98600, 2.42061, 77.39816)／(1.00922, 2.70000, 1.00922) |

售票员仅在运行时转向玩家，由玩家镜头看向交谈锚点；结束／取消恢复原旋转，不改保存的摆放及碰撞体。

## 文本与 cue 映射

`zh.json`／`en.json` 各新增 22 个独立 key。中文对齐 Story 场景 14–15 与 Game Design S08.2–3；英文为相同信息的工程翻译，待团队语言审核。

- `ch3.ferry.timetable.title`：岛屿渡轮时间表。
- `ch3.ferry.timetable.body`：每周一班、即将出发、单程两小时、次日返航当晚无法返回、需自行购买船票。无票价／岛名／具体钟点。
- `S08-TICKET-01`–`07`：Story 场景 14 完整七句，cue `ticket-0`–`ticket-6`，说话人颜色与 Ch2／蓝屋一致。
- `ch3.ferry.close`／`ch3.note.close`：收起提示；Next 沿用 `district.delivery.continue`。
- `ch3.note.go.title`：现在去岛上。

| 字幕 key | cue | 条目 ID／独立便签 key | 便签文案 |
| --- | --- | --- | --- |
| S08-GO-01 | go-fare | fare／ch3.note.go.fare | 船票自费 |
| S08-GO-02 | go-journey | journey／ch3.note.go.journey | 单程两小时 |
| S08-GO-03 | go-overnight | overnight／ch3.note.go.overnight | 今晚留在岛上，次日返回 |
| S08-GO-04 | go-work | work／ch3.note.go.work | 耽误次日上班 |
| S08-GO-05 | go-uncertainty | uncertainty／ch3.note.go.uncertainty | 收件人去向仍不确定 |

每句在字幕显示时触发 cue；默认每秒 24 字，思考字幕默认 4.5 秒。条目写完后才允许离开当前句，点击不能漏写；已写条目保留，不截短字幕生成便签。标题及条目动态渲染，纸面 1:1，无新增字体或正文烘焙贴图。

## 下游契约与清理

- `FirstNoteFinished(int chapterGeneration, Chapter3NoteSnapshot snapshot)`：仅五条全部写完且末句结束后发出一次。
- `CompletedNote` 是只读快照，含 `Generation`（本章）、`SessionGeneration`（全局会话）、note ID、标题 key／完成时文本、只读条目 ID／key／完成时文本。
- 下游通知内先检查 `IsSnapshotCurrent(snapshot)`，获得自己的 `chapter.AcquirePresentation(generation, ...)` 租约，再调用 `ReleaseCompletedPresentation(generation)` 释放本阶段 UI 和租约。无需额外点击；快照仍保留。下游自行管理取消和重开。
- 无下游时停在第一张完成的便签，不伪造回家便签、购票或分支。
- Tab 暂停使用 Foundation 的缩放时间与输入租约；暂停隐藏本模块 UI，书写及字幕不推进。恢复要求释放旧输入，继续同一条目。
- Esc 取消、禁用、场景退出、本章重开、全局 session reset 都递增 operation token，取消字幕、隐藏 UI、恢复售票员旋转、释放所属租约。重开／全局 reset 清空快照与完成标志。未完成书写取消后可重试；完成后的收起保留去重标志及快照。

## 实际改动与 proposal 对照

修改：

- `Assets/Scenes/Ch3_Dev.unity`：独立流程根、便签及时间表 UI、Ch2 售票员字幕 prefab 实例、朝向锚点；绑定原来源，不移动模型或增加 Collider。
- `Assets/Resources/Localization/zh.json`、`en.json`：22 个 key／语言，保留此前本地修改。
- 本 change 的 `tasks.md`：记录实施及交付完成，用户验收保持未勾选。

新增（脚本均附 `.meta`）：

- `Assets/Scripts/Chapter3/Chapter3NoteData.cs`：共用定义及只读快照。
- `Assets/Scripts/Chapter3/Chapter3NoteView.cs`：共用纸面及逐项书写。
- `Assets/Scripts/Chapter3/Chapter3FerryCostNote.cs`：双来源、线索门槛、统一完成、生命周期。
- `Assets/Editor/Chapter3/Chapter3FerryCostNoteSetup.cs`：显式场景装配菜单。
- 本 `implementation-notes.md`（文档无 `.meta`）。

proposal 中 Scene／控制／数据／uGUI／TMP／JSON 范围均已覆盖。新增场景内 UI，复用已有 prefab，无修改共享 Prefab、原纸图、字体、Package、构建配置、Ch2 脚本或引用设计文档。时间表使用中央文本查看层，原世界 TimeSign 及 Collider 保持不动，无需为 `ObjectInspectionPresenter` 新建额外 3D 代理。新增文件通过 `p4 add` 开单，现有改动确认 pending edit／add，无 delete、无提交。

## 验证与用户手动验收

本轮执行：用户单独授权的必要导入／编译，新类型已在 Editor 加载；`BindingIssue()` 返回 null；中英文 JSON 可解析、无重复 key、引用 key 均存在；绑定及两来源 Collider 数量／坐标核对；1280 × 720 中英文便签静态预览检查纸面及文字安全区。未执行自动化测试、Play Mode 流程或 Player 构建；静态预览不代表运行时验收通过。

用户操作及可观察标准（tasks 2.1–2.4）：

1. 重开先查 TimeSign／售票员，关闭后不得出现便签；完成蓝屋对白后分别仅查询时间表、仅询问售票员两条独立重开路线，均自动出现相同五条。售票员中途 Esc 再询问，从首句重试；七句未完不得推进。
2. 书写中 Tab 暂停 10 秒再继续：当前字幕与已写字符保持，无跳句、漏项或重复；Esc 后重查可重试。完成后收起再查另一来源，`CompletionNotifications` 仍为 1；菜单重开后为 0，旧演出不回写。
3. 分别正面看向 TimeSign、售票员子层级 Collider；3 米外、被场景遮挡、两个候选接近、暂停时核对：提示与 E 只指向同一有效目标，不穿墙、不自动交互，原摆放与 Collider 不变。
4. Inspector 确认 FerryTimetable 只注册 TimeSign，旧 TimeBoard 不响应；RawImage 指定 PNG，中英文标题及五条均在纸内可读。不同 Game View 比例、实际时序与 Ch2 原行为需用户运行检查。

素材与未验证事项：纸面和 Ch2 字幕 prefab 已存在，无新增占位；逐字显现为首版书写节奏，无新增手写或书写音效素材。正式对白 VO 未接入；语言与节奏、动态字体、窗口缩放及运行时路线待用户审核。第二张便签及最终选择属于相邻 change，尚未装配。

## 2026-11-11 归档补记：用户确认测试完成

用户在本对话明确确认本 change 已测试完毕，可以同步并归档；本次据此更新 tasks.md 中剩余任务。此确认取代上文历史交接时的“待用户验收／尚未提供结果”状态。未收到逐项截图、性能数据或详细测试日志，不补造测试记录。本次仅做 OpenSpec 文档同步、任务记录与 Perforce 归档跟踪，未重新执行 Unity 编译、自动化测试或 Player 构建。

本次归档未新增玩法范围或更改 proposal 决策；既有实施偏差与来源文档冲突仍保留在原 proposal／实施记录中。其他 change 的便签、最终选择、双结局与跨章联合验收不由本次确认代为完成。
