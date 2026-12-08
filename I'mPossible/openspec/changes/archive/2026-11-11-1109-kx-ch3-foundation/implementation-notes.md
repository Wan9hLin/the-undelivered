# Ch3 foundation 实施记录

## 2026-11-09：任务 1.1 场景基线

使用 Unity CLI 对已连接的 Unity 6000.3.23f1 Editor 执行只读查询，并对照保存的 `Assets/Scenes/Ch3_Dev.unity`。当前场景为 Ch3_Dev，非 Play Mode，查询时 scene.isDirty=false。未保存或修改场景；未运行项目编译、自动化测试或构建。以下是绑定前基线，不表示已接入基础功能。

场景 GUID：`311525e24635e594690e90ae1003c7d4`。普通场景对象可通过 `GlobalObjectId_V1-2-<场景GUID>-<fileID>-0` 定位；prefab 实例完整 ID 另列。

| 用途 | 实际层级路径 | GameObject 标识 | 已有组件／绑定 |
|---|---|---|---|
| 玩家 | `Player` | fileID 1665545584 | CompactDistrictTestPlayer 1665545588；CharacterController 1665545585；未挂 PlayerControlGate |
| 相机 | `Player/FirstPersonCamera` | fileID 1566097511 | Camera、AudioListener、UniversalAdditionalCameraData；Transform 1566097512 是保存文件中 player.view 的引用 |
| 蓝屋 | `BlueHOusePlaceholder` | fileID 1650466415 | BoxCollider 1650466416，启用、非 Trigger |
| 住户 | `NPC_BlueHouse` | `GlobalObjectId_V1-2-311525e24635e594690e90ae1003c7d4-184310-1550830845` | Animator；Collider 在子物件，见下表 |
| 时间表 | `TimeBoard` | fileID 148573583 | BoxCollider 148573584，启用、非 Trigger |
| 售票员 | `NPC_TicketMan` | `GlobalObjectId_V1-2-311525e24635e594690e90ae1003c7d4-191860-1852443097` | Animator；Collider 在子物件，见下表 |

| 对象 | 世界位置 | 世界旋转 Quaternion（约值） | localScale |
|---|---|---|---|
| Player | (-158.94000, 1.87673, 62.39000) | (0, -0.09752, 0, 0.99523) | (1, 1, 1) |
| FirstPersonCamera | (-158.94000, 2.87673, 62.39000) | (0, -0.09752, 0, 0.99523) | (1, 1, 1) |
| BlueHOusePlaceholder | (-170.94000, 3.46000, 58.60000) | (0, 0.24933, 0, 0.96842) | (5, 5, 5) |
| NPC_BlueHouse | (-164.12400, 1.15000, 59.36200) | (0, 0, 0, 1) | (1.2, 1.2, 1.2) |
| TimeBoard | (-159.88700, 2.20900, 69.93300) | (0, 0.24289, 0, 0.97005) | (1, 1, 0.2) |
| NPC_TicketMan | (-164.92470, 1.08500, 77.36681) | (0, 0.85301, 0, 0.52190) | (1.5, 1.5, 1.5) |

### Collider 归属与保留要求

所有下列 BoxCollider 均为启用、非 Trigger；不增加替代 Collider，不改变其尺寸、中心或所在层级。

| Collider 路径 | fileID | local size | local center |
|---|---|---|---|
| `TimeBoard` | 148573584 | (1, 1, 1) | (0, 0, 0) |
| `NPC_TicketMan/Character_Male_Police` | 74605829 | (50, 180, 50) | (-0.00012221, 89.04045868, -4.59109783) |
| `NPC_BlueHouse/Character_Female_Coat` | 1261172612 | (50, 180, 50) | (-0.00195694, 85.59992218, -5.14329529) |
| `BlueHOusePlaceholder` | 1650466416 | (1, 1, 1) | (0, 0, 0) |

NPC Collider 的局部单位来自现有模型子层级，不能按世界尺寸重新配置。后续目标组件应挂在各 NPC 根部，通过明确绑定上述子 Collider 并核对父层级归属来选择唯一目标。

### 现有 UI 引用清单

| 路径 | 组件标识 | 当前情况／接入点 |
|---|---|---|
| `UIs/DistrictDeliveryHubCanvas` | Canvas 1626318458 | Screen Space Overlay，sortingOrder 25 |
| `UIs/DistrictDeliveryHubCanvas/NPCSubtitlePanel` | GameObject 2108000320 | 现有 NPC 对话视图 |
| `UIs/DistrictDeliveryHubCanvas/NPCSubtitlePanel/NextButton` | Button 2108000354 | 无持久 onClick |
| `UIs/StreetChapterIntroCanvas` | Canvas 86874454 | 旧 Ch2 视图，sortingOrder 100；本 change 不接入开场剧情 |
| `UIs/StreetChapterEndingCanvas` | Canvas 32118097 | 旧 Ch2 视图，sortingOrder 100；本 change 不接入结局剧情 |
| `DemoController/DemoPauseCanvas` | Canvas 1223474664 | 现有暂停视图，sortingOrder 200 |
| `DemoController/DemoPauseCanvas/PauseContent` | GameObject 302238766 | 现有 CanvasGroup，是暂停可见性接入点 |
| `DemoController/DemoPauseCanvas/PauseContent/MenuPanel/RestartStreetButton` | Button 1247682590 | 保存的持久调用仍为 CompactDistrictDemoController.RestartStreet，目标为空；需接入本章重开 |
| `DemoController/DemoPauseCanvas/PauseContent/MenuPanel/PostOfficeButton` | Button 2106815126 | 保存的持久调用仍为 CompactDistrictDemoController.GoToPostOffice，目标为空；本 change 不实现跨章出口 |
| `LetterInspectionController/StampedLetterInspectionCanvas` | Canvas 69505609 | 现有检查视图，sortingOrder 45 |
| `DistrictUIEventSystem` | 场景对象 | 现有 EventSystem／InputSystemUIInputModule，保留 |

### 已确认的接入缺口

- Player 保存的 walkSpeed=3.5、sprintMultiplier=1.5、mouseSensitivity=0.12、gravity=-19.6；保留这些参数。audioFeedback 当前未绑定。
- 当前场景未发现 DistrictPlayerViewMotion、DistrictInteractionReticle、StreetAudioFeedback、PlayerControlGate 或 CompactDistrictDemoController 的有效组件实例。旧暂停按钮有空接收器，不能视为可工作的暂停／重开。
- DistrictPlayerViewMotion.CanExplore 硬编码 CompactDistrict_dev 且必须有启用的 Q1；DistrictInteractionReticle.EnsureView 也硬编码 CompactDistrict_dev。复用这两项需要修改对应源文件。
- CompactDistrictTestPlayer 已通过 ControlGate 仲裁移动／视角，并暴露音效反馈及姿态重置接口；StreetAudioFeedback.ReportWalk 可通过显式引用复用，不必调用其限制 Ch2 场景名的静态查找方法。
- 计划新增 Chapter3 场景基础与目标组件，复用 WorldInteractionQuery、PlayerControlGate、WorldInteractionTagView；输入租约和本章代次由 Ch3 持有，重开不调用全局 Ch2 会话重置。

## 2026-11-09：已实施内容与实际绑定

用户在当前对话明确授权两个共用脚本 checkout、本 change 新文件 p4 add，以及为场景挂接所必需的脚本导入／编译；未授权执行 Play 测试或构建。实施任务 1.1–1.4 已完成，手动验收保持未完成。

入口：`Assets/Scenes/Ch3_Dev.unity`，直接从保存场景运行。基础阶段终点是自由探索和目标请求日志；按 E 不完成蓝屋调查、渡轮信息、便签或结局。

场景新增唯一根对象 `Ch3Foundation`，包含 Chapter3Foundation、Chapter3InteractionSelector、DistrictPlayerViewMotion、DistrictInteractionReticle、StreetAudioFeedback、SharedAudioRouter 和一个专用脚步 AudioSource。Player 新增 PlayerControlGate，audioFeedback 显式绑定到该根对象。主基础组件的 player、viewCamera、controlGate、viewMotion、reticle、audioFeedback、selector、blueHouse 和 blueHouseResident 均引用本场景已有对象或本批组件；运动参数和原初始姿态保持。

| targets 数组身份 | 目标根对象 | 新目标组件 fileID | 原 Collider fileID | 新 promptAnchor Transform fileID |
|---|---|---|---|---|
| BlueHouse | BlueHOusePlaceholder | 1650466420 | 1650466416 | 313087213 |
| BlueHouseResident | NPC_BlueHouse | 969754975 | 1261172612 | 1000061331 |
| FerryTimetable | TimeBoard | 148573588 | 148573584 | 1662415543 |
| FerryTicketSeller | NPC_TicketMan | 1473245493 | 74605829 | 1716318249 |

每个目标根部挂 Chapter3InteractionTarget；现有 Collider 不变，每个根部只新增一个可调的 `Ch3PromptAnchor`。四个目标的最大距离默认为 3 米，准星夹角为 5°，queryLayers 为所有层。现有 Collider 子层级归属经过静态绑定检查。选择器复用 WorldInteractionQuery 的 Center 模式检查距离、前方夹角和遮挡；提示与 E 请求使用同一候选，并在提交前重新查询。目标、相机或会话改变后，旧提示上的当帧按键不会改投新目标。

选择器引用既有 `Assets/Prefabs/UI_WorldInteractionTag.prefab`，使用既有 `street.action.knock`／`talk`／`inspect` 本地化键。未增加新文案表、字体或 UI prefab。

脚步复用 `Assets/Resources/Sounds/SFX_PLAYER-WALK.wav` 与 `Assets/Shared/H1/H1SharedAudio.mixer` 的原 MUSIC／AMBIENT／SFX／VO／PA 分组。只有场景组件增加引用，未修改 clip、importer、Mixer 或其他声音资源。

暂停 UI 继续使用 `DemoController/DemoPauseCanvas/PauseContent`。原 `RestartStreetButton` 绑定为本章重开；原 `PostOfficeButton` 的显示文字改为 Continue／继续并作为继续按钮。两者原来的空 Ch2 持久回调已删除，运行时由本章组件成对注册／移除 listener。菜单新增 `Ch3Status` 状态文字，原 UI Transform 未调整。缺少 UI 绑定时可以生成本组件拥有的恢复菜单；缺少必要玩家／相机等引用时记录可定位错误并保留重开入口。

## 下游事件与输入契约

- `Chapter3Foundation.InteractionRequested(Chapter3InteractionTarget target, int generation)` 是唯一世界请求入口。下游按 target.targetId 选择处理。基础层只消费本帧输入并写 `Ch3 interaction requested: ...` 日志，不设置任何剧情完成标志。
- `Generation` 是本章代次；`IsCurrent(generation)` 用于拒绝已失效回调。每次组件启用、本章重开／清理递增，和 Ch2 的 GameSessionState.Generation 分离。
- `AcquirePresentation(generation, cursor)` 返回本章持有的 PresentationLease，默认阻断 Move／Look／Interact 并开放鼠标。调用方持有自己的 lease，在完成、取消或禁用时 Dispose；无效代次返回 null。lease.IsCurrent 可供异步回调检查。代次有效也不意味着可在暂停期间推进，演出还需遵守 IsPaused／Time.deltaTime。
- `ChapterResetting(previousGeneration)` 触发时旧代次已经失效。下游在此取消自己的协程／媒体并清空本章内容；基础层随后兜底释放自己跟踪的呈现租约，不调用 PlayerControlGate.Clear，不释放其他系统持有的租约。
- `ChapterRestarted(newGeneration)` 在恢复初始姿态、清理基础状态并重新确认引用后发出。重开不调用 BeginNewGame／BeginNewRun，不清空 Ch2 完成记录。
- `Pause()`／`Resume()` 由 Tab 或继续按钮进入。恢复后须松开旧 E／鼠标输入并等待新输入帧，防止菜单点击穿透；暂停清理提示并冻结时间和音频，另行暂停本场景忽略 listener pause 的音源及 UnscaledTime Animator。
- `RestartChapter()` 恢复本次进入时记录的 Player／相机姿态并清空 LastInteraction；日志包含 generation、初始位置、释放租约数、剩余自有租约数和 ready。Inspector 的 generation、ownedPresentationCount、diagnostic 及组件菜单 `Log Chapter State (Play Mode)` 也提供观测。

## 可重复场景配置

配置菜单为 `ImPossible/Chapter3/Configure foundation in Ch3_Dev`，仅允许在 Ch3_Dev 的 Edit Mode 执行。工具先用 p4 CLI 核对当前 workspace 对该 Scene 的 edit／add 状态，再解析准确的既有层级和资源；缺少或重复对象时停止，不重建模型。Editor 从 Hub 启动时也显式读取 `P4CONFIG=p4config.txt`，避免与终端使用不同连接默认值。

配置工具只创建缺少的基础组件和提示锚点，不重新摆放现有对象。以后可在 Inspector 移动新增提示锚点；再次配置不会重置其位置。本轮已执行两次并保存场景：1 个基础根、4 个目标组件、4 个提示锚点、1 个状态标签；两个旧空按钮回调计数均为 0。

## 验证证据与限制

- 授权的脚本导入已完成，最后一次 Editor ground truth 为 compilationFailed=false、compiling=false、consoleErrors=0；新类型已加载。修正了本批选择器字段遮蔽 Component.tag 的编译警告。
- Ch3 的 BindingIssue 只读检查返回空字符串；Player 的 view 序列化引用存在，viewMotion.SupportsScene=true，而其 Q1／Q2 引用均为空。四个目标 BindingIssue 均为空。上述仅是静态引用证据。
- 用保存前 Scene 的只读 preview 与实际配置场景比对：Player、相机、蓝屋、住户、时间表、售票员及原暂停 UI 的 15 个 Transform 和对应 5 个 Collider，未丢失、未改变。菜单范围只多出本批状态文字。原始位置和 Collider 尺寸以本记录基线为准；场景新引用使用上表 fileID。
- 场景已通过 Editor API 保存，结束时仍为 Ch3_Dev、Edit Mode、scene.isDirty=false。
- 现有警告仍包含 StreetWorldInteractionTags.tag 遮蔽 Component.tag；空的 kTools.Mirrors.Editor.Tests asmdef 也在导入记录中产生原有警告。未顺带修改这些文件。
- Ch2 的原 prefab／Scene 序列化字段和旧 Q1／Q2／Hub 探索策略保留，新增 explorationContext 缺省为空。发现现有场景已名为 `Ch2_Dev`，但多个既有 Ch2 控制器仍检查 `CompactDistrict_dev`。这是本轮前已存在的更名兼容问题，本批没有扩展修改这些控制器；Ch2 运行是否可用不能由本次静态绑定检查推断，需单独核对。未将其记作运行通过。
- 没有进入 Play Mode，没有执行 EditMode／PlayMode 测试或 Player 构建。步行手感、实际脚步输出、提示遮挡、暂停恢复、连续重开、缺引用恢复和 Ch2 回归均待用户验收。
- 本基础 change 复用的脚步、Mixer 和提示 prefab 已存在。蓝屋仍为既有 placeholder，正式模型、第三章剧情文本／便签／媒体及跨章入口由后续 change 负责，本批没有伪造素材或剧情完成。

## 实际文件与 proposal 影响范围对照

Edit：

- `Assets/Scenes/Ch3_Dev.unity`：基础组件、目标、锚点、暂停 UI 接入，保存现有摆放。
- `Assets/Scripts/CompactDistrict/DistrictPlayerViewMotion.cs`：新增可选 IDistrictExplorationContext，未绑定时沿用旧 Ch2 判断。
- `Assets/Scripts/CompactDistrict/DistrictInteractionReticle.cs`：使用 viewMotion.SupportsScene 创建同款准星。

Add：

- `Assets/Scripts/Chapter3/Chapter3Foundation.cs`：探索、租约、会话、暂停／重开和诊断。
- `Assets/Scripts/Chapter3/Chapter3InteractionTarget.cs`：明确身份、原 Collider 与提示锚点。
- `Assets/Scripts/Chapter3/Chapter3InteractionSelector.cs`：共用查询与唯一请求仲裁。
- `Assets/Editor/Chapter3/Chapter3FoundationSetup.cs`：将 proposal 所需显式绑定落到现有 Scene 的可重复配置菜单。
- 上述 4 份脚本的 `.meta`，以及 `Assets/Scripts/Chapter3.meta`、`Assets/Editor/Chapter3.meta`。
- 本 `implementation-notes.md`。

已有 pending add 的 `tasks.md` 更新实施状态。新增文件已按本轮授权 p4 add；两个共用脚本已 p4 edit，Scene 原先已 checkout。没有执行 p4 submit、delete、move、revert 或 reconcile。

与 proposal 对照：Scene 和 Chapter3 入口按计划实施；共用脚本仅改上述两个，CompactDistrictTestPlayer、CompactDistrictDemoController、WorldInteractionTagView 和 Shared 源码均通过原接口复用。新增 Editor 配置工具服务于同一显式绑定工作。未修改任何既有 Prefab／资源、项目设计文档、Package、Editor 版本或构建配置。

## 待用户手动验收（任务 2.1、2.2）

2026-11-09 用户首次 Play 反馈：Chapter3Foundation.OnEnable 报 Exploration 绑定错误。随后只读核对场景发现 viewMotion、context、player、camera、reticle 引用均正确。根因是基础组件执行顺序 -300，在其他反馈组件的 OnEnable（50／100／150）之前使用 isActiveAndEnabled 校验；该属性还依赖目标的 OnEnable 已运行，导致启动时误判并暂停。现已将配置校验改为 enabled && gameObject.activeInHierarchy，覆盖镜头反馈、准星、音效和选择器；运行时 CanExplore 仍保留实际活动状态检查。未修改场景或放宽缺引用检查。此修正仍待用户重新进入 Play 验证，两项手动验收保持未完成。

1. 在 Unity 6000.3.23f1 打开 Ch3_Dev，进入 Play。从原站位（约 -158.94, 1.87673, 62.39）步行、Shift 冲刺并环顾；观察无开场瞬移，脚步与镜头反馈随实际移动，停步停声，蓝屋和 NPC 未重建。
2. 对准蓝屋、住户、时间表和售票员，在约 3 米内查看提示与准星，按 E。应每次只出现所指目标的一条请求日志；长按不连发；NPC 子物体命中归属正确。超距／隔墙不提示或交互；本批不播放剧情或完成任务。
3. 在提示出现时按 Tab；世界、脚步和输入应暂停，菜单可用。Tab 或 Continue 继续，旧按键／鼠标点击不触发目标；连续执行本章重开两次，位置和视角每次恢复，generation 递增、owned remaining=0，无重复准星、提示或脚步源。
4. 在 Play Mode 暂时清空 foundation 的 player 或 viewCamera 引用，观察明确诊断及可用重开按钮；恢复原引用并重开应重新就绪。测试后退出 Play，不保存这些故障配置。
5. 下游接入呈现后，在持有自有租约时暂停／继续／重开，确认旧 generation 回调被拒绝；其他系统的租约不由本组件清空。
6. 回到原 Ch2 入口检查移动、提示、菜单与 Q1／Q2；先核对上述 Ch2_Dev 更名兼容问题。只有用户实际执行并提供结果后，才更新两项手动验收勾选。

## 2026-11-11 归档补记：用户确认测试完成

用户在本对话明确确认本 change 已测试完毕，可以同步并归档；本次据此更新 tasks.md 中剩余任务。此确认取代上文历史交接时的“待用户验收／尚未提供结果”状态。未收到逐项截图、性能数据或详细测试日志，不补造测试记录。本次仅做 OpenSpec 文档同步、任务记录与 Perforce 归档跟踪，未重新执行 Unity 编译、自动化测试或 Player 构建。

### 任务 1.5 当前引用清单

| 用途 | 当前保存引用 |
| --- | --- |
| 时间表目标 | `SeashoreEnviroment/TimeSign`，Chapter3InteractionTarget `2077369793`，targetId `FerryTimetable` |
| 原 Collider | BoxCollider `214132381` |
| 提示锚点 | Transform `1896093909` |
| Foundation 注册 | targets 中唯一 FerryTimetable 为 `2077369793` |
| 渡轮信息控制器 | timetableTarget 为 `2077369793` |

上述绑定已在蓝屋与渡轮实施记录中交付，并与当前保存 Scene 的引用一致；旧 TimeBoard 已由用户删除，不再注册。Foundation／BlueHouse／Ferry 配置器均使用 TimeSign，渡轮配置器兼容父级两种拼写。本次仅补记此前已完成的跨 change 绑定，不重新保存 Scene。后续交互标签 change 将 Ch3 选择规则统一为 Collider 最近点、无中心角度限制，并改为屏幕层提示；上文初始 World Space／5°配置属于历史基线。

本次归档未新增玩法范围或更改 proposal 决策；既有实施偏差与来源文档冲突仍保留在原 proposal／实施记录中。其他 change 的便签、最终选择、双结局与跨章联合验收不由本次确认代为完成。
