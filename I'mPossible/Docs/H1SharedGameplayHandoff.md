# H1 共用能力交接

Change：`implement-h1-shared-gameplay-foundation`。Unity `6000.3.23f1`；当前静音、视频占位。2026-10-01 Henry 授权本次编译、H1 新资源创建及 H1／S01 Editor 集成验证，并取消 Kx 反馈门槛。代理验证与 Henry 手感验收分别记录。

## 1. 盘点（2026-10-01）

| 入口／已有能力 | 复用方式 | 新增内容 |
| --- | --- | --- |
| `Assets/Scenes/PostOffice.unity`；S1OpeningController、S1RunState | 保留八封内容／贴图、鼠标翻面／E 已读门槛、正确章／篮、动画与 8:43 自动接缝 | 阶段事件、共用状态桥接、共用占位呈现 |
| Kx `CompactDistrictTestPlayer` | 原脚本不改；示例适配器调用已有 `SetInspectionInputSuppressed`／`SetCursorLocked` | 控制占用适配；正式 CompactDistrict 场景不加组件 |
| LocalizationManager、LocalizedTMPText；`Assets/Resources/Localization/` | EN 默认、ZH 回退、JSON key、语言变化通知、既有 TMP 字体 | 明确的 H1 示例 key、当前呈现刷新 |
| 现有依赖 | Input System 1.20.0、URP 17.3.0、uGUI 2.0.0、Pipeline 0.7.0-exp.1 | 无新增 Package；新建独立示例与空 AudioMixer |

S1SessionMemory 在 `S1RunState.cs`，仅承担 S01 信件记录；共用剧情状态另设。Localization 有自己的 asmdef 且 autoReferenced；当前其他玩法编入 Assembly-CSharp。新组件沿用这一编译布局，避免引入互相引用的程序集。

EN／ZH JSON 仅追加 H1 示例 key，保留 Kx 所有旧条目。S01 增补由 Henry 拥有的生命周期／呈现桥接；Kx 源文件与正式街区保持其提交的内容。

### 实施期间的盘点更新

2026-10-01 实施期间，工作区出现并已纳入 depot 的 `GameSessionState`、`MemoryCaptureService`、`WorldInteractionQuery`、`ObjectInspectionPresenter`、`InspectionInputAdapter`、`DialogueSequencePlayer`、`SubtitlePresenter` 与 Q1 消费方。对应四个 active change 已被标记任务完成：`add-shared-session-state-and-capture`、`extract-shared-world-inspection`、`extract-shared-dialogue-presentation`、`implement-k2-q1-delivery`。任务标记不代替本 change 的集成验收。

已核对 Kx 提交 331473（partly finish K2），并通过新增适配层复用上述库。GameSessionState 的七个 bool 及 Generation 为统一来源；扩展类型存储不复制它们。H1 不修改 Kx 的 Q1、Player、检查／对白／字幕／会话／截图逻辑。Kx 反馈由 Henry 取消，未声称 Kx 亲自验收。

## 2. 状态与故事对应

`SharedGameSession.Ensure()` 取得同局宿主。普通切场景用 `EnterSegment(sceneId, segmentId)`；只有真正重开用 `BeginNewRun()`。状态默认 bool=false、missed beat=0、路线未选。`TrySetBool`／`TrySetInteger`／`TrySetRoute` 返回成功与否；未知 ID、类型错误、越界值明确报告。同值不再次通知。统计标志不自动阻止剧情。

示例：

```csharp
var session = ImPossible.Shared.SharedGameSession.Ensure();
session.State.TrySetBool("FLAG_Q1_SAW_MAILBOX", true);
session.EnterSegment("Q1", "DOOR_UNLOCKED");
// 场景 OnEnable 订阅，OnDisable 解除；启用时先读当前状态。
```

状态注册表沿用 `05_systems.zh-CN.md` §8：S01 教程、S02／S04 统计、S06 笔记与包、Q1–Q3、S08 三节点／拾信／missed beat／A-B 路线、S10 第五篮与转椅。截图持久化、检查点与完整 KO 文本归 H6。

## 3. 验收记录

| 验收 | 当前结果 |
| --- | --- |
| Henry 授权的 H1 Editor 组件集成 | 63＋8 项通过；控制／检查、对白／范围、状态／标记、演出／音频／本地化及跨场景 |
| Henry 授权的 S01 回归 | 62＋11 项通过，原 EditMode 5/5；事件、时序、材质与安全退出 |
| Henry 授权的 K1 兼容检查 | 本地 CompactDistrict #2 控制／标牌／锚点 10 项通过；原 Q1 入口笔记沿用其关闭逻辑 |
| Henry 本次亲自手感复查 | 未声称；第 4／8 节提供可选复查步骤。此前 S01 最终翻面方向已由 Henry 验收 |
| Kx 反馈 | Henry 已取消此门槛；Kx 未亲自验收，不阻塞 H1 收尾 |
| 正式声音／视频／KO／Player 构建 | 本 change 未验收 |

完整验证结果见本 change 的 `verification.md`；以下说明适用于已创建的资源。

Kx 受保护基线覆盖 14 个唯一文件，最终 SHA-256 均相同。街区场景 haveRev=2、headRev=4，保持本地版本；Q1 与共用接口源码已为 depot 最新版本。当前原场景运行时包含 Q1 Controller 与入口笔记，本次仅验证 K1 控制兼容，没有完整 Q1 投递／截图或 #4 场景验收。原 PostOffice 场景和 meta 未产生内容修改，桥接在运行时绑定。证据脚本与最终日志保存于 `Docs/H1Validation/`。

## 4. 直接打开的入口

- 主示例：`Assets/Scenes/H1SharedGameplaySample.unity`。
- 同局延续：`Assets/Scenes/H1SharedGameplayContinuation.unity`。
- 实际办公室：`Assets/Scenes/PostOffice.unity`，桥接在 Awake 自动绑定，无需手动改场景或重挂信件。
- 新资源：`Assets/Shared/H1/Conversation.asset`、`Replay.asset`、`Video.asset`、`Still.asset`、`Still.png`、`Placeholder.mat`、`H1SharedAudio.mixer`。

打开主示例点 Play：WASD 移动、鼠标环顾；靠近并对准前方信箱后左键检查。通用检查达到 1 秒后左键或 Esc 关闭，提前关闭会排队到最短时间。F1 打开开发工具并释放光标；再次 F1 恢复。开发工具可启动对白／静帧／视频、中断后立即重播、清目标、叠加控制所有者、跳过淡出窗口、切 EN／ZH、同局切场景及新局。

白模位置：玩家起点 z=-5，信箱 z=-1；左方为关闭强调的静帧检查物，右方信箱前有遮挡墙；更前方 NPC 的 DialogueZone 启动可中断对白，左前方 DwellZone 验证背对时仍累计停留。门与小标记在远侧。UI 显示示例说明和当前局标志，均只供开发。

`Tools/ImPossible/H1/Create Sample Assets` 是资源首次创建入口，现有场景已经生成。菜单遇到同名文件会停止，不覆盖现有资产，不改 Build Settings；无需再次运行。

## 5. 实际 Hierarchy 与引用

| 对象 | 挂载及必填引用 | 验证结果／对应故事 |
| --- | --- | --- |
| Sample Player / Main Camera | Kx Player、CharacterController、PlayerControlGate、SharedPlayerAdapter；adapter.gate／standingPlayer；SharedInteractionController.view／gate／inspection | 步行／检查恢复；Q1、S06 共用第一人称 |
| MailboxRoot / Visual | 根 SharedInspectableTarget，Visual 子 cube 有 Collider；visual 引用子对象，ID=INSPECT_H1_MAILBOX，textKey=OST_H1_SAMPLE_MAILBOX，3m／5°／1s | 检查后写 FLAG_Q1_SAW_MAILBOX，撤搜索范围并显示门标记；对应 Q1 信箱解锁 |
| StillInspectableRoot / Visual | 同上，still=Still.png，emphasize=false | 居中静帧与不强调例外；供笔记等物件复用 |
| BlockedInspectableRoot / Occluding Wall | 检查物前放普通 cube Collider | 视线被挡不触发 |
| DialogueZone / DwellZone | BoxCollider.isTrigger=true；InteractionZone.playerRoot=Sample Player，TRG_H1_DIALOGUE／TRG_H1_DWELL，oneShot=true，dwellSeconds=3 | 转头继续听、退出中断、一次性消费；对应 Q2／S08 |
| SearchArea / DoorMarker / NextTarget | 条件组件留根，visualRoot 指向 Visual 子物件；SearchArea 使用 MailboxSeen=false，门标记 true；下一目标使用 FLAG_Q1_COMPLETE | 检查后解锁；继续听临时隐藏，结束重读条件；对应 Q1／Q2 |
| H1 Sample Services | SharedDialogueAdapter.player／subtitles、Kx DialogueSequencePlayer／SubtitlePresenter；driver.Start 绑定 dialogue 通道并 Configure 专属 VO 源 | 默认 1.5s，第二行后显式 3s；无 VO 仍推进 |
| Full screen sequence | SharedSequencePresenter.controlGate／viewCamera／panel／title／subtitle／stillImage；hiddenHUD=Development HUD CanvasGroup | 正常完成与取消分开，BeforeReveal 在淡出前；对应 S01 和后续视频槽 |
| Audio Router | SharedAudioRouter.mixer 及 music／ambient／sfx／vo／pa 各组 | MUSIC 默认 -80dB；没有 AudioClip；对应全局五路声音 |
| PostOffice S01 runtime components | S1OpeningController 自动创建 gate／presenter／S1SharedBridge 并 Connect | TutorialCompleted 来自第五封入篮动画后；V00／V01／终点与 Restart |

视觉模型统一放在 Visual 子对象，交互根保留 ID、Collider 或引用。改模型只换子对象及 visual 引用。条件组件的 visualRoot 不能指向自己，否则关闭对象会一并停掉监听；组件会给诊断。

## 6. 新物件最小接入

1. 新建 `MailboxRoot` 空对象，在其下建 cube 命名 `Visual`；cube 保留 Collider。根挂 `SharedInspectableTarget`，填唯一 targetId、visual、textKey；固定环境物件勾 fixedObject，默认 3m、5°、1 秒。
2. 玩家根加 `PlayerControlGate` 与 `SharedPlayerAdapter`，adapter 引用 gate 和 Kx Player；相机与 `SharedInteractionController.view` 相连，gate 引用同一个门，inspection 引用 Kx `ObjectInspectionPresenter`。检查 overlay、TMP_Text 和 RawImage 可参照示例复制；纯实体不分配 still。
3. 可在 `onCompleted` 接自己场景的公开方法；方法调用状态写入，不必复制 S1OpeningController。
4. 做范围对白：建空对象＋BoxCollider，勾 Is Trigger，挂 InteractionZone，playerRoot 指玩家根；onEntered 接场景方法播放序列，onExited 在场景启用阶段调用 Interrupt。
5. 状态标记：根挂 ConditionalWorldMarker 或 ConditionalUIBinding，visualRoot 指子对象，填已注册 bool 的 stateId 和 expectedValue。

```csharp
// 一次占用只释放自己的句柄，允许与视频重叠。
var lease = gate.Acquire(ImPossible.Shared.ControlChannels.All,
                        ImPossible.Shared.SharedCursorPolicy.Free);
lease.Dispose();

// 对白沿用 Kx 的数据／播放器／字幕，adapter 添加新局生命周期。
dialogue.Play(definition);               // SharedDialogueDefinition，内部是 DialogueLine[]
dialogue.Interrupt("left enabled zone"); // 立即停当前 VO，请求约 0.3s 清字幕
dialogue.CancelForReset();               // 取消旧运行，不发正常完成

// 条件显示每次恢复都重读当前状态。
var hidden = marker.HideTemporarily();
hidden.Dispose();

// 准备先于淡出和正常完成；取消不调用准备／正常推进。
var run = presenter.Play(videoDefinition, PrepareSceneUnderCover);
presenter.Cancel();
```

Kx Player 的已有抑制入口同时管理移动／环顾，H1 检查和视频均请求这两个通道。SharedPlayerAdapter 的 movementAllowed／lookAllowed UnityEvent 可接其他控制器的独立开关；本 change 没有改变 Kx 的算法或调用方。S01 保留坐姿±90°／±40°、既有默认俯角和专用实体翻信。

状态 ID、类型和统计属性的完整列表见 `SharedStateStore.Definitions`／源文件。原 GameSessionState 的七个 ID 直接委托；其他注册项包括 Q2／Q3、S08 0–3 missed 与 A／B、S10。统计标志仅记录，不由共用层自动作为剧情门槛。订阅 State.Changed／RunReset 的消费者在 OnEnable 先读取当前值，在 OnDisable 解除订阅。

## 7. 演出、声音及 S01 边界

SharedSequenceDefinition 可配 sequenceId、duration、fadeOutSeconds、subtitleKeys、静帧、相机姿态。replacementClip 是正式片源的配置预留，本版只播占位／静帧；正式 VideoPlayer 和声轨由素材接入另行验收。正常结束可去 exitCameraPose，取消恢复原相机；HUD 和输入仅释放本运行的占用。

S01 仍为 V00 18 秒直接切入 → 五封教程 → 三封追加或 20 秒 → 8:43 → 自动落纸鹤 → V01 10 秒／1.5 秒淡出 → 三封自动分信 → 终点。BeforeReveal 调用既有 PrepareAutoSortDesk，在画面露出前完成纸鹤与三封自动信准备。八封内容／贴图、鼠标翻面、E 已读门槛、盖章与落篮业务没有重写。

S1SharedBridge 暴露 Inspector UnityEvent：onRunStarted、onTutorialCompleted、onVideoStarted、onVideoCompleted、onOpeningCompleted；S1OpeningController 同时提供对应 C# 事件。教程 flag 来自真实第五封入篮后，重开通过已有 GameSessionState.BeginNewGame 清原标志及内存截图，再清 H1 扩展状态。

AudioMixer 的五组音量参数是 MUSIC_Volume、AMBIENT_Volume、SFX_Volume、VO_Volume、PA_Volume。SharedAudioRouter.SetVolume／SetMuted 单独控制各组；CreateVoiceSource 为调用方创建专属 VO 源，PlayVoice 的 IDisposable 只停止该源。当前没有声音素材，无声结果不等于正式 VO、Sound Design 验收。

## 8. 手动复查与下一项

主示例按第 4 节操作，重点确认检查关闭手感、F1 工具、留下／离开对白及视频返回；从开发工具进入 Continuation，值应保留，新局应清零。PostOffice 再按熟悉的快速三封／20 秒路径跑一次，V01 露出时桌面已就位。完整通过条件与本次证据覆盖见 change 的 tasks／verification。

H1 对应 GameDesign §7 共用规则；白模检查映射 Q1／S06，范围／对白映射 Q2／S08，条件标记映射 Q1／Q2，演出实际接 S01 且供后续 V02–V10 使用。H3 仍独立实现 S02–S04 串场；正式门／椅子分支、后续 NPC 演出、声音、视频、完整 KO、持久化与 V09 组合不计入本示例。H3 前置 H2 已满足，无需等待 Kx 反馈。

## 9. 最终实现文件与交付状态

| 路径 | 本次实现 |
| --- | --- |
| `Assets/Scripts/Shared/State/` | SharedStateStore.cs、SharedGameSession.cs |
| `Assets/Scripts/Shared/Interaction/` | PlayerControlGate.cs、SharedPlayerAdapter.cs、SharedInspectableTarget.cs、SharedInteractionController.cs、InteractionZone.cs；其他 Kx 原文件不改 |
| `Assets/Scripts/Shared/Dialogue/` | SharedDialogueDefinition.cs、SharedDialogueAdapter.cs；Kx 原播放器／字幕／数据不改 |
| `Assets/Scripts/Shared/Presentation/` | ConditionalUIBinding.cs、ConditionalWorldMarker.cs、SharedSequenceDefinition.cs、SharedSequencePresenter.cs、SequenceHudVisibility.cs |
| `Assets/Scripts/Shared/Audio/` | SharedAudioRouter.cs |
| `Assets/Scripts/Shared/Samples/`、`Assets/Editor/Shared/` | H1SampleDriver.cs、H1SampleAssetBuilder.cs |
| `Assets/Scripts/PostOffice/S1/` | 修改 S1OpeningController.cs；新增 S1SharedBridge.cs |
| `Assets/Scenes/H1SharedGameplay*.unity`、`Assets/Shared/H1/` | 两个独立场景、对白／视频／静帧配置、简单材质与图片、五路 Mixer；新增脚本和资源均包含对应 meta |
| `Assets/Resources/Localization/en.json`、`zh.json` | 仅追加 H1 示例 key |
| `Docs/H1Validation/`、H1 change 的 `verification.md` | 可复查探针、最终结果与保护文件 SHA；不参与产品脚本编译 |

H1 apply 为 28/28；DevPlan 已记录交付和下一项 H3。新增文件已 P4 Add、已有修改已 Edit，提交由 Henry 审核。apply 不自动归档或同步主规格。编译与组件验证通过不代替正式声音、片源、完整 KO、Player 构建或双方主线联调。
