# H5／S10 分批交接

2026-11-13声音增补（`1113-henry-refine-postoffice-event-audio`）：已交付的`S10Clock.wav`接入现有桌钟，使用保留原速、裁掉约1.709秒静音头的8.021秒循环加工版；同事首句开始才响，回应及12秒回拉／3秒渐黑持续，完全结束后停止。走近脚步单独定位，到位即停。历史各批“专用秒针未交付／仅静音技术验收”的记录保留为历史，当前音频配置与本批记录见文末；四句VO仍未交付。本轮不改正在替换的信模型或新版Kx逻辑。

本批声音快速复核：分别选择S10的Later／WorthDeliver，正常播放至开始页。分信前段不响秒针，同事实际走近有定位脚步，到位停；首句开始及时有滴答，回应／回拉／渐黑连续，感谢页及再次Play无残声。参数、来源、实际录音和完整步骤见`Docs/PostOfficeEventAudio.md`末节。

2026-11-11结尾增补（refine-postoffice-chapter-one-experience第25批）：S10完全渐黑后约0.8秒淡入居中冷白色“Thank you for playing.”并保持，Later／WorthDeliver共用。原12秒回拉、3秒渐黑及完成回调时点不变，旧H5无文字黑场的历史描述由本项局部覆盖；已归档H5的50/50记录不改。原章一规格及S10主规格本轮不直接改写，新增S10 delta记录新规则。

第19批双结局接收已完成，当前50/50：现有S10为Later；新增WorthDeliver参数，仅切作者两套便条／信堆和两张入篮信的落点，分信／同事／镜头时序共用。13组专项及非S10隔离回归通过。原47项验收和旧8.3取消保留历史；Kx选择逻辑和视频本轮不接，新的调用、预览方式与证据见第20节。

2026-11-10第19批前收尾记录：当时47/47，独立验收与加载验收完成。本change交付旧版独立S10和同局加载API。新版DevPlan已移除共用可玩S10，Henry确认取消旧8.3真实K5／V10联验；不修改Kx或接入新版V10_A／V10_B。原批次／素材记录保留，本批双结局支持见第20节。

第18批现行黑框时点：同事开始首句“Bodhi…”时就用原约0.6秒动画收起，后续第二句／退后／等待保持无框，不再等AwaitMouseTurn；只提前画面收框，原回应开放、安全停工和4秒保底保持。旧批次“开放回头才收框”为历史，当前复查见文末第18节。

第17批当前流程：开场7封为普通3封→两份未盖章L05进入第五篮→普通延续2封。两次实到分别开启NewLetter／NewLetter (1)，剧情完成数为5。第2封实到后同事提前走近，两次第五篮都完成且同事实际到位，才准备第6封并开口；当前动作安全完成，第7封留桌。此口径覆盖旧单封第五篮／4封剧情计数／3封延续的历史记录，验收见文末第17节。

第16批触发规则仍保持：开放回应时同事头部或上身已在画面内且无遮挡，就直接平滑对准；不需额外移动、累计20°或按右键。之后看过去也可触发，原4秒保底保持。旧鼠标门槛验收为历史，现行验证见文末。

第15批入场与黑框仍保持：渐亮首帧已有黑框，先展示第五篮近景，停留后回桌再开工；七封预摆，首句打断后安全收尾。该批旧信组与同事起步时间已由第17批覆盖，原验收保留为历史。

## 第一批：1.1–1.3，S10 入场与接口

对应 GameDesign 的 S10 入场，以及本 change 2026-11-05 确认的双入口规划。第1批当时的终点为 `ReadyForAutomaticWork`，不把它当作完整 S10 通关。第五篮和坐姿同事已在下方第二批接入，当前批次的接续与验收情况见文末；走近／对白及后续镜头仍分别留到之后的批次，原场景中已有的美术物件保留。

### Henry 在 Unity 中测试

1. 打开 `Assets/Scenes/PostOffice.unity`，保持 Edit Mode。
2. 若尚未挂载，执行菜单 **ImPossible → PostOffice → H5 → Configure S10 Entry**。该命令仅给原 Chapter 对象添加／更新 S10 控制器引用，不移动已有美术；保存场景前确认已 checkout。
3. 选中挂有 `PostOfficeChapterOneController` 的对象，在 **Editor Play Start** 选择 **S10**，再 Play。
4. 应直接看到黑底上的 `8:43 AM`，约3秒渐亮到第五篮便条／标签近景，首个可见画面已有完整黑框；渐亮后时间卡隐藏，近景再停约3秒，约1.5秒平滑回到原26°桌面视角才开始工作。没有V00闪帧、旧周流程／手机或分信教程，原时间卡样式保持。
5. 当前流程：入场预摆七封。前三封盖章入公篮，第4／5封L05都不盖章而进入第五篮，分别开启NewLetter和NewLetter (1)；同事在第2封落入后提前起身。两次第五篮投递完成且同事到位后才准备第6封，首句随即打断并开始约0.6秒收框，正在进行的章完整回位／信实际落入后停工，第7封留桌。剧情完成数为5，ContinuationCompletedCount单列工作延续。两句／退后和安全停工都完成后开放回头，此时已无黑框；可见触发／4秒保底、0.8秒对准、两句回应／1.5秒迟疑和12＋3秒结尾保持。旧真实K5联验已取消，实际加载与独立流程验收见收尾节。
6. 把 Editor Play Start 切回 **FromBeginning** 可恢复从 V00 开始；原 **S04** 仍可用。显式 Restart 无论开发起点如何，始终从 V00 开始。此选项不影响 Player 的正式入口。

S10配置中`entryFadeSeconds=3`、`basketIntroHoldSeconds=3`、`basketReturnSeconds=1.5`；`continuationLetterSeconds=2.8`控制第6／7封的正常分信节奏，第二份投第五篮素材由`secondFifthBasketLetterId`配置，当前同为S1-L05。`PostOfficeS10Scene.secondDeliveredLetter`绑定作者的NewLetter (1)；两张留信各自的可见网格中心用作运行时落点，不修改作者摆放。`basketIntroCamera`是可编辑近景锚点，与原结尾路径分开。画面不增加教程、开发进度文字或按钮。

### 独立 S10 加载入口（不接新版主线）

接口位于 `ImPossible.PostOffice.H5.PostOfficeS10Entry`，在 Player 也可用。需要独立展示该S10时，调用方保持当前遮挡并调用；新版双结局不自动使用此接口：

```csharp
using ImPossible.PostOffice.H5;

// 不开启新局，自动加载 PostOffice 并在开场前交给 S10。
var operation = PostOfficeS10Entry.LoadPostOfficeAtS10();
```

若回调可能跨越 Restart，先捕获当时的本局代数，再传入回调：

```csharp
int generation = ImPossible.Shared.SharedGameSession.Ensure().RunGeneration;
// 在独立加载流程的完成回调中：
var operation = PostOfficeS10Entry.LoadPostOfficeAtS10(generation);
```

返回 `null` 表示请求被拒绝、已经请求／进入，或场景配置不满足；加载错误会另有明确 Console 诊断。同一局只消费一次，旧代请求不生效。正式请求优先于 Editor Play Start，加载时不会调用 S01 的 RunStarted／BeginNewRun，因此原局分支和任务标志保留。

如果 Kx 要沿用自己的加载器，可先调用 `TryRequestEntry(generation)`，返回 true 后加载常量 `PostOfficeS10Entry.ScenePath`。统一加载方法已封装这两步，通常直接使用它即可。本批不修改 Kx 代码，不发布 K5 已完成，也不代表真实 V10 接缝已联合验收。

### 控制器与阶段所有权

- `PostOfficeS10Controller` 挂在原 Chapter 对象，引用 opening、player modes、control gate 及现有白天环境恢复组件。
- S01 只准备本地桌面／材质与界面，不发新局、教程完成或 S01 结束通知。Chapter 原流程在 S10 启动时保持未运行；显式新局仍正常回接 S01。
- S10 的阶段 ticket 绑定控制器、本局代数和阶段序号。后续消费者须校验 `IsCurrent(ticket)`，实际动作完成后使用 `TryCompletePhase(ticket)`；旧票据／取消后的回调不会推进。
- 入场用复制自 S01 时间卡样式的非交互 Canvas；完整遮挡首帧后按配置渐亮。暂停冻结渐亮，取消／禁用／Restart 释放输入和界面，不让旧入场完成回调污染下一局。

### 本批文件清单

新增并已 Perforce Add：

- `Assets/Scripts/PostOffice/H5/PostOfficeS10Config.cs`：入场配置。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Entry.cs`：正式加载及本局请求接口。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs`：S10 阶段、入场界面和控制所有权。
- `Assets/Editor/PostOffice/H5S10EntrySetup.cs`：场景引用配置菜单。
- 上述四份脚本的 `.meta`、`Assets/Scripts/PostOffice/H5.meta`。
- `Docs/H5PostOfficeEpilogue.md`：本说明。

已 checkout 并修改：

- `Assets/Scripts/PostOffice/H3/PostOfficeChapterOneController.cs`：追加 S10 Editor 起点与正式请求优先处理。
- `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`：不发布新局的外部桌面准备及时间视图接口。
- `Assets/Scenes/PostOffice.unity`：挂载 S10 组件和引用。
- `openspec/changes/1104-henry-implement-h5-postoffice-epilogue/tasks.md`：本批完成与验收记录。

本批共 10 项 Add、4 项 Edit，无受控文件 Delete；其他批次原有开单保留，提交由 Henry 审核执行。

### 本批验收记录

2026-11-05，Henry 明确授权的 Unity 6000.3.23f1 编译、挂载／保存及第一批专项 Play 已通过：

- 编译无错误。首次运行发现提前 Awake 检查 `isActiveAndEnabled` 会把尚未 Awake 的组件当成不可用；已改为检查 enabled／activeInHierarchy，复测直达入口正常。
- 两次 Editor S10 启动均为干净本局（generation=1），Chapter 保持 Idle、无 V00，纸鹤启用，桌钟为 8:43。时间卡的字体、字号、位置均与 S01 源视图一致；首帧黑底及返回桌面的实际截图已检查。
- 默认渐亮完成计时为 3 秒。暂停时 EntryElapsed 保持不变、游戏帧仍前进，恢复后抵达 ReadyForAutomaticWork；环顾允许，移动／桌面交互被阻止。
- 显式 Restart 进入 S01／V00，新局代数推进，S10 输入／UI 释放，旧阶段 ticket／旧代请求无效。另测直接 Cancel 也释放输入并拒绝旧票据。
- 模拟正式交接：先从原 S04 起点运行，再通过公开 API 加载 PostOffice。尽管场景 Editor 起点仍为 S04，实际进入 RuntimeArrival／S10，原会话实例、代数以及 S02／S08／Q1 测试标志均保留；等待中与已消费后的重复请求均拒绝。
- 验证原 FromBeginning／S04 仍可启动；将已排队意图留在旧局后显式 Restart，再正常重新加载，过期意图未强制进入 S10。
- 已退出 Play，恢复原 FromBeginning 起点、3 秒配置及原选择对象 S10_FifthBasket，场景已保存。初始 3223 个 Transform 的名称、父子、位置、旋转、缩放、显隐逐项对比，无丢失或改变；ProjectSettings 文件未因测试发生变化。

本地证据位于 `Library/CodexH5Batch1/`：entry-paused、pause-check、preview-ready、restart-check、repeat-cancel、handoff-source／arrival、normal-and-stale-source、stale-arrival、preservation 等 JSON，以及 entry-black.png／ready.png。截图工具曾自动把一张图写入 Assets/Library 并 Add；已按本轮额外授权取消这三项误 Add，将证据保存在实际 Library，保留原 Assets/Library.meta 与其他内容。

正式 K5／V10 接缝仍属于 8.3；本批仅验证独立入口与模拟加载，未运行 Player 构建，也未开始第二批道具或后续自动分信／同事演出。切入 S10 后停在 ReadyForAutomaticWork 属于当前批次的正常终点。

## 第二批：2.1–2.3，S10 场景与道具

对应 S10.1 的四加一篮、纸鹤／便条及背景工作氛围，并为 S10.2／S10.3／S10.4 预备角色、路线和镜头引用。第1批的入场已接入本批呈现；终点仍为 `ReadyForAutomaticWork`。本批不播放自动分信、年轻同事走近／对白或最终回拉。

### 本批挂载和实际资源

- `H3 Chapter Flow` 上的 `PostOfficeS10Scene` 统一接管 S10 道具与坐姿循环，监听 S10 准备／取消事件，不推进流程。
- 直接引用作者的 `S10Basket/S10_FifthBasket`。S10 启用第五篮，并关闭同父级 `Pens_518`、`Mail_Stack_2.001`；退出或 Restart 时恢复杂物原显隐。原四公篮、篮子 FBX／材质和所有桌椅摆放保留。
- 原 `S1 Opening/NPCs` 两位同事沿用原位置和工作动画，新增的 `SetS10Working` 仅允许尾声显示原循环；S01／S04／S06 继续原规则。
- 作者放置的 `Character_Male_Jacket_01` 对齐左侧 `PostalOffice_MODELS/Desk (1)/Office_Chair.001 (1)`，角色根位于约 `(3.882, 0.008, 1.641)`。新循环从现有男同事骨骼循环适配，重新贴合座面和双手工作高度；Animator 根运动关闭，不修改源 prefab 或原两份循环。
- `Note_Emilia`／`Note_Bodhi` 是篮子模型自带的纸片。原材质没有文字贴图，先添加两个 `S10 Text Placeholder` 子对象，内容为 `Sunday. Drag Bodhi along if I have to.` 与 `Emilia would...`。使用现有 AlegreyaSans-BoldItalic SDF 的场内文字，保留开放句语义，不增加 UI／提示／交互。正式手写美术未验，替换时可停用这两个文字子对象。
- 新增 `Assets/PostOffice/Animations/H5/PostOffice_YoungClerk_SeatedWork.anim` 为可编辑骨骼循环，不是最终表演或走路动画。原第五篮及年轻同事模型已交付；后续 VO／专用秒针和最终便条手写素材仍按原任务另行接入。

### 可编辑的路线与镜头引用

选中 `H3 Chapter Flow` 的 `PostOfficeS10Scene`，可查看 Inspector 引用及 Scene Gizmos；展开其 `S10 Scene Anchors`：

- `Fifth Basket Entry` 是箱口上方的到达点；`Fifth Basket Landing` 是篮内落点，供第4批接入，当前不接受点击送信。
- `Coworker Seated Home` 对应左侧工作位；`Coworker Stand Clear of Chair` 是起身后已离开椅子的路线起点。
- `Route 01 Aisle`／`Route 02 Around Desk` 绕过桌椅，再到 `Coworker Approach Left`。`Coworker Retreat Left` 是后退半步后的位置，两者均在默认座位视角的左侧。
- `Coworker Face Target`／`Camera Aligned to Left Coworker` 留给鼠标触发后的自动对准；此配置不触发自动转头或替玩家计入主动观察。
- `Pullback 01 Desk and Baskets`／`Pullback 02 Office and Clock` 是第7批的初步取景锚点，目前只预留路径，最终12秒速度／穿模／画面验收仍在第7批。
- `tableClock` 直接引用原 `H3 Chapter Flow/Clock`，未新建挂钟或启动秒针声。

配置菜单为 **ImPossible → PostOffice → H5 → Configure S10 Scene and Props**，已执行并保存。重复配置不会复制角色、纸片文字或锚点，并保留已存在锚点的手动微调；重新生成坐姿动画前须确认其已 Add／Edit。

### Henry 手动复核

1. Chapter 的 **Editor Play Start** 选择 **S10**，进入 Play，等待3秒渐亮。
2. 桌上应有原四只公篮、第五篮、纸鹤及两张便条；S10Basket 的笔和旧信堆不显示。移入／点击第五篮不高亮、不送信、不出现教程。
3. 右键环顾：原两位同事在原座位工作；左侧新同事坐在电脑后工作，脚和椅子位置稳定，工作循环不带走人物根。
4. 暂停／恢复检查动作；Restart 应回 V00，第五篮及新同事隐藏，笔和旧信堆恢复。分别从 S04／原流程进入 S06，S10 道具不应混入，原两位同事按各阶段规则出现。
5. 本批不会让左侧同事走来或说话；路线仅在 Scene 中查看，实际起身／步行／对白留第5批。自动分信从第3批开始。

### 本批文件清单

新增并 Add：`Assets/Scripts/PostOffice/H5/PostOfficeS10Scene.cs`、`Assets/Editor/PostOffice/H5S10SceneSetup.cs`、两份脚本 `.meta`、`Assets/PostOffice/Animations/H5.meta` 及新循环 `.anim`／`.meta`，共7项。

已有文件更新：H5 `PostOfficeS10Controller.cs` 增加共用暂停状态查询；`PostOfficeAmbientWorkers.cs` 增加 S10 工作显示接口；`PostOffice.unity` 挂载和配置；本说明及 change 的 proposal／design／spec／tasks 同步本批范围与结果。沿用原 Edit／Add，未删除受控文件、未改 Kx 文件、Build Settings、Package 或共享字体资源。

### 第二批验收记录（2026-11-06）

- Unity 6000.3.23f1 本轮编译通过。先保存 Henry 原有未保存的摆放，再挂载本批引用；原始基线3283个Transform无丢失，除新同事17处预期坐姿调整外，其余原物件的父子、位置、旋转、缩放和编辑显隐均保持。当前共3298个Transform。
- 两次 S10 Play 均进入 ReadyForAutomaticWork；第五篮启用、笔与旧信堆关闭，两张便条／纸鹤及三位同事正常显示。正面构图及左侧同事的实际截图已检查。新同事工作循环运行超过一分钟根位置不变，原两位同事的动画状态也实际推进；暂停时工作时钟不变，恢复后继续。
- 直接取消、禁用场景组件和 Restart 的清理通过：新同事／第五篮隐藏，杂物恢复，输入释放；Restart回S01，原同事与四类目标保留。第五篮没有 S1WorldTarget 或点击送信入口，不引入高亮／教程。
- 左侧靠近路线逐段以0.20米半径角色胶囊静态检测，无家具／墙体阻挡。默认26°／180°镜头下，靠近点在左侧约85°方向，可留出20°主动转动门槛；对准点到脸部目标的射线无遮挡。该结果是路线／取景配置检查，不冒充第5批的真实起身／步行或第7批的最终镜头验收。
- 从原S04开发入口自然运行49秒并继续V05／S05至S06 SupervisorTalk，S10物件全程隐藏、杂物恢复；S04周一及S06两位原同事均在原位工作，S06原主管对话框正常出现。本次没有重跑S06开包和出街区全流程。
- 已退出Play，恢复 Henry 本轮原先选定的 S10 开发起点和 Character_Male_Jacket_01 选择，场景已保存。ProjectSettings与两份原坐姿动画哈希未变；截图仅在实际 Library 下，没有新增 Assets/Library 截图开单。
- 检查中出现 UnityEditor.SceneView.DoOnGUI 内部 NullReferenceException 记录，保留窗口内未出现 H5／PostOfficeAmbientWorkers 脚本调用栈；另外一次合并“配置＋完整审计”的工具调用超过服务器5秒时限，但报告已生成，读回后再次独立保存成功。未清除用户 Console，也不宣称 Console 为零错误；本地 console-summary.json 保留了实际摘要。

证据目录 `Library/CodexH5Batch2/` 包含 baseline／scene-layout、configuration、s10-ready、pause、cleanup-and-restart、direct-cancel、s01-regression、s04-start／later、s06-regression、repeated-entry、anchors、preservation 和 console-summary，以及 s10-front.png／s10-left-worker.png。便条仍是文字占位；下一批3.1–3.3接自动分信，本批终点仍安全等待。

## 第三批：3.1–3.3，前三封自动分信

对应已批准的 S10.1 前半：入场后自动处理 L02／L03／L08 的随机排列。第四封 L05 在本批当时仅保存在顺序第四项；实际投递已在下方第4批接入。经 Henry 明确授权，本批编译、场景配置与专项 Play 验收已完成，3.1–3.3通过；该批完成时进度为9/25。

### 配置与本批行为

在 `H3 Chapter Flow` 的 `PostOfficeS10Controller.config` 中：

- `ordinaryLetterIds` 默认 L02／L03／L08，仅这三项在每次进入时洗牌。
- `fifthBasketLetterId` 默认 L05，不参加前三项洗牌；原作者数组／文字／类别／贴图绑定不重排。
- `ordinarySortingSeconds` 默认9秒，是三个工作时段的节奏参数，实际仍等待每个盖章完整回位和飞信实际到达；不能用过短参数截断动画。
- 入场遮挡下先通过原 `PrepareAutomaticDesk` 摆好三封普通信，避免渐亮时露出L01；3秒渐亮后以原 `BeginAutomaticDesk` 启动同一批。
- 动作、触纸换贴图和声音沿用 S1OpeningController，不复制分信动画，不改共用自动数据类。手动交互继续被S10输入占用阻止，右键环顾保持。
- 第三封实际入篮并完成本批时，阶段进入 `AutomaticFifthBasketTransfer` 等待，`OrdinaryCompletedCount` 为3，`LetterOrder` 末项仍为L05。本批没有第四封动作、第五篮标志写入或同事对白，也不显示“等待开发”等玩家UI。
- 取消／重开时，仅在原桌面仍属于本次H5会话时取消自动工作并恢复信／章；旧阶段票据和完成回调不能继续推进。

入口配置菜单仍为 **ImPossible → PostOffice → H5 → Configure S10 Entry**，会验证当前信件ID和节奏参数后保存；不新增组件或移动场景物件。

### Henry 手动复核

1. 选S10起点并Play。渐亮前桌面即为三封指定普通信，无L01；渐亮后不点击也开始盖章和送篮。
2. 三封分别使用自己原有的盖章材质，章回原位后信飞入对应公篮；完成数依次为1／2／3，不要求打开或翻面，不写入已读资格。
3. 右键转头时分信仍继续；点信、章、公篮、第五篮以及旧交互键都不能启动检查或第二个动作，不显示操作教程／错误提示。
4. 暂停、低帧和盖章／飞信中取消或Restart，检查回位、单次计数和旧回调隔离。重复Play检查前三封始终为指定三封的排列，第四项始终L05。
5. 三封全部入篮后应保持本批等待边界，不重复补信或提前处理第四封；显式Restart仍回V00。S01／S02／S04的共用桌面做短回归。

### 本批文件范围

更新现有 `Assets/Scripts/PostOffice/H5/PostOfficeS10Config.cs`、`PostOfficeS10Controller.cs`、`Assets/Editor/PostOffice/H5S10EntrySetup.cs`、PostOffice场景及本说明；验收结果已回写本change的tasks。目标均为原有Edit／Add，本批无新增受控文件、无Delete，不改信件源数据、材质、Kx文件或Build Settings。

### 第三批验收记录（2026-11-06）

- Unity 6000.3.23f1 编译通过，S10配置已通过原菜单验证并保存。现场保留默认9秒节奏；没有新增组件或移动美术。
- 100组固定种子检查覆盖前三封的全部6种排列，第四项始终L05；重复ID、L01、缺失ID、重复第四封及无效时长均被拒绝。原五封作者数据不变，自动处理不伪造背面／Archive已读资格。
- 三次独立S10启动分别观察到不同合法顺序。完整自然播放记录为L02→L08→L03：三次触纸均切换各自正确的盖章贴图并输出声音，三次飞行开始前四章均已回位；信抵达各自公篮内部才计数1／2／3。最终阶段为AutomaticFifthBasketTransfer，第四封未出现、第五篮标志仍为false，无教程或无效点击文字。
- 第一封触纸时将Time.timeScale设为0，跨多帧后工作时间、完成数和章位置保持；恢复后继续。第二封期间注入450ms主线程停顿，观察到最大deltaTime为Unity默认上限约0.333秒，三封仍各完成一次。注入连续左键／E并调用手动桌面接口均未开启检查或额外动作；右键注入实际转动约17.28°，自动工作继续。
- 盖章移动途中禁用H5组件、飞信途中Cancel及末尾Cancel均清理旧桌面，四章立即恢复，旧ticket不可再推进。飞信取消后显式Restart回到S01；拿信→不翻面放下→正确章→完整飞篮通过，旧H5计数保持0。
- 短回归通过：用现有桌面API和加速S01准备前置，真实完成五封及原自动段后，在正常速度的S02观察到三封完成并接V02；S04独立入口观察到实际盖章及前三次完成，H5全程未激活。本批没有重跑49秒整周或真实K5加载联验。
- 声音验证为运行时触发、SFX分路与实际混音输出：盖章触纸时声源在播放，采样峰值约0.528；复用原盖章／入篮录音与回调。该结果不替代最终混音听感验收或尚未交付的尾声秒针／VO。
- 退出Play后已恢复S10开发起点、原空选择和runInBackground=false，场景无未保存改动。当前3301个Transform逐项比较无位置／旋转／缩放／父子路径／显隐变化，原五封数据与S1、共用自动工作／邮件类及ProjectSettings哈希保持。
- Console中保留原SceneView内部异常与先前工具超时；另一次直接跳S02的试验因未满足S01完成前置而按预期拒绝，已改用完整前置复测通过。未清除用户Console；最终采样无编译失败、当前Console错误为0。不把工具诊断或无效夹具报错误记为H5运行错误。

本地证据位于实际 `Library/CodexH5Batch3/`：configuration-checks、natural-play、pause-check、boundary-cancel、flight-cancel-restart、stamp-disable、s01-regression、s02-regression、s04-work-observed、preservation、source-preservation及console-final。first-contact.png已检查；未使用会自动Add的Assets/Library截图路径。新增的Library检查片段不进入Perforce。

本批实际改动为上述三份已有Add脚本、PostOffice场景、本文档及tasks；没有新Add／Delete、没有改动Kx逻辑，未构建Player、未提交P4。后续仍从第4批开始。

## 第四批：4.1–4.4，未盖章L05进入第五篮

对应S10.1后半，以及进入S10.2前的持信准备。前三封实际完成后，L05跳过盖章，沿同一个飞篮／下落实现进入现有 `S10_FifthBasket`；落入后才单次提交第四封结果。随后从原信封外观复制一份非任务道具，约0.3秒拿起，在 `CoworkerIntro` 安全等待下一批；不提前播放同事走近、对白或秒针。

### 配置与操作

- 本轮已执行 **ImPossible → PostOffice → H5 → Configure S10 Entry**，给S10控制器绑定现有 `PostOfficeS10Scene` 及其 `fifthBasketEntry`／`fifthBasketLanding`，没有重建或移动篮子、锚点、NPC。
- 原 `ordinaryLetterIds`／`fifthBasketLetterId` 和9秒前三封节奏保持。L05的原ID、Close／UNDELIVERED类别、未盖章材质保持；第四步飞行沿用约0.58秒飞行＋0.16秒下落。
- `S10UnstampedTransfer` 仅接受单封、固定S10步骤及明确锚点，启动时还检查当前S10第四步和目标显隐；普通自动工作不能改投，第五篮也没有点击入口。入口和落点在飞行启动时锁定。
- 原 `CompleteAutomatically` 仍要求盖章；单独的 `CompleteUnstampedTransfer` 只供该显式模式使用，且该模式拒绝自动盖章。没有伪造已盖章或已读状态，没有添加第五种MailCategory。
- 第四封仅保留原纸张拿起声，不播放盖章声或新增落篮专属声／提示。原三封盖章和公篮落入反馈保持。
- 第五封仅复用一封原外观作为 `S10 Held Work Envelope`。其Collider关闭、S1WorldTarget移除，不进入邮件数据队列，也没有新正文、教学、评价或计分；取消／Restart会隐藏销毁该运行时道具。

Henry复核：选择S10并Play，不点击等待约3秒渐亮＋9秒普通信自动段；再观察L05直接飞入右侧金属第五篮。此时只有三次盖章，L05不换盖章贴图。落入后出现轻轻拿起下一封的表现，计数保持四封；Inspector的Phase应为CoworkerIntro、前三封计数3、第五篮完成勾选，任何桌面点击均不能继续分信。同事此批仍在左侧原座位工作。

### 第四批验收记录（2026-11-06）

- 本轮明确授权后的Unity 6000.3.23f1编译和引用保存通过。12项数据契约检查通过：普通信不能未盖章完成、原盖章后完成有效；专用第四步拒绝盖章／普通完成，只能显式完成一次；错误章节、缺失锚点、多封、循环或普通模式覆盖目标均拒绝。
- 自然播放顺序L03→L08→L02→L05，观察到三次盖章、四次完整飞行和落入，完成数依次1／2／3／4。L05飞行全程未盖章贴图、四章均在家位；到达前标志false，到达后仅一次变为true。记录的第四封飞行约0.746秒，符合原飞行／下落节奏；旧完成回调重复调用后计数仍为4。
- 过程中注入连续左键／E并尝试手动拿放、选章和送篮，均未触发并行动作、改投或教程文字。第四封到达前直接尝试推进阶段被拒绝。演出信已实际拿起，Collider均关闭且没有S1WorldTarget；等待后无第五封任务或额外计数。
- 第四封飞行中暂停，多帧时间／位置／计数冻结，标志保持false，恢复后正常到达。飞行中Cancel、直接Restart及普通信飞行中暂停／Restart通过：信／章恢复、旧ticket和回调无效、未到达标志不写入；Restart回S01。持信道具的直接取消也已验证无残留。
- S01／S02回归：用现有桌面API和加速S01准备前置，实际完成五封及原自动段，S02在正常速度处理三封并正常接V02，H5没有重入。S04短回归实际观察到自动入篮；S04期间请求S10专用转移或持信接口均拒绝且不替换原桌面。本批没有重跑整周、手机、S06或真实K5联合验收。
- Edit Mode恢复审计：原3301个Transform的路径、位置、旋转、缩放和显隐逐项保持；五封数据、贴图引用及ProjectSettings／原信件内容／S02与S04控制器哈希保持。恢复原S10起点、原选择和runInBackground=false，保存场景。所有截图与检查片段在实际Library，没有Assets/Library截图Add。
- 最终编译状态无错误；Console最后采样当前错误为0、警告为1：S04回归继续到V05时，WindowsMediaFoundation报告片源色彩信息回退，之后播放器记录一次解码停滞并回退占位。视频播放器和片源不在本批修改范围，该媒体诊断单列在warnings-final.json，未作为S10四封验收通过的依据。历史日志中的SceneView异常、上批遗留的无效S02夹具诊断和工具超时仍保留；当前Edit场景检查没有Missing Script。本轮首次配置曾因Editor处于Play而被安全拒绝，退出后配置保存成功。不清除用户Console。

证据：实际 `Library/CodexH5Batch4/` 下的contracts、natural-play、pause-check、prop-cancel、fourth-cancel-restart、direct-restart、ordinary-pause-restart、s02-regression、s04-regression、preservation及console-summary，另有fourth-flight.png／work-prop.png。

本轮8份实际改动：`Assets/Scripts/PostOffice/Common/PostOfficeAutomaticWork.cs`、`PostOfficeMailDeck.cs`、`Assets/Scripts/PostOffice/S1/S1OpeningController.cs`、`Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs`、`Assets/Editor/PostOffice/H5S10EntrySetup.cs`、`Assets/Scenes/PostOffice.unity`、本文档及本change的tasks。前两份经本轮授权p4 edit，其余沿用Edit／Add；无新Add／Delete，不改Kx逻辑、素材原件、Package或Build Settings，未构建Player或提交P4。当前进度13/25，第5批尚未实施。

## 第五批：5.1–5.3，同事开场与桌钟秒针

对应S10.2。第四封实际到达、下一封道具拿起后，同事从左侧原工作椅平滑起身，经既有可编辑路线走近；自动显示 `Bodhi...`，间隔约1.5秒后显示 `...Never mind. You're busy.`，第二句结束后退约0.35米等待。没有Next、姓名框或强制镜头转向。本批止于AwaitMouseTurn，鼠标有效转动门槛、Bodhi回应及镜头接管仍未实施。

### Unity配置和手动复核

本轮已执行 **ImPossible → PostOffice → H5 → Configure S10 Coworker and Clock**。`H3 Chapter Flow` 新增 `PostOfficeS10Coworker`，绑定原S10角色／路线、两份Legacy骨骼循环、桌钟 `SeecondArm` 和独立SFX／VO音源；没有新增挂钟或改变原时针／分针、篮子、家具和角色编辑摆放。字幕复制S01教程模板，由独立SubtitlePresenter频道显示，不替换原界面。

1. Editor Play Start选S10并Play。四封自动工作完成后，同事才起身；默认起身约0.75秒，沿原路线走近约5.11秒，步速字段 `Walk Metres Per Second` 默认0.95。全段约12.2秒，可在新组件调整起身／步速／两句停留／行间隔和退后时长。
2. 聚焦Game视图后，可按住右键向左看同事；镜头不会替玩家转向。字幕仅有两句对白，位置、AlegreyaSans-BoldItalic字体、字号、冷白和描边同S01模板。
3. 观察原桌钟：同事首句前秒针静止，首句时首次开始按每秒约6°步进；两句及退后后仍继续。组件 **Tick Start Count** 为1、**Current Beat** 为Waiting，H5 Phase为AwaitMouseTurn，四封完成数不再增长。不操作会持续等待；本批主动转动也不触发第6批尚未接入的回应。
4. 暂停／恢复、取消或Restart，检查同事／字幕／秒针无继续计时或旧回调；Restart从V00开始，不带走S10道具。

### 素材状态

- 使用已交付的Character_Male_Jacket_01。步行和交谈循环从现有S04动画重新绑定到该角色，Animator根运动仍由S10场景组件关闭；站起通过原坐姿到站姿的骨骼混合完成。
- 已找到钟模型原有的独立秒针，实际名称为 `SeecondArm`。只驱动这根针，原时／分针及S01快进表现不改。
- **专用滴答录音未找到，Tick Clip保持空；两句VO也保持空。** 当前有秒针动作和字幕，没有伪造滴答／配音，不用Clock Hands Rotating快进声替代。专用录音、循环接缝、音量和VO听感未验收。素材到位后直接在新组件绑定Tick Clip／First Voice／Second Voice；播放时会等待不短于VO的时长。
- DLG_S10_01／02的EN按当前已确认中文语义落地，ZH使用“Bodhi……”“……算了，你忙。”；正式英文VO到位后仍需核对逐字与配音节奏。

### 第五批验证记录（2026-11-06）

- Unity6000.3.23f1编译通过。实际播放发现Legacy自动采样覆盖起身混合，已改为手动采样后关闭该状态，再复测通过：站起开始臀部高度约0.716米，连续升至约0.957米，没有直接立起。
- 完整自动工作→Stand→Approach→FirstLine→Gap→SecondLine→Retreat→Waiting通过，只有四封到达后才开始，IntroductionCount和TickStartCount均为1。走路脚踝高度约0.067–0.154米；实际走近路径以0.18米躯干胶囊检测没有Walk Collisions阻挡。同事退到指定点误差为0，站姿取景已检查。
- 首句前秒针无变化；首句开始才启用，进入等待后的观察采样为9.36秒／54°，约每秒6°。自然运行无输入时相机偏转为0°；等待超过一分钟仍无自动回应、转头或多处理一封，FLAG_S10_CHAIR_TURNED仍为false。
- 首句中暂停，工作时间、对白时间、人物位置、秒针角度均冻结，恢复后按1.5秒行间隔及原两句时长继续；字幕字体、共享材质、字号、锚点位置和尺寸与S01模板实际比较一致，末尾清空，无Next或姓名框。
- 等待中Cancel及走近中暂停／禁用／Restart通过：人物隐藏回位、秒针恢复原角度、字幕根和持信道具清理、独立源停止、旧ticket／事件不能重启，显式Restart进入S01。S01拿信／不翻面放下／盖章／飞篮实际完成一封；S04短回归观察到两封自动完成，H5 Dormant、秒针静止、字幕未出现，独立源没有播放。
- 本轮人工鼠标输入未能在未获焦点的Editor中可靠注入，不把注入结果记为右键通过；原环顾条件和Look通道实际可用状态已检查，真实右键由Henry聚焦Game视图后复核。coworker-review.png为明确设置的测试取景，仅用于检查站姿，不是游戏的自动镜头或第6批门槛验证。
- 退出Play后恢复S10起点、原选择与runInBackground=false。原3301个Transform的路径／姿态／缩放／显隐逐项保持；ProjectSettings、原信件内容、S1TimePassage及S04控制器哈希未变。EN／ZH除新增两条外，当前工作区原有条目逐项保持。
- 最终Console采样无当前错误或警告；保留历史SceneView／AmbientWorkers退出异常、上批无效S02夹具及工具超时，不清除用户日志。本轮检查片段中一次查询不存在的InputSettings属性编译失败，已移除该查询；项目脚本编译通过，不将该工具诊断记为游戏运行失败。

实际证据目录 `Library/CodexH5Batch5/` 包含natural-play、pause-check、wait-cancel、disable-restart、s01-regression、s04-isolation、localization-preservation、preservation、source-preservation和console-summary；FirstLine／SecondLine及coworker-review.png已检查或留供核对，未创建Assets/Library截图。

### 文件与Perforce状态

新增8个Add项：`Assets/Scripts/PostOffice/H5/PostOfficeS10Coworker.cs`、`Assets/Editor/PostOffice/H5S10CoworkerSetup.cs`及各自.meta；`Assets/PostOffice/Animations/H5/S10_YoungClerk_Walk.anim`、`S10_YoungClerk_Conversation.anim`及各自.meta。

更新7份已有文件：S1OpeningController.cs仅增加字幕模板只读接口；PostOfficeS10Controller.cs接同事引用和真实完成守卫；PostOffice.unity绑定组件及两个独立AudioSource；EN／ZH各新增两条；本文档及H5 tasks回写。不改Kx逻辑、原美术／录音、Package或Build Settings，未构建或提交。

本轮checkout时P4提示EN have#15／head#16，ZH have#14／head#15。已保留本地工作区内容追加，不自动sync、resolve或覆盖队友版本；**提交前需要对这两份文件完成版本对齐／Resolve**。该状态不代表已处理提交冲突。当前change为16/25，后续从第6批继续。

## 第六批：6.1–6.3，鼠标意图、镜头接管与 S06 同款对白

2026-11-06 按 Henry 确认的范围实施，仅接到最终回拉前的安全边界。对应 GameDesign S10.3；本 change 已批准用实际鼠标转动门槛与平滑对准，替代旧中心±20°／三秒注视／A-D规则。

### 配置与可见流程

- 新组件 `PostOfficeS10Response` 已挂在现有 H5 流程对象，引用由 `ImPossible → PostOffice → H5 → Configure S10 Mouse Response and Dialogue` 配置。该菜单仅保存组件引用，不移动作者模型或创建额外场景 Transform。
- 同事说完前两句、退后后，进入 `AwaitMouseTurn`。仅本阶段的右键持续左右拖动有效；起始捕获帧和暂停／焦点恢复首帧不吃旧鼠标 delta，S01 原环顾停止写同一相机。无需 A／D，不显示操作提示。
- `Turn Threshold Degrees = 20`、`Maximum Degrees Per Second = 90`、`Mouse Degrees Per Pixel = 0.12`。绕世界竖直轴，保持无侧倾；方向以进入等待时同事的水平朝向确定。记录实际有符号转动，反方向会扣回进度，不把小幅往返累加成门槛；旧环顾和旧 FLAG 不计入。
- 达到门槛仅一次写 `FLAG_S10_CHAIR_TURNED`，同一 S10 输入租约锁住 Look／Move／Interact。`Alignment Seconds = 0.8`，位置／旋转从触发帧开始平滑过渡到既有 `alignedCamera`。
- 到位才自动显示 Bodhi 的 `What is it?`，默认1.5秒；隐藏对话框，`Hesitation Seconds = 1.5`；再显示 `Tell me.`，默认1.5秒。可分别调整两句时长，后续有VO时至少等待片段播完。最后进入 `Pullback` 并保持锁定，**第7批12秒回拉／3秒淡黑仍未实现**。
- 四句对白统一从 S06 的 `S06 Supervisor Dialogue` 模板在运行时复制到独立 Canvas：保留背景、说话人、正文、分隔线、字体／字号／布局，隐藏 Next，所有 Graphic 不接收鼠标射线。前两句为 Coworker，后两句为 Bodhi，中文说话人回退为同事；不改 S06 实例、其 Next 规则或 Kx 场景。旧第5批普通字幕样式仅是历史结果。
- EN／ZH当前本地文件缺少上一批两条文本，因此本轮补齐 DLG_S10_01–04；已有230／229条内容逐条保持，无重复键。03／04的英文核对了 `../docs/the-undelivered/en.md` 的“What is it?”／“Tell me.”；没有新造剧情台词。
- 专用秒针与四句VO仍为空引用；本批只验字幕／指针／时序和控制，不宣称声音听感通过。

### 验证记录与边界

实际证据位于 `Library/CodexH5Batch6`，不是 Assets/Library。完整正常速度S10记录在 `natural-input.json`，包括四封完成、两句同事对白、等待超过61秒、门槛及最后两句；截图 DLG_S10_01–04 显示实际游戏叠加UI。测试通过 Input System 的独立虚拟鼠标／键盘，走组件真实 Update 输入路径；为无人聚焦的Editor临时使用非资源化设置副本，最终恢复原行为并移除设备，不改ProjectSettings。该结果不冒充Henry亲手操作的听感／操控偏好验收。

- 不输入／只按A-D，等待超过61秒不接管；捕获帧巨大delta被忽略；有符号进度8→0→-8→0→19→0不触发，达到约20.23°才单次触发。数值转速上限90°/秒，Quaternion测量小角度有约0.5°/秒的数值误差。
- 实测对准游戏时间约0.801秒；到位才出现第三句，迟疑约1.502秒，四句说话人／文本／源样式一致，Next隐藏。对准和迟疑各暂停超过1秒，姿态／计时冻结，恢复不赶进度；持续右键和A-D不能争写已接管镜头。最后清空对白、保持四封完成数并停在Pullback。
- `CancelAlignment.json`：同事初始就在画面中心、已有旧FLAG，仍不自动触发；2920×1825（16:10）可达门槛，对准中取消，旧ticket被拒、字幕／秒针／道具清理、输入释放，Restart回到S01。
- `DisableHesitation.json`：3840×2160（16:9），迟疑中禁用响应组件会取消所属S10，旧ticket失效并完整清理；Restart回到S01。
- 首轮遇到隐藏S06父画布的空引用，已修正为包含隐藏父级的查找并重跑；退出Play时发现旧 `ambientWorkers?.` 不识别已销毁Unity对象，改为Unity空值检查。测试夹具另遇到临时默认InputSettings被释放和委托被JSON序列化的问题，分别修正恢复方式／结果过滤；这些工具诊断与实际玩法断言分开记录，不清除历史Console来冒充无错误。

### 审核文件与手动复核

本批新增4个Add项：`Assets/Scripts/PostOffice/H5/PostOfficeS10Response.cs`、`Assets/Editor/PostOffice/H5S10ResponseSetup.cs`及各自`.meta`。

更新已有的 `PostOfficeS10Controller.cs`（单一输入租约／完成守卫）、`PostOfficeS10Coworker.cs`（独立S06样式副本和四句字幕）、`PostOfficeS10Scene.cs`（已销毁对象清理）、`PostOffice.unity`（组件引用）、EN／ZH、本文档及H5四份规划。未改S1源码、S06源码、Kx逻辑、原美术／录音、Package或Build Settings。

手动复核：Editor Play Start保持S10，Play后等待同事退后；先只按A-D／小幅往返，应继续等待。聚焦Game，按住右键朝左侧同事拖动约20°，应平滑对准并自动播完两句，Next不可见，迟疑时无正文。继续拖动／点击不应转开或重复；最后停在Pullback安全边界。可在新组件修改门槛、限速、对准与对白时长。

Perforce仍提示EN have#15/head#16、ZH have#14/head#15；提交前需版本对齐／Resolve。本轮不自动sync、resolve、构建或提交。

补充最终结果：`LockedClicks.json` 验证持续右键和交替左键连点仍只有一次接管、四封完成数保持，最后锁在Pullback；禁用后清理并Restart回S01。`preservation.json` 最终为Edit、场景干净、3301个Transform无差异、Editor起点S10、原选择及GameView索引6恢复，临时设备为零；所有ProjectSettings文件哈希保持。最终编译通过，历史Console仍保留本轮工具夹具诊断、Editor Play状态内部Assertion及第三方空测试程序集警告，未把这些记录清空。当前 **19/25**，6.1–6.3完成，第7批尚未开始；本轮未构建、提交或归档。

## 第七批：7.1–7.3，最终回拉、静默与黑场完成

2026-11-06，Henry确认本批目标、五份checkout／四项新增Add、本轮编译、场景配置与专项Play。对应主GameDesign的S10.4及本change已批准的鼠标接管后尾声：最后一句完整结束后才启动回拉，不增加玩家操作或结尾文字。

### 组件、场景与演出

`PostOfficeS10Ending`已挂在现有H5流程对象；菜单 `ImPossible → PostOffice → H5 → Configure S10 Ending` 配置引用并保存PostOffice。`Pullback Seconds=12`、`Fade Seconds=3`，均可在Inspector调整。

路径使用`PostOfficeS10Scene.pullbackRoute`的三个既有锚点：第一点沿用对准同事的镜头，运行时以真实接缝姿态覆盖缓存首点，避免先跳回某个预设位置。中间点为(-2.05, 2.3, 4.42)，终点为(-3.2, 3.1, 4.65)；校准的是这两个H5镜头锚点，作者家具、篮子、钟和人物工作位不移动。位置和朝向方向采用连续曲线，整段慢起慢停，不改Camera的FOV、近裁面或玩家原开场角度。

最后一句结束即隐藏对话框，镜头缓慢离开同事并升高，逐渐带出桌面、四公篮与第五篮、办公室／书架和原桌钟；同事使用原短交谈循环的无声上身动作，根位置保持。演出用信在开头0.3秒内撤销原18cm抬高、轻放回桌面，不播放落信声、不增加信件或完成数，避免无身体宽景里悬着纸。之后3秒渐黑，只发布一次既有`Completed(generation)`边界；不加THE END、主题卡、名单、Loading或Street Demo卡。

黑场保留独立遮罩和S10输入租约，直到Restart／取消／禁用清理，不恢复桌面交互。`Completed`表示正常结束；原`Cancelled`语义不作为正常完成使用。第8批的恢复总验收、正式加载交接与K5真实主线联验不在本批自动勾选。

### 声音隔离与素材边界

回拉开始时仅排除已绑定的S10桌钟`tickSource`，其他已加载场景音源按当前mute／播放状态留快照，静音并暂停；持续覆盖之后才出现的音源。取消／新局／禁用时恢复原静音状态并只UnPause此前在播的源，不调用Play重新播放旧片段。未改AudioListener、Mixer参数或AudioSource.volume；原S1的StopAll在退出时把房间声阶段音量归零，仍按既有逻辑执行，与玩家Mixer／总音量设置分开。

正式专用秒针／VO仍未交付。本批原配置下回拉为静音，指针与流程可验，**不能宣称已听到正式滴答**。将来只需在`PostOfficeS10Coworker.Tick Clip`绑定正式循环；原快进转针声没有替代使用。声音路由检查使用过仅在内存创建、全零样本的临时探针；它不是音效素材，不进入场景资源或P4，也不作为听感验收。

### 文件范围与手动复核

新增4个Add项：`Assets/Scripts/PostOffice/H5/PostOfficeS10Ending.cs`、`Assets/Editor/PostOffice/H5S10EndingSetup.cs`及各自`.meta`。修改既有`PostOfficeS10Controller.cs`（结尾完成守卫与黑场输入租约）、`PostOfficeS10Coworker.cs`（无声交谈采样接口）、`PostOffice.unity`（组件及两处镜头锚点）、本文档和H5 tasks。未改S1、S02／S04／S06或Kx源码、原信件／材质、Shared音频源码、Package、Build Settings和原录音。

手动复核：保持Editor Play Start=S10，Play后等待四封和同事两句，右键向左拖约20°。Bodhi两句结束后不再操作，确认镜头从对准取景连续回拉、同事无声交谈且不露Bodhi身体，约12秒后3秒渐黑；最后保持黑场。中途暂停应冻结镜头／指针／遮罩计时，恢复续接；Restart从V00开始。未来名单接收可订阅同一`Completed`事件，但本批不虚构名单内容。

### 本批最终验证（2026-11-06）

- `natural.json`：作者配置从四封自动分信自然进入同事、右键门槛、最后两句，再进入回拉／渐黑／Completed。游戏时钟记录约12.002秒＋3.002秒；回拉和渐黑分别暂停超过1秒，姿态／遮罩／指针计时冻结，恢复续接；完成只一次，继续拖动／连点不能转开，最后无屏幕文字或视频残留。路径采样／实际相机无争写，碰撞检查无阻挡。正式滴答为空时，回拉输出RMS为0；这证明当前静音，不代表正式秒针听感通过。
- 回拉画面经过逐帧复核，先前占位构图和中间校准图仅保留为历史。最终末帧见 `final-wide.png`，其路径在最终朝向配置后通过 `RestartCompleted.json` 重新走完：同事留在画面，四公篮／第五篮／钟及办公室可辨认，不裁到第五篮下沿，不见Bodhi身体；演出信已放回桌面。没有改变12／3秒参数或核心时钟。
- `CancelPullback.json`、`DisableFade.json`、`RestartCompleted.json`：三项最终结果errors均为空，分别覆盖回拉中取消、渐黑约0.26透明度时禁用、完整黑场完成后Restart；旧ticket被拒、遮罩和音源隔离清理，回到S01Opening。原静音／源音量以及用户设为0.37的总音量和Mixer值保持，完成后的正常新局清理仍让房间阶段音量归零。最初夹具误把这个既有StopAll行为视为音量污染，修正验证口径后重跑，历史失败文件仍保留。
- 声音专项用全零内存片段验证tick源在回拉／渐黑中不被静音，其他13个含探针的音源被暂停／静音，晚创建音源也被覆盖；探针原本静音和未静音状态恢复。探针已销毁，`Tick Clip`及tickSource.clip最终仍为空，无新声音文件。无声交谈实际骨骼变化约35.76°。
- `preservation.json`：退出Play、场景干净，3301个Transform保持，仅两个H5回拉锚点的预期变化；其余父子／位置／旋转／缩放／编辑显隐无差异，所有原AudioSource的编辑音量和mute保持，ProjectSettings文件哈希无变化。原S10起点、原选择恢复，AudioListener为原值，临时输入设备为零。

本批22/25，7.1–7.3完成。第8批全恢复矩阵、正式入口整合及真实K5联验尚未开始，不以本批独立展示替代。编译通过；Console中仍保留更早的Editor Assertion与夹具JSON诊断，不清除历史记录来宣称全空。未构建Player、提交P4或归档。

## 2026-11-09 结尾构图修正：玩家空座位保持画外

Henry指出旧末帧露出没有Bodhi模型的玩家空椅子。本批只调整两个既有镜头锚点和配置工具，不隐藏椅子、不移动家具／同事，不增加主人公模型。镜头在座位附近小幅后退／侧移并向上展开，将玩家椅子留在画面下方以外；同事保留左侧，桌面、五篮、书架及桌钟依次展开。原60°FOV、相机投影、约12秒镜头／3秒渐黑、对白、输入锁及声音逻辑保持。

场景已挂好，无需重新挂脚本。`H3 Chapter Flow/S10 Scene Anchors` 下两处现行参数如下；`ImPossible → PostOffice → H5 → Configure S10 Ending` 会应用同一组配置，避免以后重配恢复旧路径。

| 锚点 | 世界位置 XYZ | 世界旋转 XYZ |
| --- | --- | --- |
| Pullback 01 Desk and Baskets | -1.3, 2.8, 4.3 | 22, 133, 0 |
| Pullback 02 Office and Clock | -1, 3.8, 4.7 | 40, 170, 0 |

本批证据位于实际`Library/CodexH5Framing_20261109`，不在Assets下、不新增Perforce Add：

- `candidates.json`及当前`candidate-16x9/16x10-*.png`：两种相机输出比例各61处取景，真实URP红／绿替换差分检查整张玩家椅子，最终各位置均0像素；旧路径阳性对照各7301像素。`dense-frustum.json`进一步用1001个路径点保守排除整张椅子的Renderer包围盒。`first-candidate`／`second-candidate`为未采用的中间校准；第一版自定义绘制的对照为0，不能作为通过证据，最终改用实际相机渲染差分并验证阳性对照。
- `natural.json`及`pullback-*.png`：真实Play自然跑完四封、同事、Input System鼠标路径、最后两句，再执行回拉／渐黑。实测12.001秒＋3.002秒，完成事件一次，四封计数保持；两种暂停均冻结姿态／计时，恢复后续接，无镜头争写或Walk Collisions阻挡，桌面四公篮／第五篮／桌钟均在运动中可辨认。`pullback-end.png`是实际游戏末帧。
- `restart.json`：完整黑场后NewGame返回S01Opening，S10为Cancelled，遮罩和呈现清理，第五篮／年轻同事隐藏，无临时输入设备，AudioListener音量1且未暂停。
- `preservation.json`：退出Play后场景干净，原3301个Transform均保留，仅上述两个锚点改变；原开场相机位置／旋转和FOV、S10开发起点、选择、背景运行设置与音源编辑值恢复；ProjectSettings与S10运行时结束脚本哈希保持。校准／验收辅助代码只保留到Library，已从Editor配置脚本移除。

手动复核：`Post Office Chapter One Controller → Editor Play Start`保持S10，进入Play，等待四封自动处理和同事两句后右键朝他转动。Bodhi最后一句结束后观察整段镜头：玩家座位不入镜、同事仍在左侧无声交谈、五篮及桌钟可辨认，约12秒后3秒渐黑。可以中途暂停／恢复，再在黑场Restart确认回到开场；检查16:9／16:10时不要只看末帧。

CLI连接本轮返回401，重启现有检查服务后仍未恢复；已通过Editor配置菜单与临时专项夹具完成编译／保存／Play验证，未修改Pipeline包或项目Unity版本。历史UIElements诊断保留，专项断言通过不代表整个Console无历史错误。专用秒针／VO仍未交付，原配置结尾为静音，正式听感未验。本轮9.1／9.2完成，H5为24/27；原8.1–8.3仍待办，不扩展为K5真实联验。未构建Player、提交P4或归档。


## 2026-11-09 同事等待四秒后自动接管

现行规则覆盖第5／6批的无限等待历史：同事完成两句并退后进入AwaitMouseTurn后，开始默认4秒计时。此前主动朝同事实际转动达到20°时优先触发；未达标到时自动接管。两路从当前姿态约0.8秒平滑对准，再接原两句对白和12秒＋3秒结尾。主动达标才写FLAG_S10_CHAIR_TURNED，超时不写；同帧优先主动输入，暂停冻结，取消／禁用／Restart清零。

等待秒数在PostOfficeS10Response的Automatic Turn Delay Seconds调整，默认4，无需新增对象或挂脚本。本轮仅改该响应脚本及四份规划／本说明，不修改场景配置；原第8批三项仍待后续。

本轮Unity编译与9组专项Play均通过，证据保存在实际`Library/CodexH5AutoTurn_20261109`，不在Assets下、不新增Perforce Add：

- `Idle.json`：作者配置正常速度自然跑完四封、同事开场和退后；等待零起步，4.001秒有效等待后接管，主动回头标志仍为false。Time.timeScale=0与额外阻塞控制各保持超过1秒，等待／姿态／指针计时冻结，释放后继续。对准约0.800秒，迟疑约1.502秒，回拉12.000秒＋渐黑3.003秒，完成事件一次、四封计数保持；回拉期间玩家椅子的Renderer包围盒未进入实际相机视锥。
- `Manual.json`／`Wrong.json`／`Small.json`：使用临时Input System鼠标驱动真实Update。有效朝同事转动约0.630秒即提前接管并写主动标志；反向或不足门槛分别在4.004／4.004秒才自动接管，不写主动标志。`Config.json`仅在Play实例将等待改为2秒，实测2.001秒，Edit默认仍为4。
- `Race.json`：夹具仅将等待及转动进度安排到临界值，再通过真实鼠标输入驱动本帧，主动路径胜出、标志为true，对准和接管计数均一次；没有同时启动两条流程。
- `Cancel.json`／`Disable.json`／`Restart.json`：等待中断后计时归零，旧ticket被拒绝；继续运行超过原等待期限，无遗留超时接管。Restart回到S01开场。九组记录的专项错误列表均为空，不据此宣称历史Console已清空。

`editor-before.json`／`editor-after.json`及`preservation.json`记录编辑状态审计：最终退出Play、场景干净，保留S10开发起点、11个音源编辑值、总音量及暂停设置，临时输入设备为零。3301个Transform没有增删；期间BlueHouseNote的位置从(0.000685,-0.000541,0.000017)变为(0.000748,-0.000602,0.000017)，场景磁盘哈希也发生变化；本轮测试夹具不保存场景，保留这处另行保存的美术摆放及当前Room_Shell选择，不将其归为计时功能修改或回退。其余3300个Transform、H5控制器／结尾脚本／结尾配置工具和全部ProjectSettings哈希保持。专用秒针／VO仍未交付，本轮不追加听感验收；未构建Player、提交或归档。

人工复核：保持Editor Play Start=S10，等同事说完退后后不动鼠标，应约4秒后平滑对准并继续对白与结尾；再次Play，在4秒内按住右键朝同事转动约20°，应立即走同一对准流程。等待中暂停几秒后恢复，应只计算剩余有效等待；可在Inspector调整Automatic Turn Delay Seconds后再试。

## 2026-11-09 五封预摆与第五篮角度

对应S10.1的工作桌面及S10.2前的持信接缝，覆盖此前第3／4批分阶段生成外观的历史规则。当前入场遮挡下，三封普通信按原随机顺序占用前三层，同时预摆L05及演出道具在原信堆第四／第五层。两份预摆外观无Collider输入、无任务资格；第四步工作信在同一帧接过原预摆姿态，随后从该位置飞行，第五封直接沿用原实例拿起，不补一封可处理任务。完成数仍为4。

实际修改仅`PostOfficeS10Controller.cs`及`S1OpeningController.cs`的S10适配，加本change四份规划和本说明。控制器在准备普通桌面后调用`PrepareS10EnvelopeStack`；普通会话不创建预摆。预摆材质各自独立，避免原普通信落印时串改第五封贴图；清理外观时同时释放自有运行时材质，保留源材质和贴图资源。

第五篮现有落点与篮体已同为约38.426°水平旋转，本轮无需改篮体或重挂引用。仅未盖章S10投递捕获这个旋转，沿原约0.58秒飞行平滑对齐、约0.16秒下降；未传入目标旋转的原公篮飞行仍保持起始姿态，投递完成回调及声音规则不变。

手动复核：Editor Play Start保持S10，Play时观察8:43 AM渐亮后的五层信堆；前三封逐一飞走后应自然剩下后两封，不应先空桌后出现信。第四封平躺对齐右侧第五篮、保持未盖章外观；随后第五封从原位拿起。可在飞行中暂停／恢复，或拿起后Restart确认回到S01。

本轮编译与最终专项验证通过，证据在实际`Library/CodexH5FiveEnvelopes_20261109`：

- `Natural.json`：正常速度从入场自然运行至Completed，493帧入场检查确认五封，后两封静置时位置不变；第四封飞行的缓存起点与预摆第四层逐值匹配，第五封拿起前后实例ID一致。15次箱口附近及下降时的角度检查确认与落点旋转一致；264个可见模型包围盒角点均位于篮体长宽范围。完成数4、结束通知一次，同事与四秒保底接管继续；回拉约12.004秒、渐黑约3.004秒。
- `CancelEntry.json`／`CancelFourth.json`／`DisableOrdinary.json`／`RestartHeld.json`：在入场、第四封飞行、前三封工作和拿起第五封后取消／禁用／重开，旧ticket失效，预摆／持信及其自有运行时材质均释放；Restart回S01。自然流程还检查待处理道具及飞行中暂停冻结，恢复继续。
- 提前预摆的材质专项确实发现源信盖章会串改第五封，失败记录保留为`material-isolation-before-fix.json`；最终使用独立材质后，自然流程30456次贴图检查及上述中断组的材质检查均通过。`*-before-material-fix.json`为修复前结果，不算最终通过证据。`RestartHeld-before-descent-check-correction.json`记录夹具将“进入箱口3厘米范围”误当“已经下降”的一次过严断言，现按真实下降阶段检查并重测通过；没有因此放宽实际落点角度。
- `shared-regression.json`：使用现有公开桌面API及开发视频跳过，加速走完S01五封、S02自动三封、Stay、V04到S04首批自动工作；543次原公篮飞行样本保持起始旋转，H5无活动会话／预摆／持信残留。仅是共用动画和清理短回归，不记为第8批整章交付或K5联验。
- `entry-clear-five.png`／`fifth-basket-aligned.png`为实际Game截图；`preservation.json`核对3322个场景Transform与11个音源编辑值无差异，场景文件及全部ProjectSettings哈希不变，保留S10开发起点、背景运行与总音量设置，最终退出Play且场景干净。原选择为空、期间变为boxempty，保留当前选择；无场景保存和新增资源Add。历史Editor UIElements诊断未清空，不宣称整个Console无错误。

本批11.1–11.3完成，当前29/32；第8批三项及正式声音／真实主线素材条件保持独立。未构建Player、提交或归档。

## 2026-11-09 S10自动演出黑框（历史，现行收框时点见第18批）

对应S10.1自动工作至S10.2同事开场：前三封自动分信开始后，复用原S1 Canvas上下各8%屏高黑框、约0.6秒平滑展开；跨第四封投递、第五封拿起和同事两句开场保持。进入AwaitMouseTurn时约0.6秒收起，同时按原规则开放回头并启动4秒保底接管，不新增停顿。自动工作原右键环顾、对白样式及结尾保持。

实际代码只改PostOfficeS10Controller：在阶段进入时设置显示目标；第四封准备新桌面会重置共用UI，因此成功准备后同帧立即恢复完整黑框，避免闪断或第二次展开；取消／禁用／Restart立即清理。S1黑框算法、场景、输入所有权和原章节代码不改，无需重新挂载或保存场景。

人工复核：Editor Play Start=S10，Play观察自动分信开始时上下黑框逐渐展开，第四封飞入第五篮后保持，同事说完并退后时平滑收起。此时可按住右键朝同事回头，或不动等待4秒自动接管。展开／收起中暂停应冻结，Restart应回到V00且不残留S10黑框。
本轮编译与专项Play已完成，证据在实际`Library/CodexH5Letterbox_20261109`：

- `Natural.json`：正常速度自然跑完S10，黑框展开约0.596秒、收起约0.597秒，途中实际采样均有中间状态；9778次上下尺寸／8%高度／不拦截鼠标检查、2619次第四封至同事阶段连续保持检查通过。展开和收起中分别暂停超过0.5秒，框体冻结，恢复后继续；四封计数、4秒保底接管和最终完成一次保持。
- `Manual.json`：真实Input System右键输入提前触发原20°门槛，收框仍正常完成；主动标志为true、对准只一次，进入Bodhi回应时黑框已完全隐藏。自动路径仍不写主动标志。
- `CancelFourth.json`／`DisableIntro.json`／`RestartFade.json`：第四封、同事开场、收框中分别取消／禁用／Restart，立即清除显示及目标，无旧ticket推进；Restart回S01。
- `shared-regression.json`：经现有公开桌面API和开发视频跳过，从S01五封自然接S02、Stay／V04到S04首批自动工作；968次检查确认S01教程无框、S02及S04原自动阶段黑框完整，554次原公篮飞行姿态保持。此短查不记为第8批完整主线联验。
- `work-frame.png`、`coworker-frame.png`和`turn-no-frame.png`为实际Game截图；同事对白仍位于可读区域。`preservation.json`核对3322个Transform和音源编辑值无差异，S1／Response／场景及全部ProjectSettings哈希保持，恢复Edit、干净场景、S10起点、原选择与背景运行设置。本轮无需场景保存／新增资源Add。

初次夹具在安装前将S1的GameObject类型canvas误读为Canvas导致工具运行错误，修正后以上五组全部通过；不将那次失败算作玩法故障或有效通过证据，不清除历史Console。12.1–12.2完成，当前31/34，第8批三项和正式素材／K5联合验收保持独立；未构建Player、提交或归档。
## 2026-11-09 第五篮保留NewLetter

对应S10.1第四封实际投递结果。复用作者摆放的`S10Basket/S10_FifthBasket/LaterEndingLetter/NewLetter`，在PostOfficeS10Scene的Delivered Letter引用中绑定。入场、前三封和第四封飞行中隐藏；原控制器确认实际投递、完成数为4并进入FifthLetterPickup后，场景呈现组件开启该对象，后续同事／镜头回拉中保持。最终Completed全黑时按原场景清理关闭，取消／禁用／Restart也关闭。

本次只改PostOfficeS10Scene显隐逻辑及PostOffice中该物件引用；不改投递控制器、飞行动画、模型父级／位置／旋转／缩放／材质，也不增加完成数或复制新模型。作者原未保存的场景调整已先保存，之后的场景保存仅新增deliveredLetter引用一行。其他场景由原显隐规则保持该对象关闭。

手动复核：Editor Play Start=S10，Play后观察第五篮，前三封和第四封飞行期间不应提前出现新信；第四封落入后，篮内开启你已摆好的NewLetter，之后回头及结尾镜头仍保留。Restart后回到V00，重新Play S10时NewLetter应再次从关闭开始。
本轮编译、挂载与专项Play通过，证据在实际`Library/CodexH5DepositedLetter_20261109`：

- `Natural.json`：正常速度运行完整S10，2525次投递前检查始终关闭，第四封实际完成后开启，7426次后续检查持续显示；模型实例、父级、局部位置／旋转／缩放和材质引用均保持。完成数仍为4、通知一次；显示后暂停超过0.5秒仍保留，后续对白／回拉保持，最终全黑才清理关闭。`new-letter-in-basket.png`为实际Game画面。
- `CancelBefore.json`／`CancelAfter.json`／`DisableAfter.json`／`RestartAfter.json`：到达前取消、显示后取消／禁用／重开均恢复关闭，旧ticket无效；重开从S01开始。每次新Play都重新从默认隐藏开始，无新增模型。
- `shared-regression.json`：通过现有桌面API和开发视频跳过，从S01五封经S02／Stay／V04到S04首批自动工作，全程NewLetter保持关闭；原框体与公篮飞行短查也通过。只记显隐隔离和短回归，不替代第8批正式主线联验。
- `scene-authored-before.unity.txt`保存作者原未保存摆放的已落盘快照；相对此快照，场景只有`deliveredLetter: {fileID: 1914294813}`新增一行。`preservation.json`核对3323个Transform和音源编辑值无差异，S1／S10控制器及全部ProjectSettings哈希保持。测试结束编辑器曾标记dirty，`editor-copy.unity`与当时磁盘场景逐字节一致，因此重新保存清除标记；未回退作者摆放。最终退出Play、场景干净、NewLetter默认关闭，S10起点／原选择、背景运行和总音量保持。

13.1–13.2完成，当前33/36；第8批三项和正式素材／K5联合验收仍独立。无新增资源Add、Player构建、P4提交或归档。
## 2026-11-09 关闭邮局背景脚步

Henry确认本项影响整个PostOffice共用场景，区别于前面仅S10的优化。仅移除背景／远处脚步的场景Clip绑定并禁用专用AudioSource，保留素材、房间底噪、交互声、玩家行走步声和视频音轨；不改运行时代码／Mixer或Kx街区。场景原三个专用音源组件引用仍保留，旧音频配置检查不会因此阻断房间／交互声音。

场景仅三行配置变化；14673次到期／启用／视频恢复／Restart检查不播放背景步声，房间与交互源非零输出、真实S02行走约1.656米仍有步声且坐回停止。S01五封→S02／Stay／V04→S04短回归errors为空，其他10个音源全部配置保持。详见Docs/S01PostOfficeAudio.md及实际Library/CodexPostOfficeNoAmbientSteps_20261109。最终退出Play、场景干净，3323个Transform和所有PostOffice脚本／ProjectSettings保持，S10起点和当前选择保留，临时设备为零。

14.1–14.2完成，当前35/38，第8批三项继续独立待办；无新增Add、主动Unity编译、Player构建、P4提交或归档。

## 15. 第五篮近景入场、七封连续工作与安全打断（2026-11-09）

Henry确认本批三项规划、配置脚本checkout、编译／场景保存及专项Play；35/38追加三项后完成为38/41。原8.1–8.3不在本批，正式秒针／VO与真实K5接缝仍独立待验。

### 当前表现和可调配置

- 黑幕下预置完整上下各8%黑框，渐亮首帧即存在。约3秒渐亮后隐藏一次性时间卡，保持第五篮近景3秒，再1.5秒平滑回原桌面位置与26°角度，之后才自动分信；不会先开工再移动镜头。
- 新增且唯一的场景Transform为`H3 Chapter Flow/S10 Scene Anchors/Basket Introduction Camera`，世界位置(-2.13,1.145,3.425)，角度约(31.316,221.743,0)。引用在`PostOfficeS10Scene.basketIntroCamera`；此锚点独立于既有结尾路径。没有移动篮子、标签、便条或原家具。
- 开场七封：原三封随机信＋L05＋同组普通三封的工作延续。后三封复用原内容／材质，预摆时使用独立运行时材质，换会话同帧继承预摆位置再销毁预览及材质。没有临时弹出、回堆顶或无限补信。
- L05保持不盖章入第五篮，实际到达才开启原NewLetter并写原标志。`CompletedLetterCount`仍表示原四封剧情结果；`ContinuationCompletedCount`表示后续工作，单独计数。第五封不再是悬停持信道具。
- 第四封完成即启动后三封正常自动盖章／飞篮，同时同事走近。每封节奏`continuationLetterSeconds=2.8`。同事首句请求`StopContinuationAtSafeBoundary()`，仅S10延续会话接受安全停工：不开始下一封，当前章完整回位、飞信实际到达才结束；若正处两封之间则立即结束。剩余未处理信留桌，不计入四封剧情结果。
- 同事两句及退后和动作安全收尾都完成后，才进入AwaitMouseTurn，原黑框0.6秒收起、主动回头／4秒保底、0.8秒对准、对白和12＋3秒结尾保持。

### 本批改动文件

- `Assets/Scripts/PostOffice/H5/PostOfficeS10Config.cs`：近景、回桌与工作延续时长。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs`：入场内部镜头顺序、并行延续会话、独立计数和安全边界。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Scene.cs`：独立近景引用。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Coworker.cs`：首句停工请求及等待安全结束后开放回头。
- `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`：七封预摆、换会话连续姿态及仅限S10延续工作的安全停工入口。
- `Assets/Scenes/PostOffice.unity`：三项配置、近景锚点与引用；既有结尾锚点、模型及音频配置保持。
- 本交接说明和H5 proposal／design／spec／tasks。无新磁盘资源或Add／Delete，本轮没有构建、提交或归档。

### 实际验收与证据

证据在实际`Library/CodexH5BasketIntro_20261109`，未写入Assets/Library。

- Unity6000.3.23f1编译通过，无编译错误。七组最终Play（Natural、FlightStop、IdleStop、PauseWork、CancelIntro、RestartReturn、DisableWork）errors均为空，共57997次状态检查。自然速度完整流程检查首帧完整黑框、七封、近景／回桌、NewLetter与剧情计数、对白及结束。
- 自然流程同事从延续工作开始后约5.866秒开口，开口时已完成2封延续信且最后一封正在盖章；约1.399秒后安全完成第三封，所有章回位，不再工作。飞行中打断案例约0.309秒后实际落入才停；两封之间打断案例只完成2封、剩余1封留桌，没有开始下一封。
- 入场与工作中暂停均冻结。近景取消、回桌Restart、同事走近时禁用均清理黑框、预摆和动作，旧ticket无效；Restart仍从S01／V00开始。自然结尾实测回拉约12.005秒、渐黑约3.004秒，完成一次、剧情数仍4。
- 实际画面检查`intro-natural.png`、`intro-16x9.png`及`intro-16x10.png`：标签和Emilia便条清楚，画外空间保持。两种比例的旋转局部包围盒角点均在8%黑边内的安全画面；近景至桌面半径0.04米SphereCast无碰撞命中。比例渲染使用独立临时RenderTexture，不改变项目分辨率设置。
- 原章节公开API短回归通过：S01五封→S02→V02→Choice／Stay→V04→S04，509次公篮飞行姿态检查通过；S10预摆、NewLetter与镜头占用不泄漏。此项不替代8.1完整回归或8.3真实联验。
- 最终Edit、场景干净，开发起点仍S10，选择仍Plane (2)，背景运行false，Listener音量1／未暂停。3323个原Transform无差异，仅新增近景锚点1个；11音源编辑值无差异，75份保护文件中仅本批5个脚本改变，ProjectSettings和原Response／Ending保持。没有截图误Add。

初次边界检查夹具将“开口同帧立即完成槽位停工”误判为提前停工，已按实际剩余信与事件顺序修正并复验；近景首轮世界AABB把旋转篮体外的空角也算入画面，已改旋转局部包围盒并结合真实渲染复验。一个组合eval夹具因局部变量重名未运行，拆开后通过；第一份共用回归夹具安装过晚错过EntryFade，改为显式NewGame再验通过。失败记录保留，不算通过证据；未因此改变玩法。Console未清空，保留旧SceneView断言和CLI兼容命令探测记录，未发现本批S10运行时错误。

### Henry 快速复核

保持`Editor Play Start=S10`后Play，无需输入即可看近景→回桌→连续工作。同事开口时观察印章会回到桌面、正在飞的信会落入，之后才停。Inspector可调整三项新增时长；要改近景只移动`Basket Introduction Camera`，不要重跑整个旧H5场景配置工具。原结尾路径不需改动。

### 第15批后续修正：信堆被桌板遮挡（2026-11-09）

Henry指出后加的信到盖章时才冒出。复核确认旧预摆只是启用了七个对象，却沿五封原有顶层高度继续往下排，第六／七层实际落进桌板，被桌面遮挡；上轮“七封实际可见”的结论不足，以本次真实网格和渲染复核更正。原15.1／15.3重新打开后修复并复验，任务总数不变。

本次仅修改`S1OpeningController.PrepareS10EnvelopeStack`：先建立七封，从启用Renderer计算最低可见几何，再向下探测排除交互物的真实桌面碰撞；整体向上补足高度，底部留1毫米余量。原作者Transform和外部会话home数组不改，第四封／延续工作仍沿已有预摆姿态接入，取消与Restart恢复原摆放。没有改场景资产、镜头、时间轴或原信件内容。

Unity6000.3.23f1最终编译通过（EditorUtility.scriptCompilationFailed=false）。首次编译遗漏Collections.Generic命名空间，补齐后成功，错误记录未清除。专项证据为实际`Library/CodexH5StackVisibility_20261109`：

- `visibility.json`使用真实桌面高度0.8079704和启用网格包围盒，七层均在桌面上方，底层minY=0.8089704，实际整体抬高约0.02079046米。
- 在原座位镜头下，对每封信分别做红／绿材质差分渲染，保留场景真实深度遮挡并恢复材质。16:9／16:10共14组检查均有实际可见像素（最少317像素）；检查的是每层实际被绘制的部分，不要求被上层覆盖的信面同时全部显示。只在验证中重建旧高度的对照，第六／七层均为0像素，复现桌板遮挡。`desk-seven-16x9.png`／`desk-seven-16x10.png`为正常材质画面，各层mask图保留。
- 新自然流程及CancelFourth／RestartWork三组Play均errors为空，89696次检查。整个工作中剩余预摆／待处理信的实际网格持续在桌面上方；会话接续、第五篮／NewLetter、剧情计数4、同事首句安全打断、原对白和12＋3秒结尾正常。第四封飞行中取消和延续工作中Restart均恢复所有作者信根原位置，旧ticket无效；Restart回S01。
- 最终Edit且场景干净，场景磁盘逐字节保持，3324个Transform及11音源编辑值无差异；75份保护文件仅本次S1脚本改变，ProjectSettings／H5其他脚本保持。原S10起点、Plane (2)选择、背景运行false及Listener设置保持。验证照片仅在实际Library，无新增Add／Delete，无构建／提交／归档。

结论：15.1／15.3补验后重新完成，H5仍38/41；原第8批三项未完成状态保持。上轮对象启用计数不能替代实际可见性的验证，本次补上真实几何、遮挡和画面证据。

## 16. 看见同事即可触发回应（2026-11-09）

Henry确认本批目标及四份规划、Unity编译和专项Play。当前阶段名仍为AwaitMouseTurn，但触发资格已从累计20°改为实际视线可见；旧第6／10批鼠标门槛为历史。本轮仅运行时代码`PostOfficeS10Response.cs`改变，其余为四份规划和本说明，没有保存或修改场景资产。

### 当前流程与手动复核

- 同事说完两句、退后并且当前分信安全结束后，才开放回应。之前镜头可以已经看向同事，但不会跳过同事开场。
- 开放的首个有效帧，以及每帧鼠标转动之后，检查同事头部／上身采样点是否在镜头正面、画面内（边缘留2%余量）且至目标射线无遮挡。使用现有Face Target及下方约0.25米位置，忽略Trigger；角色需实际启用。无需按右键、额外转动或持续注视。
- 保留右键转头、90°／秒限速和首帧delta丢弃；累计转角只作输入记录，不再用于资格。静止已看向、被动入镜和4秒保底不写主动转头标志；本阶段真实朝同事鼠标转动并触发才写FLAG_S10_CHAIR_TURNED。
- 一直看不到时仍在默认4秒后保底接管。可见性优先于同帧超时，两路使用原单次接管，0.8秒平滑对准／输入锁、对白／迟疑和12＋3秒结尾保持。暂停或外部阻塞时不检测、不计时，取消／禁用／Restart清理。
- Henry可直接Play S10，在同事走近前把镜头看向他走来的位置并保持不动。两句／退后完成后应直接平滑对准，不需要补动鼠标。再测先看桌面、开放后转向同事，进入画面即可触发；始终背向则仍约4秒自动接管。

### 专项验证

Unity6000.3.23f1编译无错误，OpenSpec严格校验通过。证据在实际`Library/CodexH5VisibleCoworker_20261109`，九组最终Play errors均为空，共14347次检查：

- Already：在同事走近开始前看向其回应位置并保持静止；开场全程不提前触发。Await与Align在同一游戏帧8106，等待约0.003秒，接管一次且不写主动标志，完整接回原结尾。
- LookLater：真实Input System鼠标输入，在开放后转入画面，仅约2.092°实际转动即触发（含夹具0.3秒先等待，总等待约0.325秒），不再需要20°；主动标志正确为true。
- Edge：16:10下目标在画面横向约3%位置，开放同帧可见触发，无额外位移，接管一次。
- Backwards：背向、目标在镜头后不提前触发；默认保底实测约4.001秒，标志false。
- Occluded：实际Cube碰撞／遮挡挡住两个采样点时不触发，约0.6秒后移除遮挡，约0.607秒接管；原逻辑不要求NPC有Collider。
- Race：可见与4秒超时同帧，接管一次、无重复对白或标志。
- Paused：游戏暂停及独立阻塞控制各约0.6秒，视线已可见仍不推进／计时；恢复后约0.003秒接管，两路均通过。
- Restart／CancelAlign：等待中Restart回S01、对准中取消均清理，旧ticket不能推进，同事隐藏，没有旧接管回调。

首次Already实测对准约0.800535秒，原回拉约12.003秒、渐黑约3.002秒，完成一次且剧情完成数4。其余组验证到BodhiReply或授权的清理边界，不冒充多次完整主线联验。

首轮测试工具恢复的旧临时InputSettings引用已失效，导致结果未落盘；补上恢复原设置值的清理分支后，整轮九组重新验证通过。最后另行清理首轮遗留的本批CodexS10VisibleMouse，原生Mouse恢复为当前设备；临时设备和遮挡对象最终均为0，输入／后台行为原值保持。此项只改验证工具，不改玩法来通过检查。

最终Edit、场景干净、场景文件逐字节保持；3324个Transform及11音源编辑值无差异，75份保护文件仅Response脚本改变，ProjectSettings、S1／其他H5脚本和结尾路径保持。S10开发起点、support选择、背景运行false和Listener音量1／未暂停保持；没有新增Add／Delete／场景保存／Player构建／P4提交／归档。

本批16.1–16.2完成后为40/43，原第8批8.1–8.3仍待办；正式秒针／VO及真实K5联合接缝不算作本次完成。

## 第17批：两封进入第五篮，同事提前到位（2026-11-10）

对应S10.1–S10.2和Henry本轮确认的7封方案。正式入口、入场镜头、可见回应／4秒保底及结尾路径保持；只调整信组、两次留信和同事起步／开口边界。

### 当前实现与场景配置

- `PostOfficeS10Config.cs`：前三封仍是L02／L03／L08随机且各一次；第4／5封分别配置第五篮素材，当前都为未盖章L05；末两封复用普通顺序前两份。允许两份第五篮物理信共享ID，普通信仍禁止重复或蓝屋L01。
- `S1OpeningController.cs`：渐亮前预摆7封，两个特殊信预览和两个普通延续预览各自保留材质／姿态，三次会话交接继承已有位置；保留实际网格最低点／桌板支撑修正，取消恢复作者home位置。
- `PostOfficeS10Controller.cs`：每次第五篮完成回调绑定具体deck、阶段ticket及投递序号；第1次实到写原第五篮FLAG并通知显示第1张，第2次才显示第2张并使剧情完成数达到5。`FifthBasketArrivalCount`为0／1／2，`FifthBasketTransferCompleted`现在表示两次均完成，`ContinuationCompletedCount`仍独立。
- `PostOfficeS10Coworker.cs`：第2封普通信真实入篮后起身，沿既有路线走近；运动可跨两个第五篮会话继续，先到位可安静等候。两次投递与实际到位都完成后才准备第6封并开口，当前章完整回位／信实到后停，第7封不启动。
- `PostOfficeS10Scene.cs`及PostOffice场景：原`deliveredLetter`保留，新增`secondDeliveredLetter`绑定作者`S10Basket/S10_FifthBasket/LaterEndingLetter/NewLetter (1)`。两张都默认关闭，各自实到后才显示。运行时落点参考各自网格中心和原箱口旋转，退出销毁临时锚点；不改作者模型、父级、材质或姿态。

现有两个配置／场景脚本的公开引用均已保存，不需要重新运行旧批次SceneSetup。以现有S10开发起点直接Play即可：前三封普通→连续两封进Later篮→同事到位、开第6封时说话→安全停工→原回应与结尾。第二张NewLetter不会在第一次到达时提前显示。

### 本轮专项验收

Unity6000.3.23f1脚本编译成功，最终`scriptCompilationFailed=false`。实际证据在`Library/CodexH5TwoBasketLetters_20261110`，10组Play结果均`errors=[]`，合计223346次逐帧／事件断言；这些是独立开发入口及公开API专项验证，不代表真实K5联合验收。

| 案例 | 本次观察 |
| --- | --- |
| Natural | 正常速度完整走到Completed一次；两次实际入篮分别显示两张，剧情5、延续1，原回拉12.004秒＋渐黑3.002秒。 |
| AlreadyLooking | 同事提前走近期间就看向他并保持，开放回应后直接接管，无须补动；两次投递仍先完成。 |
| Slow | 将本次运行的同事步速降至0.45米／秒；两次投递后在安全桌面边界等约5.731秒，到位才开第6封，不把章或飞信悬空等人。 |
| PauseWalk／PauseSecond | 走近及第二次飞信分别暂停约0.6秒真实时间，动作／计数冻结，恢复正常续接。 |
| CancelFirst／CancelWait | 第一次飞信中、两次完成但同事仍走近时取消；两张留信和临时落点清理，章／信恢复。 |
| RestartBetween／RestartSixth | 第一次实到事件内重开、准备第6封时重开，均回S01；旧回调不提交第二封或污染新局。 |
| DisableSecond | 两张均显示且准备第6封时禁用S10控制器；留信／预览／运行时落点清理，原章和作者信位置恢复。 |

自然样本使用游戏内时钟：同事约12.133秒起步；第4／5封分别在17.223／17.970秒实际到达；同事18.190秒实际到位；18.194秒才准备第6封并开始首句。首次通知只显示第一张、剧情计数4；第二次才显示第二张、剧情计数5。每次重放本次完成回调均被拒绝，没有双计数或提前开口。两张作者物件的实例、父级、本地姿态及材质全程保持。

七层信件在16:9／16:10下逐层使用保留深度遮挡的红绿材质差分，共14组均有实际可见像素，最少317；最低网格在桌面上方1毫米。100组本地信组生成覆盖6种普通排列，普通重复ID被拒绝。实际截图包括`desk-seven-16x9.png`、`desk-seven-16x10.png`、`basket-after-1.png`和`basket-after-2.png`，逐项记录见`visibility.json`。

共用桌面公开API短回归：S01原5封手动检查／盖章／飞篮→S02原自动三封→Stay／V04→S04自动分信通过，736次原公篮飞行姿态检查保持；S10两张留信和预览不泄漏到这些阶段。不把此短查记为第8批的全部办公室／S06／真实主线回归。

### 保存与交付边界

先按本轮授权保存作者未保存的NewLetter (1)及美术摆放，再记录作者快照并绑定引用。相对此快照，场景只新增`secondFifthBasketLetterId`、初始`fifthBasketArrivals=0`及`secondDeliveredLetter`三行；3325个Transform及11个音源编辑值无差异。75份保护文件中仅上述5份运行时脚本改变，其他PostOffice脚本、ProjectSettings和原镜头路线保持。验证后Edit且场景干净，S10起点、NewLetter选择、后台运行false、Listener音量1／未暂停保持，临时预览／落点／输入设备均为0。

源码／场景与四份规划、本文均沿用已授权的Edit；本轮无新增受控文件／Add、Player构建、P4提交或归档。17.1–17.3完成后为43/46，第8批8.1–8.3仍独立待办；专用秒针／VO未交付，未宣称正式听感或真实K5接缝通过。

## 第18批：同事开始说Bodhi时收框（2026-11-10）

仅修改`Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs`中Enter的收框条件：从AwaitMouseTurn提前到CoworkerIntro。此阶段的既有消费者同步开始FirstLine／DLG_S10_01，仍用S1原约0.6秒动画；分信和走近时保持完整黑框，首句期间收起，第二句／退后／等待保持关闭。原安全停工、回应开放、4秒保底和对准接口不改。其余改动为本说明和H5四份规划，不需挂载或保存场景。

复查：保持`Editor Play Start=S10`并Play，等待同事到位说“Bodhi…”，应在首句开始就看到上下黑框平滑收回，约0.6秒后全画面；不用等第二句和退后。收框中暂停应冻结，恢复继续；Restart应回V00且没有残留边框。

本轮Unity6000.3.23f1编译通过，五组Play共15634次检查、errors均为空：

- Natural：正常速度从S10入场经过七封／两次新筐，到首句18.006秒当帧将框目标设为0；18.604秒完全收起，约0.598秒、96个中间量采样，仍是FirstLine。第二句／退后未重现，24.357秒Await时已经无框，28.355秒原4秒保底和约0.803秒对准后正常接Bodhi回应；剧情5／延续1及安全停工保持。
- Pause：收框中暂停约0.55秒真实时间，框量与目标保持，恢复后完成原约0.6秒游戏时间动画，后续对白接续正常。
- Cancel／Restart／Disable：三种收框中断均立即清除框量及目标，旧ticket无效；Restart返回S01，无旧阶段恢复框体。

证据在`Library/CodexH5EarlyFrameClose_20261110`：五份模式JSON、`first-line-retracting.png`、`first-line-fullscreen.png`及`preservation.json`。截图已复核首句仍可读、上下电影黑框已收起，对话底板保持原样。本次验证至BodhiReply／中断清理，不冒充最终回拉／整章／真实K5重验。

最终Edit、场景干净，场景磁盘字节和原3326个Transform／音源编辑值保持；130份保护文件仅该控制器改变。原S10起点、Room_Shell选择、后台false、Listener音量1／未暂停保持，无场景保存、新Add／Delete、Player构建、提交或归档。任务18.1–18.2完成后为45/48，原第8批三项继续待办。

## 19. 2026-11-10 独立S10与加载接口收尾

旧真实K5／V10联合验收8.3经Henry确认取消，原文保留在tasks取消记录。新版DevPlan的V10_A／V10_B不由本change接入。当前有效任务47/47，本轮没有玩法代码修复。

| 验收 | 结果 | 证据 |
| --- | --- | --- |
| Unity6000.3.23f1编译 | up_to_date，0错误／0编译警告 | 本轮CLI recompile；Pipeline旧命令名提示未升级处理 |
| 12个阶段×暂停／取消／禁用／Restart | 48组通过，55836次检查 | matrix.csx、各阶段JSON、matrix-summary.json |
| S01／S02／S04／S06 | 1491项通过，运行错误／警告均0 | office.csx、office.json |
| 真实加载，Editor起点FromBeginning | 21081次检查，保留原局，完成一次，无重置 | load-FromBeginning.json |
| 真实加载，Editor起点S04 | 21027次检查，保留原局，完成一次，无重置 | load-S04.json |
| 真实加载，Editor起点S10 | 90598次检查，保留原局，完成一次，无重置 | load-S10.json |
| 编辑状态保护 | 3326个Transform、11音源及177份文件无差异 | editor-before／after.json、preservation.json |

矩阵覆盖入场、落印、公篮飞行、两次第五篮飞行、走近、首句、等待、对准、迟疑、回拉、渐黑。暂停冻结后完整结束；取消／禁用恢复物件与印章，旧ticket／投递回调无效；Restart回新局S01并清除S10结果。

办公室回归由公开桌面API及实际Input System键鼠事件驱动：S01五封完整处理／自动段、S02自动段至Choice、W站起／点击工作区坐回与手机拿放、出门Follow经V03合流V04、S04完整49秒五天（雨天／离桌停工／Friday手机与完全放回恢复），S06由V06直接接入、两次Next、黑幕站起、实际行走开包及三信外部点击收起至ExitReady。V00／V01／V03／V04／V06使用已有开发跳过建立测试入口，不将其记为本轮视频素材自然播放复验；街区未载入／修改。

加载测试先真实卸载PostOffice至临时出发场景，再调用LoadPostOfficeAtS10(generation)；重新加载实际受控PostOffice，三个Editor起点均为RuntimeArrival，完整到Completed。保留SharedGameSession实例／State对象／Generation及既有布尔分支，重置事件0，不伪造S08结果；pending／已消费／旧代请求均拒绝。S10起点一组按正常速度，实测总48.990秒，回拉12.001秒；截图basket-intro／coworker-intro／ending-middle.png已目视复核。公开API无Editor宏依赖，但本轮不构建Player。

专用tickClip及四句VO仍未绑定，当前配置未接入专用录音；真实结尾4459帧音频采样峰值0，因此目前为静音技术配置，不宣称“正式仅秒针”听感通过。现有篮子、标签与便条美术按当前场景保留，后续若更换最终素材另起任务；不重新制作或替换。

夹具记录：首次Vector3日志自引用、手机WasClosed过早断言及InputSettings恢复引用问题均保留为失败记录；改用数值数组、等待实际Closed及设置值快照后重跑通过。一次轮询读取到正在写入的JSON，测试仍继续，改为重试读取并正常完成。未据夹具错误改动玩法。

恢复：Edit、PostOffice干净、S10起点、Room_Shell选择、后台false、fps-1、TimeScale1、Listener音量1／未暂停、动态输入更新及零临时设备。场景磁盘字节恢复，全部受保护脚本／Editor／ProjectSettings未改；测试资料只在实际Library，无新Assets截图Add。

本轮仅修改四份H5规划与Docs/H5PostOfficeEpilogue.md，不改运行时代码；未构建、提交或归档。

### 当前交接清单与操作

- `Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs`／`PostOfficeS10Config.cs`：阶段所有权、七封预摆／五封剧情计数和可调节奏。`PostOfficeS10Entry.cs`：公开同局加载与幂等入口。
- `PostOfficeS10Scene.cs`／`PostOfficeS10Coworker.cs`／`PostOfficeS10Response.cs`／`PostOfficeS10Ending.cs`：第五篮／两张NewLetter、坐站走近／桌钟、可见或4秒触发、12＋3秒结尾。
- `Assets/Editor/PostOffice/H5S10EntrySetup.cs`、`H5S10SceneSetup.cs`、`H5S10CoworkerSetup.cs`、`H5S10ResponseSetup.cs`、`H5S10EndingSetup.cs`：已有配置菜单；当前PostOffice已挂好，不需要再次运行来覆盖作者锚点。
- 共用接入保持在`S1OpeningController`、`PostOfficeMailDeck`／`PostOfficeAutomaticWork`及ChapterOne入口，源信件和其他章节规则保持。本轮只更新四份change规划及本说明，运行时代码／配置未变。

人工复核：打开PostOffice，在Chapter One Controller将Editor Play Start设为S10再Play；观察近景→自动普通三封→两次未盖章投第五篮及逐张留信→同事首句收框／安全停工→看见或4秒对准→对白→12秒镜头／3秒黑场。显式Restart应回V00；切回FromBeginning／S04可恢复原入口。公开加载调用示例见前文，调用方须保持现有局代数、不先BeginNewRun；空返回值是拒绝或场景不可用，不应强行重复请求。

## 20. 第19批：Later／WorthDeliver接口与场景绑定

调用方使用稳定枚举，两个入口仍加载同一PostOffice场景。

```csharp
using ImPossible.PostOffice.H5;

PostOfficeS10Entry.LoadPostOfficeAtS10(PostOfficeS10EndingVariant.Later);
// 或
PostOfficeS10Entry.LoadPostOfficeAtS10(PostOfficeS10EndingVariant.WorthDeliver);
```

异步结局回调请保留原局代数，防止Restart后旧回调生效：

```csharp
int generation = ImPossible.Shared.SharedGameSession.Ensure().RunGeneration;
// 在对应的有效结局回调中调用一次：
var operation = PostOfficeS10Entry.LoadPostOfficeAtS10(
    PostOfficeS10EndingVariant.WorthDeliver, generation);
```

沿用自己的加载器时，先`TryRequestEntry(ending, generation)`；返回true再加载`PostOfficeS10Entry.ScenePath`。不要先BeginNewRun。旧`LoadPostOfficeAtS10()`、`LoadPostOfficeAtS10(generation)`与`TryRequestEntry(generation)`仍默认Later。非法枚举／重复／旧代拒绝；正式请求优先于Editor预览，不据新参数推断或写入Kx选择标志。

Editor：保持Chapter One Controller的Editor Play Start=S10，然后在同对象的PostOfficeS10Controller → Config → Editor Preview Ending选择Later或WorthDeliver。此字段只影响Editor直达，正式带参加载覆盖它。

窄配置菜单为ImPossible → PostOffice → H5 → Configure S10 Ending Variants，只绑定已摆好的组及两张NewLetter，不运行全量Configure S10 Scene and Props以免改作者路线。两组互斥；每组新信入场先隐藏、两次真实落入后逐张出现。WorthEndingLetter现有末尾空格保留，按明确父组绑定同名信。

### 第19批验收与恢复（2026-11-10）

编译通过；13组专项Play全部errors为空，共437205次检查。正常速度Later完整演出约49.436秒；Worth及其他整段案例以4倍时间缩短重复等待，仍校验游戏时钟的12秒回拉与3秒渐黑。两版本均完整到Completed且各只通知一次。两次第五篮实到才显示所选NewLetter／NewLetter (1)，另一套始终隐藏；两次飞行无需盖章，剧情计数5、延续1，七封预摆、同事及时到位和原回应保底保持。Worth落点比Later低13.23厘米，对应作者两种堆高；模型、旋转和材质未调整。

带参真实加载覆盖两种结局、相反Editor预览和不同开发起点；保留原Session／State对象／RunGeneration及既有分支，重置0次。TryRequestEntry配合自有SceneManager加载和两个旧Load签名均通过，旧签名默认Later；非法、重复、旧代及已消费请求拒绝，不覆盖已接受参数。取消／禁用／Restart双版本清理通过，暂停时飞行及显隐冻结；失败加载的pending清理路径已作代码复核，未故意破坏项目场景列表制造加载失败。

非S10隔离回归通过：S01五封→S02自动段／Stay→V04→S04，随后通过现有V06接入S06主管对话；全程第五篮及四张新信关闭、无S10临时信和落点残留，527次公篮飞行采样通过。本批隔离验证使用公开桌面／阶段API与已有开发跳过，不代替前一轮完整键鼠玩法或视频素材验收。Later与Worth近景截图已目视检查。

最终已退出Play，恢复原Editor Play Start=S04、Editor Preview Ending=Later、空选择、后台false、fps-1、TimeScale1及Listener音量1／未暂停。PostOffice保存且干净；3333个Transform与11音源编辑配置无差异，242份受保护文件仅本批4份H5运行时脚本、1份配置工具和PostOffice改变；其他场景、ProjectSettings和材质保持。场景差异只有8行新字段及引用所需的2段Prefab GameObject记录，共18行，没有旧行变化。未构建、提交或归档，未绑定Kx选择逻辑；专用tick／VO仍空缺，本批不声称其听感验收。

完整证据：`Library/CodexH5EndingVariants_20261110/verification.md`、逐组JSON、`shared-regression.json`、`preservation.json`、`scene-line-delta.json`及两张入场近景。有效任务当前50/50，旧8.3仍为取消记录。


## 21. S10黑场致谢（章一优化第25批，2026-11-11）

结尾使用PostOfficeS10Ending原Canvas，在黑幕上方建立不拦截点击的TMP文字，沿用既有章一UI字体／字号及冷白色。Pullback／FadeOut期间隐藏，只有原Completed全黑入口才开始约0.8秒平滑淡入；随后保持，无按钮、菜单、自动返回、新音乐或额外完成事件。两种结局文本均为Thank you for playing.。原秒针／VO素材缺口不在本批填补。

暂停冻结文字透明度，继续后接着淡入；取消、禁用、Restart释放同一Canvas，原新局仍从V00开始。全部UI运行时创建，无新场景引用或资源；本次不保存PostOffice，当前未保存美术／测试起点保持。代码仅PostOfficeS10Ending.cs；本change三份规划与新增specs/postoffice-s10-epilogue/spec.md、此说明同步记录。

人工复查：Editor Play Start=S10，分别选择Config → Editor Preview Ending的Later／WorthDeliver，观察回拉和渐黑时没有文字；全黑后文字淡入居中并保持。淡入中暂停、恢复、取消或Restart不应残留。程序专项验收与两种比例截图均通过；结果见下，不把新增致谢当作新版Kx结局接线。


### 第25批验证结果

2026-11-11第25批完成：Henry确认本change及新增S10规格、checkout／Add／编译／专项Play。仅PostOfficeS10Ending增加运行时被动TMP文字，原12秒回拉及3秒渐黑后，Completed黑底上约0.8秒淡入Thank you for playing.，沿用AlegreyaSans-BoldItalic SDF、当前提示字号25.3pt及冷白色，不新增按钮、音乐或完成事件。编译0错误／0编译警告，六组最终Play errors／运行日志均为空，共23292次检查。Later自然完整结尾实测12.0004＋3.0003秒，文字约0.7966秒；WorthDeliver按4倍时间复验，游戏时间12.0022＋3.0033秒，文字约0.8023秒。1920×1080及2920×1825截图均已目视复核，居中无截断，真实鼠标点击不退出／重触发，完成各一次。其余四组为定向进入末段并缩短既有镜头参数的UI探针，验证淡入暂停、取消、禁用、Restart清理，不当作额外完整主线验收。原S10／Later预览、4K尺寸索引6、原选择与音量／后台设置恢复；3333个Transform及11音源保持，当前未保存场景的前后序列化副本逐字节一致，原场景磁盘未写，439份保护文件仅本轮结尾脚本变化，原章一spec、S10主规格和归档H5未改。证据Library/CodexS10ThankYou_20261111及Docs/H5PostOfficeEpilogue.md第21节。当前68/68，未保存场景、构建、提交或归档；专用秒针／VO及新版Kx接线仍不在本批。

## 22. PostOffice开始页与致谢后返回（2026-11-11）

Henry在refine-postoffice-chapter-one-experience第26批追加：普通PostOffice进入先显示Play／Quit，Play从V00开新局；S10原12秒回拉、3秒渐黑和0.8秒致谢淡入保持，文字完全显示后默认3秒回同一开始页。两种结局共用，返回不重复发送完成通知，也不在菜单背后开新局。暂停冻结等待，取消／禁用／Restart取消待返回；返回时释放结尾遮罩、静音与输入锁。

菜单背景采用现有邮局故事板V03/01，含信件、印章和纸鹤，不加音乐。Editor的FromBeginning显示菜单；S04／S10直达和正式带参数S10加载仍绕过首次菜单并保留同局状态。结束回菜单后，Play始终从V00重新开始；Quit在Player退出程序，在Editor只停止Play。组件PostOfficeStartMenu的Thank You Hold Seconds可调整等待。配置、验收步骤及结果见[PostOfficeStartMenu.md](PostOfficeStartMenu.md)。本段覆盖第21节“致谢持续显示至清理”的历史限定，原验收证据仍保留。

第26批最终验收：十组Play共48784次逐帧断言通过，原12＋3秒与0.8秒致谢保持；两种结局感谢完全显示约3秒后回菜单，真实Play／Quit、开发直达及带参数正式加载均通过。原3333个Transform与音源配置保持，原S10／Later和4K已恢复。TMP最后自动写入的共享中文字体缓存因Felix独占无法开单，Henry明确选择本次不纳入change提交、保留本地并记录；具体保护范围与限制见开始页说明及Library/CodexPostOfficeStartMenu_20261111/verification.md。没有构建、提交或修改已归档H5。


## 23. S10正式秒针与走近脚步（2026-11-13声音change）

`1113-henry-refine-postoffice-event-audio`本批接入S10Clock原速派生循环`S10_Clock_Loop.wav`，沿用原桌钟SFX源和首句／完全渐黑的起止边界，四句VO仍为空。独立走近脚步源只随Approach的实际路线距离发声，到位即停；首句、等待、回应和结尾无脚步。

秒针源在全局Listener暂停后不再无条件执行第二层Pause；只有此呈现器自行暂停的源才自行UnPause，避免恢复后失声。Later自然流程含脚步／秒针暂停共26项，WorthDeliver自然声音流程13项，禁用／暂停中取消／Restart9项均通过。原12秒回拉和3秒渐黑保持，感谢、菜单及再次Play无旧声。实际结尾录音均约15秒，含15次滴答，循环最大间隔约1.020秒，无额外断档或削波。

声音配置菜单：ImPossible → PostOffice → H5 → Configure S10 event sounds。素材来源、加工、音量、P4清单、完整手动复核与局限见`Docs/PostOfficeEventAudio.md`末节；证据在实际`Library/CodexS10EventAudio_20261113`。信模型由用户替换，本批不检查、调整或回退；不改新版Kx逻辑、不替旧H5归档记录补勾新版联验，不构建Player或提交。
