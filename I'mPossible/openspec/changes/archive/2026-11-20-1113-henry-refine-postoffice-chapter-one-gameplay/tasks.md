# Tasks

## 1. S02 Stay 出口修复

- [x] 1.1 核对 S02、手机和视频阶段监听的所有可见副作用，列出停止交互、渐黑、全黑清理、视频接管的实际调用顺序；在交接说明中标明已确认来源与待验证来源，不能仅凭手机提前复位就认定全部问题已解决。
- [x] 1.2 将正常 Stay → V04 的可见隐藏／复位／重摆统一置于完整遮挡之后，保留渐黑前呈现及连续输入锁；静态核对手机模型／阅读UI、桌面取消、相机与环境写入均受正确边界保护，清理只执行一次且取消／Restart 不等待失效转场、不影响新局，原0.6秒渐黑和0.25秒停留不变。

## 2. Unity Editor 手动验收

- [x] 2.1 从 S02 分别走主动坐回及初始坐姿超时 Stay，覆盖忽略手机、已读关闭、拿起／阅读／放回时到时，以及桌面和侧后方视角；由用户或另获授权后在 Editor 录屏／逐帧检查：全黑前无阶段退出导致的物件消失、重摆、复位或镜头跳转，黑幕盖住全部阅读UI后才清理，原时长后只进入一次 V04，不要求关闭手机、不播放 V03。记录实际观察与未覆盖案例。
- [x] 2.2 在渐黑中暂停／恢复、尝试点击／转头、取消／禁用／Restart，并核对长帧边界；再走 Follow → V03 → V04 的自然结束／开发跳过和视频失败回退、V04 → Monday。验收标准：暂停不提前清理、旧任务不推进或修改新局、无重复完成／残留UI／输入锁，原末帧保留、后续准备及声音规则保持；未实际执行的情况单列，不作通过记录。

## 3. 交付

- [x] 3.1 更新现有接缝交接说明和实际改动文件清单，列明手动复现步骤、可见帧证据、与方案的差异及未验证事项；核对本批未改作者模型／摆放、片源、声音素材、字体、Package或Build Settings，不把规划完成当作实现或验收完成。

### 供用户审核的文件范围

本次 propose 新增：

- `openspec/changes/1113-henry-refine-postoffice-chapter-one-gameplay/.openspec.yaml`
- `openspec/changes/1113-henry-refine-postoffice-chapter-one-gameplay/proposal.md`
- `openspec/changes/1113-henry-refine-postoffice-chapter-one-gameplay/design.md`
- `openspec/changes/1113-henry-refine-postoffice-chapter-one-gameplay/specs/postoffice-chapter-one-flow/spec.md`
- `openspec/changes/1113-henry-refine-postoffice-chapter-one-gameplay/tasks.md`

后续 apply 预计核对／按需修改：

- `Assets/Scripts/PostOffice/H3/PostOfficeS02Controller.cs`
- `Assets/Scripts/PostOffice/H3/PostOfficeS02PhoneMessage.cs`
- `Assets/Scripts/PostOffice/H3/PostOfficeChapterVideoController.cs`
- `Assets/Scripts/PostOffice/S1/PostOfficeAmbientWorkers.cs`（审计确认同事在阶段通知内提前隐藏）
- `Docs/PostOfficeV04Storyboard.md`（现有 V04 接缝交接说明）

共用桌面接口仅在审计确认需要时调整并列入实际清单；默认不改场景或新增资源。验收是待执行的 Unity Editor 手动步骤；本次 propose 不运行 Unity 编译、自动化测试、Play 或 Player 构建。

## 4. 本次 apply 验证记录（2026-11-13）

### 实施

- 三处提前变化已定位并处理：S02清消息、独立手机复位、坐姿同事隐藏。视频控制器在完整黑幕之后释放精确票据对应的呈现；其取消／禁用仍释放旧任务，不等待完成。
- 另实测发现暂停发生于alpha刚好为1时，下一帧仍会执行清理；已在清理与视频启动前各补一处暂停等待并复测通过。原0.6秒渐黑、0.25秒黑底停留、正式片源及作者摆放不改。
- 实际修改仅上述四份脚本、本任务文件和 `Docs/PostOfficeV04Storyboard.md`。无需修改S1OpeningController、场景、资源或配置工具。

### 授权专项结果

- Unity `6000.3.23f1` 两次编译通过，最终报告0错误、0编译警告。
- 六组Stay自然结束：未读左看、阅读、已关闭右看、拿起中、放回中、初始坐姿15秒默认Stay；工作均按原15秒自然到时。记录535个可见渐黑帧、15,616次状态断言，0失败；每次只在全黑后释放一次旧呈现。检查信件／印章／手机／同事根／相机姿态、信件渲染与材质、消息文本及显隐、灯光和控制锁；已查看阅读渐黑截图。
- 精确全黑暂停复现及修复：修复前 `pause-edge-before-fix.json` 的 `retainedWhilePaused=false`，修复后 `pause-edge-after-fix.json` 为true；恢复后再正常清理和播放V04。另覆盖渐黑中暂停与黑底停留暂停。
- 回归9组、166次断言，0失败：渐黑中新鼠标输入／按钮回调；取消；Restart及主动投递旧票据回调；禁用视频消费者；0.75秒模拟长帧；黑底暂停；Follow的V03自然结束；V03开发跳过与重复跳过；V04缺源及失败回退处理。V03末帧在88个仍可见的退出帧保持；自然V04及两种回退交接均到达已准备的S04 Monday。长帧全黑截图已查看，旧阅读界面未透出。

### 方法与边界

- 通过现有外部桌面准备接口建立S02测试前置，不伪造教程完成；首组傍晚自动分信自然运行，其余使用开发阶段完成。V02使用既有序列时钟跳过。五组主动Stay使用公开站起／分支提交模拟，超时组真实等待初始坐姿15秒；不是从V00完整人工操作一遍，也不替代原椅子射线／鼠标命中专项。
- 手机用原Open处理和关闭按钮回调建立状态；拿起／回程各一组临时放慢到2秒，覆盖自然工作到时仍在运动的边界，原场景0.3／0.25秒参数未保存改动。渐黑内另注入了真实Input System左／右键及鼠标位移，检查不能关闭或转头。
- 缺源通过Play内临时清空V04引用覆盖；失败处理通过调用现有回退入口覆盖，并非制造系统解码器／损坏媒体错误。声音保持原代码和资产，本轮未作新的主观听感验收；没有运行整章验收、Player构建或长时间稳定性测试。
- 现有Pipeline与CLI命令命名不同，CLI探测产生 `No command named 'editor status' / 'script recompile'` 等兼容日志，并有一次检查服务主线程请求超时；成功编译报告和专项结果单独核对，没有将这些日志当作游戏脚本错误或清空用户Console，没有升级插件。初次测试工具的eval导入语法诊断已纠正，不属于Unity项目脚本编译错误。
- 原始证据仅留实际 `Library/CodexS02BlackTransition_20261113/`：`stay-summary.json`、`stay-results.jsonl`、`pause-edge-*.json`、`regression-summary.json`、`regression-results.jsonl`及PNG；均不加入Assets或待提交文件。

### 最终补查与现场保护

- 最终代码额外覆盖相对默认镜头145°背向、上抬20°的自然Stay→V04→Monday：3,555次断言、122个可见渐黑帧，0失败。与前六组共657个可见渐黑帧；补查证据 `backview-summary.json`、`backview-results.jsonl`、`back-up-fading.png`。
- 已退出Play，PostOffice为原场景、`FromBeginning`、Idle，场景未标脏；`runInBackground=false`、AutoTick关闭／0ms与开工前一致。`editor-before.json`、`editor-after.json`保存读回值。
- `PostOffice.unity`及`NotoSansSC-S1-Dynamic.asset`的SHA-256与开工前一致；未保存场景、未纳入字体缓存、未新增工程资源或测试脚本。源文件原有换行风格保留，交接说明的新段落与其CRLF风格统一。
- 已核对四份运行脚本和说明为Edit，本任务文件沿用Add。未运行Player构建、未提交、未归档；其他声音change和Kx任务未推进。

## 5. 追加S04周二亮场即交谈（2026-11-16）

原1.1–3.1五项完成记录及第4节证据保留。本批只追加以下两项，声音实现归入1113-henry-refine-postoffice-event-audio。

- [x] 5.1 将周二交谈循环与有效交谈状态起点统一到day.start（当前第8秒），从黑幕内持续采样并提供同一起点给声音组件；保留站位、两人错相、11.2秒观察事件、14.7秒离场、门／镜头和49秒流程。**验证：**首个渐亮帧及镜头仍在桌面的连续帧中，两人骨骼已有变化；镜头到达不重播，其他日期采样保持。
- [x] 5.2 在已授权Unity Editor专项Play中核对自然周二首亮／持续交谈、原离场与门、暂停／恢复／取消／Restart及其他日期隔离，更新Docs/H3S04AutomaticMontage.md和实际文件清单。**验证：**记录可见帧与骨骼证据，注明与声音change联合检查的边界；保留作者摆放和开发设置，不保存场景、不构建Player，未覆盖项如实列明。

本批审核范围：本change四份规划、Assets/Scripts/PostOffice/H3/PostOfficeWeekCoworkers.cs、Docs/H3S04AutomaticMontage.md；不重复推进已完成S02任务。

## 6. S04追加批次完成记录（2026-11-16）

本批5.1–5.2完成，当前7/7；原5项及S02历史证据保持。仅把周二交谈采样／有效状态起点改为day.start=8秒，向声音change提供只读起点；原11.2秒观察事件、14.7秒离场和49秒保持。

Unity编译通过；原S04入口自然周3158帧、0失败，首亮8.614秒时镜头桌面夹角0°，两人采样已推进至约0.614／1.344秒，转镜头前50／40帧骨骼变化。29项亮场／循环��暂停、声音禁用、取消与Restart检查通过；门／步点和其他日期保持。实际输出与试听单独记录于audio change，不完成其原8项待办。

Docs/H3S04AutomaticMontage.md及PostOfficeEventAudio.md更新；代码仅PostOfficeWeekCoworkers.cs和声音change的PostOfficeS04EventAudio.cs。原作者未保存场景、3364个Transform、19个源和144份保护文件保持，S04起点／选择／运行设置恢复，不保存场景、不构建／提交／归档。

证据在实际Library/CodexS04TuesdayReveal_20261116。录音工具曾使用过大的取样缓冲区产生日志，已纠正并重录，旧工具日志保留；最终试听0丢块。程序／真实输出通过不等于用户已确认最终音色响度；本批未重验S02整段或S06／S10联合流程。

## 6. 合入队友的场景演出与逐日玩法

- [x] 6.1 在 `Assets/Scenes/PostOffice.unity` 的 S1 Opening 接入 `TutorialStampHand`，复用原 stamp 判定、音效和回调。核对四枚印章、错章与自动分信未依赖队友场景设置。手动检查正确章抬起、触纸及回位，盖章材质与落印声同帧且仅一次。
- [x] 6.2 移植 `InGameFlowBridge`、V01／Anim01／V02 对象和各 Director 的必需引用。以正式场景原对象重新绑定共用道具，保持现有 S02 分支和未盖章预摆信。手动跑五封信，从最后一封入篮直到 WASD 起身；检查自然衔接、开发跳过、暂停和 Restart。
- [x] 6.3 移植 `WeekGame` 及其关联道具到正式场景，接入新日流程与现有周六桥接。手动走完五天，确认错误处理、新版手机分句字幕、成绩页等待、R 从周一重玩及点击才进入 V05，核对独立 S04 开发入口。
- [x] 6.4 将现有周二同事、交谈、脚步和门绑定到新日时钟，保留周三循环雨雷、周五手机声音和房间声。手动核对亮场即有交谈、无双播、门声对齐、提前换日与 R 的清理，复核原 S06 与 S10 事件音引用和桌钟静音状态。
- [x] 6.5 记录 Unity Editor 手动验收结果和实际文件清单。复核 V00→S02 两路→V04→S04→周六/V05→最终盖章→V06/S06 的接续；短查暂停、取消、Restart 和场景隔离。记录执行范围和未验事项，保持作者布局与原开发设置。

审核范围为最终 PostOffice 场景、必须调整的 InGameFlowBridge／WeekGame 生命周期及原 S04 音频适配，并随交付列出具体脚本和引用。现有五类音源、队友源场景、Build Settings、Unity 版本和 Package 配置保留。

### 2026-11-18 场景接入进度

已在 Unity 6000.3.23f1 中将盖章组件和十组演出／玩法根对象接入最终 PostOffice。保存重载后，三个 Timeline 的 91 条当前轨道对象绑定及 41 条显式引用均能解析，全部指向正式场景；杯子、共用控制器和摄像机沿用正式对象。基线的 19 个 AudioSource、三个事件音组件和其余原有对象记录未变，源场景磁盘文件与开工前一致，原在编辑器打开的源场景未保存修改保留。

新版 WeekGame 与其道具已移植，暂关闭。待明确脚本 checkout 授权后接入新版日内时钟及原事件音，再启用并实际验收成绩页继续／R、周五手机和整条接续。当前未运行项目编译或 Play，不把静态与场景重载检查写为玩法验收通过。

### 2026-11-18 新版 S04 验收

正式 PostOffice 启用 Review Week，接回原周二同事和声音、周三无缝雨雷与周五震动／拿起声。Unity 6000.3.23f1 项目编译为 0 错误。两轮共 64 项实时检查无失败：第一轮包含错章提示／贴纸、周二实际等候事件（交谈一次、两人各 8 次脚步和开关门各一次）、周三地图与雨、周四直接盖章和周五的手机分句字幕。成绩页保持等待，实测按 R 清除上一轮成绩和便条，第二轮点成绩页接现有周六晚及 V05_v3。

另观察 V05 自然播完、最终盖章、V06 开始与结束，并确认进入 S06，周玩法及其灯光／声音已释放。五天验收混用桌面正式交互入口和输入设备模拟，R 与成绩页继续用实际输入事件。S04 测试夹具末尾恢复临时 InputSettings 时引用失效，已退出 Play 还原，玩法检查和独立尾段记录已在此之前保存。场景 19 个原 AudioSource 与三个事件音组件序列化记录保持，S10 两版本此次未重跑。

证据：Library/CodexPostOfficeMerge_20261118/qa-s04-result.json、qa-tail.json、scene-final-structure.json。其余 S01 截至 S02 两路的专项记录另附。

### 2026-11-18 S01 手点盖章复核

正式场景以模拟鼠标按下／释放实际点击五封信、四类正确章及三类错误章，打开后用正式放回接口。五次正确动作均抬起、触纸、完整回位，正确印面和一次原落印声与落印同帧，五封均只提交一次入篮。三类错章均保持原信面和原弹回。记录于 Library/CodexPostOfficeMerge_20261118/qa-s01-results.json。

### 2026-11-18 三段游戏内演出复核

五封实际入篮后，V01、Anim01、V02 按 76.61、40.46、50.71 秒顺序自然接续且各开始／完成一次。三段各有截图、有效相机及非静音音频样本。Esc 暂停 V01 冻结帧并屏蔽 F9，恢复后继续。F9 三段均验证，Anim01 中 Restart 取消旧代演出。自然和跳过 V02 都恢复未盖章预摆信、镜头与 S02 控制。自然 V02 后实际按 W 起身，沿可行路径行走到门并选择 Follow，V03 与 V04 自然播放且只进入一次 S04。测试记录见 qa-s01-results.json 和 qa-timeline-capture.json。

### 2026-11-18 合并收尾与交接

- Stay 用正式入口及 F9 定位到 Choice，实际坐姿等候 15.02 秒。初次暂停用同帧透明度作基准，读到当前帧最后一点推进；复测从暂停后的稳定帧取样，0.4 秒内透明度保持约 0.2595，桌面保留且未触发释放，恢复后只在 alpha=1 时释放一次。V04 自然进入 S04 并跳过 V03。专项 38 项全通过，记录见 qa-stay-result.json。
- S04 另 8 项通过，含周二亮场同事与人声、Esc 所用暂停接口、恢复当前日、取消时演员和四路声源清理、Restart 恢复 V00。记录见 qa-s04-edges.json。
- 回到正式 PostOffice 编辑模式，无未保存改动。开发起点 FromBeginning、后台运行关闭、原帧率和暂停状态已恢复。两份场景在 Play 前后哈希一致。合并期间队友场景有单独保存，保留其当前文件；本批只写正式场景。既有 19 个 AudioSource 和 3 个事件音组件序列化不变。

实际改动为本 change 的 proposal/design/spec/tasks、Assets/Scenes/PostOffice.unity、Assets/InGameAnimation/Flow/InGameFlowBridge.cs、Assets/InGameAnimation/Week/Scripts/WeekGame.cs、WeekGame.Desk.cs、WeekGame.Show.cs 和 Assets/Scripts/PostOffice/H3/PostOfficeS04EventAudio.cs。正式场景绑定 WeekGame.originalEventAudio 到原 S04 Tuesday Event Audio，原雨、手机和办公室源的槽位沿用；无需新增工程文件或修改运行场景列表。源码及重复 PowerShell/输入夹具仅保留成功结果与失败尝试区分，所有验收证据在 Library/CodexPostOfficeMerge_20261118。

手动复查可在正式场景从 FromBeginning 点击 Play，完成五封，确认三段演出后 WASD 能起身；也可把开发入口临时切到 S04。完成周一到周五，打开周五手机检查分句字幕，在成绩页停留后按 R 验证回周一，再走完后点击进入 Saturday evening、V05、最终盖章、V06/S06。周二可停在桌前直到两位同事离场，确认原交谈、脚步和开关门。

边界：Stay 走实际坐姿超时，没有单独重跑主动坐回；S10 两版本保持原引用，未重新 Play。未构建 Player 或提交。

## 7. 演出推车轮子修正

- [x] 7.1 修正正式 PostOffice 中 `V01/Shot13/Cart13` 和 `Anim01/Cart` 的八个轮子局部旋转，仅保存 `Assets/Scenes/PostOffice.unity` 中的场景实例。
- [x] 7.2 在 Unity Editor 预览 V01 末尾转弯、Anim01 空车进场和满车离场，核对轮面竖直、轮轴横向及车体轨迹。记录场景差异与复查时点。

正式场景已保存两台推车的 8 个轮子旋转。保存前后场景均为 7309 个序列化区块，差异仅见于两台推车实例的轮子局部旋转。队友场景、共享推车 prefab 及相关 Timeline／动画文件哈希一致。

从磁盘重开临时预览场景，以 30 fps 采样 V01 末尾、Anim01 空车进场和满车离场共 390 帧。各镜头的轮面均竖直，轮轴横向并随原轨迹转向。手动复查可在 PostOffice 的 Timeline 查看 V01 约 69–76 秒，Anim01 约 5–7.6 秒与 25.8–28.6 秒。本批使用 Editor 预览采样，未进入 Play Mode。

## 8. 游戏内演出两位坐姿同事

- [x] 8.1 调整正式场景 V01／Anim01 的同事显隐配置；在 5:47 台灯切镜隐藏两位坐姿同事，保持至首次起身并在退出和后续分支归还状态。
- [x] 8.2 在正式 PostOffice 复核 V01、Anim01 白天与 5:47 切镜、V02、首次起身、暂停／跳过／重开及后续分支显隐。

正式 PostOffice 保留原两位同事 `Character_BusinessMan_Shirt_01` 和 `Character_BusinessWoman_01` 的座位与工作循环。场景只调整 V01／Anim01 的隐藏名单和正式演出接线。演出接线在 Anim01 的桌钟采样到 1067 分钟时隐藏两人的渲染器，离开选择段时恢复状态。队友场景与三段共享 Timeline、Anim01 动画的哈希一致。

Unity 6000.3.23f1 编译完成后专项 Play 的 46 项检查通过。V01 和 Anim01 白天的两套工作循环持续运行，暂停保持白天画面，5:47 台灯镜头、V02、起身提示及实际按 W 起身时均隐藏。Stay 分支恢复原呈现。F9 跳过到傍晚和首次起身仍隐藏，重开恢复白天同事。V01／V02 使用开发跳过结束首轮相关镜头，Anim01 自然越过 5:47 接入 V02。验证记录见 `Library/CodexPostOfficeSeatedWorkers_20261118/qa-seated-workers.json`。

手动复查可从正式 PostOffice 完成 S01 五封信，检查 V01 与 Anim01 的两位坐姿同事。Anim01 约 34.23 秒切到台灯时两人应已隐藏，直到 V02 后实际按 W 起身。随后可选 Stay，确认原呈现恢复，重开可再次看到两人。改动文件为 `Assets/Scenes/PostOffice.unity`、`Assets/InGameAnimation/Flow/InGameFlowBridge.cs` 及本 change 的四份规划。已回到编辑模式并保留原未保存现场，磁盘场景与专项 Play 前一致。

## 9. 统一 PostOffice 左键环顾

- [x] 9.1 统一 PostOffice 可手动环顾段的左键拖动，隔离桌面及站姿单击、翻信手势、剧情输入锁和街区控制，并更新 S01 开场文案。
- [x] 9.2 在 Unity 验收 S01／S02／S04／S06／S10、点击与拖动隔离、教程、暂停与重开，复核街区原操作。

新增 `Assets/Scripts/Shared/Interaction/LeftDragGesture.cs` 及其 `.meta`。接入 S1OpeningController、S02／S04 PhoneMessage、S02Choice、PostOfficePlayerModeAdapter、S06Controller、S10Response、CompactDistrictTestPlayer 和 WeekGame.Look。S04 坐姿沿用现有拖动调校。邮局站姿显式启用左键拖动，街区使用原默认站姿输入。正式 PostOffice、Ch2_Dev、Ch3_Dev 和共享输入资产在验收前后哈希一致。

在 Unity 6000.3.23f1 编译和专项 Play 中，S01／S02 33 项，S04 11 项，S06 8 项，S10 12 项及街区默认控制器 6 项全部通过。覆盖原教程位置的更新文案、桌面盖章／送信／翻信、手机短按，左右键隔离，站姿短按坐回，S06 瞄包拖动与短按，S10 工作和回应的拖动及超时接管，以及暂停、重开和光标重新锁定。S06 先验证实际起身交接，再用交互范围内的临时站位检查开包。街区使用相同脚本的无邮局配置实例覆盖其默认自由转头。结果见 `Library/CodexPostOfficeLeftDrag_20261118`。已恢复 FromBeginning 和编辑状态。

手动复查从正式 PostOffice 的开场桌面开始。在信或章上按住左键拖动超过约 20 像素，视角随拖动而转，松开不操作目标。再短按同一目标应正常拿信或盖章。读信时拖动应翻面。S02／S04 起身后和 S06 找包阶段重复拖动与短按，分别应只转头或执行相应点击。S10 在工作及回应时用相同手势核对相机。

## 10. 纠正站姿环顾并统一坐姿手感

- [x] 10.1 恢复邮局起身后的自由鼠标视角和原准星点击，把 S04 坐姿缓动、转速和限位应用到其他坐姿，保留现有教程、模态门禁和 S10 回应接管。
- [x] 10.2 专项核对 S01／S02／S04／S06／S10 的站坐交接、坐姿缓动、准星点击及剧情锁镜。

新增 `Assets/Scripts/Shared/Interaction/SeatedLookMotion.cs` 及其 `.meta`，由 S1OpeningController、WeekGame.Look 和 PostOfficeS10Response 共用。常规坐姿采用 S04 的 0.12°/像素、0.06 秒跟随和柔和限位。S04 继续读取现有场景调校。S10 回应继续按原横向限速，以实际渲染角度计算主动转头。停止使用 LeftDragGesture 的站姿相对位移分支。

CompactDistrictTestPlayer、PostOfficePlayerModeAdapter、PostOfficeS02Choice、PostOfficeS06Controller 已恢复到本批站姿更改前的文件内容。WeekGame.Look 的站姿视角和坐回点击也已恢复。开场现有左键教程与信／章／手机短按、读信翻面继续适用。第 9 节记录的是修正前的实施和测试历史，以本节和修订后的规格为准。

Unity 6000.3.23f1 最终编译零错误。专项 Play 中 S01／S02 32 项，S04／S06 22 项，S10 20 项全部通过。S01 实测越过阈值无跳动，松手后由缓动到达目标角，靠近限位减速；S02、S04 和 S06 均验证站姿无需按键转头，以及原准星坐回或开包。S06 从站立交接进入自由行走，按交互范围内的临时站位检查开包。S10 通过正式加载入口验证自动分信和回应的缓动、横向限速、输入中断清理及四秒接管。另在 Editor 检查了最终 S04 失焦时清空旧拖动和缓动。结果位于 `Library/CodexPostOfficeLeftDrag_20261118/qa-s01-feel-result.json`、`qa-restored-standing-s04-s06-result.json` 与 `Library/CodexPostOfficeSeatAndStand_20261118/qa-s10.json`。已恢复 FromBeginning 和编辑状态，场景和共享输入资产哈希一致。

手动复查可在 S01 或 S04 坐姿按住左键拖过阈值，比较同幅度的转速、跟随和限位，再在 S02 或 S04 按 W 起身，不按鼠标键移动即可转动视角。瞄准工作台短按坐回后，应再次使用左键拖动。S06 准星可按原方式点击包，S10 回应遵守原情节接管。

## 11. S02 站坐短黑场及 S04 准星

- [x] 11.1 实现 S02 起身与坐回的短黑场，保持原阶段交接和门禁，并将 S04 站立准星统一为 S02 外观。
- [x] 11.2 在 Unity 核对全黑切机位、显示与输入恢复、暂停／重开和原分支交接，以及 S04 准星外观、站立与坐回。

S02 使用与 S04 相同的 0.14 秒渐黑和 0.22 秒渐亮，在全黑时起身或提交点击坐回的 Stay 分支。短转场持有输入锁，暂停冻结动画，重开清理遮罩和输入锁。S04 复用 S02 的白色圆点创建逻辑，匹配实际屏幕尺寸和居中位置，坐下或解除光标锁定时隐藏。

Unity 6000.3.23f1 编译零错误。专项 Play 共通过 63 项检查。S02 站坐测试用 W 和准星点击验证全黑切换、暂停、亮场后自由转头、Stay 只提交一次及重开清理。原分支短测用临时缩短的坐姿等待和原门口锚点，验证自动 Stay 和 Follow 均按原入口触发。S04 验证圆点实际渲染、同款字体与尺寸，以及起身、光标解锁／重锁和坐下时的显示。结果位于 `Library/CodexPostOfficeBlink_20261118` 的 `qa-s02-blink-result.json`、`qa-s02-existing-branches-result.json` 和 `qa-s04-dot.json`。Unity 已回到原开发起点 FromBeginning，场景与共享输入资产哈希一致。

## 12. S04 周五手机阅读卡

- [x] 12.1 在正式 Review Week 接入场景已有的 S02 同款手机阅读卡。停止周五分句字幕，保留四句正文、震动与拿起声，接入关闭放回与清理。
- [x] 12.2 在 Unity 核对来电、手机拿放和全文、两种关闭、暂停、忽略来电完成周五、成绩页重玩及状态清理。

`WeekGame.Desk.cs` 把周五手机点击送给已有的 `PostOfficeS04PhoneMessage`。手机拿起时停震并播放原拿起声。阅读卡完整出现后记录已读，点 X 或卡片外关闭，归位后释放桌面输入。`WeekGame.cs` 在当天结束、重玩或章节中断时清理阅读状态。手机组件以本次周五的位置、旋转和比例归位，正式场景及输入资产哈希一致。

Unity 6000.3.23f1 编译零错误。正式场景从 S04 预览通过开发跳日进入周五，55 项 Play 检查通过，包括实际鼠标点击、四句顺序、卡内点击、X 与卡外关闭、暂停、手机归位、已读防重复、忽略后盖章与成绩页 R 重玩，以及打开时取消的清理。结果位于 `Library/CodexPostOfficeS04Phone_20261118/qa-s04-phone.json`。已恢复 FromBeginning 和原 Editor 状态。

手动复查时，从 S04 周五等来电，点击手机，确认四句一次显示。点 X 或卡外后可继续盖章。另可忽略来电盖章，到成绩页按 R 回周一。

## 13. 玩家桌杯统一为 PR_Cup_Bodhi

- [x] 13.1 用 `PR_Cup_Bodhi` 替换正式 PostOffice 的玩法桌杯并重绑 gameplay 与演出的引用，沿用桌面摆位、阶段显隐、S04 杯贴和喝咖啡。
- [x] 13.2 在 Unity 核对新杯的网格、材质和桌面接触，验证 S01 至 S02 演出交接的显隐、S04 周一杯贴与喝咖啡、换日和重玩。

正式 `Assets/Scenes/PostOffice.unity` 新建独立 `S1 Opening/PR_Cup_Bodhi`，复用 Anim01 的网格、五个材质和 1.875 倍比例，保留原桌位的水平位置与朝向。杯底与 S01、S04 桌面交点一致。S1Opening 与 WeekGame 的桌杯引用、InGameFlowBridge 与 V02 的遮挡引用均指向新杯。场景差异只有旧杯层级、新杯层级、父节点及四个接线组件。

Unity 6000.3.23f1 专项 Play 共通过 32 项检查。S01 用正式玩法接口处理五封信，并用开发跳过辅助观察 V01、Anim01、V02 和 S02 傍晚的交接。各段已采样帧中无重复玩家杯。S04 从周一预览用鼠标点击喝咖啡和读杯贴，验证归位、周二至周五隐藏、成绩页按 R 恢复周一。结果位于 `Library/CodexPostOfficeBodhiCup_20261118` 的 `qa-s01-result.json` 和 `qa-s04.json`。已恢复 FromBeginning 和原编辑状态。

手动复查时，在 S04 周一分别点击外带杯及杯贴，核对杯底贴桌、喝完归位和便条可读。接着核对换日隐藏和 R 重玩恢复。S01 至 S02 的演出可观察画面是否出现重复玩家桌杯。

## 14. S04 周五亮场即来电

- [x] 14.1 移除周五来电的 7 秒等待，在桌面首次亮起可点击时开始来电。
- [x] 14.2 在 Unity 核对亮场来电、立即点阅、忽略后快速盖章结算、暂停与 R 重玩。

`WeekGame.Desk.cs` 移除 7 秒等待，使用原 `PlayDay` 的亮场调用点。Unity 6000.3.23f1 编译零错误。正式场景从 S04 预览用开发跳日进入周五，33 项专项 Play 检查通过。三次都在黑场保持静音，亮场首个可点击帧开始震动。验证了鼠标立即接听、暂停与恢复、成绩页按 R 重玩和取消清理。忽略来电后快速检信及盖章约 3.24 秒进入结算。已恢复原 S04 开发起点与未保存的编辑状态，场景及输入资产哈希一致。

证据在 `Library/CodexS04FridayEarlyRing_20261118/qa-friday-ring.json`。手动复查时进入周五，亮场即能接听，也可忽略手机快速盖章进入成绩页。
