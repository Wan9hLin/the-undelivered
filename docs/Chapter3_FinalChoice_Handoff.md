# 第三章双便签最终选择交接

## 2026-11-12 便签过渡与按钮悬停

第二张写完后，比较界面先读取原先左侧小便签与中央第二张便签的实际屏幕四角，再关闭书写界面。新界面从完全一致的位置／大小开始，默认约 0.9 秒以两端零速度、零加速度的缓动同步完成第一张放大与第二张右移，背景遮罩也平滑衔接。纸面落位后，按钮用约 0.2 秒淡入，再开放新的点击。

FinalChoice 的 `comparisonMoveSeconds`／`comparisonButtonsFadeSeconds` 可调节这两段时长。过渡期间按钮不接受点击；暂停冻结动画，恢复后继续同一进度，重开取消旧界面。位置通过屏幕坐标转换，因此保留原书写 Canvas 与比较 Canvas 不同 CanvasScaler 下的视觉连续性。按钮统一采用明确的 ColorTint：常态深色、鼠标悬停变亮、按下变深，颜色过渡约 0.12 秒。

本次只改运行时代码及本说明，未运行 Unity 编译或 Play。待用户复查：两张便签交接首帧无跳位；三种画幅下放大／右移自然且内容完整；两按钮均可悬停高亮；暂停／恢复／重开正常，按住鼠标跨过动画结束不能提交。

Change：`1109-kx-ch3-final-choice`。实施日期：2026-11-11。Unity：6000.3.23f1。

## 本轮行为与入口

打开 `I'mPossible/Assets/Scenes/Ch3_Dev.unity`，由用户等待 Editor 编译后进入 Play。沿现有入口查看蓝屋信件、完成蓝屋对话获得岛屿线索，再从 TimeSign 或售票员任选一个来源推进。乘船成本与回家后果便签按原顺序完成全部字幕和五条书写后，自动进入最终比较，不需要收起便签或再次走向出口。

比较界面左侧是“现在去岛上”，按钮“坐船去岛上送信”；右侧是“今天先回家”，按钮“直接回家”。没有默认选择、倒计时或等待后自动选择。两侧各保留五条，采用相同纸面、尺寸、文字配置和按钮表现。左右使用 `Chapter3NoteSnapshot` 的原有本地化键，语言切换只刷新呈现，不重播对白或书写，不新增另一份条目数据。

短按一次左鼠标提交对应分支，超过 0.65 秒的长按不提交。进入界面及暂停恢复后先等待 E／Esc／Tab／左鼠标释放，再越过一个保护帧接收新点击。按键 Submit 不触发选择，快速点击双方只接受第一次有效提交。提交后立即禁用两按钮，默认用 0.6 秒渐黑。暂停冻结淡黑，Tab 菜单仍可重开本章。

当前正式路线为“选择 → Ch3 淡黑 → PostOffice 对应结局”。`1109-kx-ch3-dual-endings` 已写入运行时接收器，FERRY → WorthDeliver、HOME → Later，调用带原 SessionGeneration 的公开入口；不先播放独立 V10。接收器未安装或被禁用时仍保留明确 DEV 占位。联合验收、失败恢复与实现边界见 [双结局交接](Chapter3_DualEndings_Handoff.md)。本轮尚未运行联合 Play。

## Inspector 与运行时绑定

不需要新增或修改 Scene／Prefab 绑定。现有 `Ch3FerryCostNote` 对象的 `Chapter3FerryCostNote.OnEnable` 获取或创建同对象上的 `Chapter3FinalChoice`，调用 `Bind(this)`。在 Play 中可查看该组件的 `notes` 引用；`fadeSeconds` 默认 0.6。下游组件可在 `Start` 获取这个选择组件并订阅事件，避免在源组件启用前寻找动态组件。

仍需保留的既有引用：

| 组件 | Inspector 引用 | 用途 |
|---|---|---|
| Chapter3FerryCostNote | chapter、investigation、letters | 章节生命周期、岛屿线索与信件检查 |
| Chapter3FerryCostNote | noteView、dialogue、subtitles、ticketPanel | 完成两段对白与书写后发出 BothNotesReady |
| Chapter3NoteView | chapter、root、paper、title、rows[0..4] | 最终比较的唯一纸面与文字模板 |
| Chapter3Foundation | controlGate、pauseContent、continueButton、restartButton | 输入租约及原章节菜单 |

现有场景的 paper 引用 `Assets/SeashoreArt/Texture/Original Note.PNG`（GUID `28a4616fee6397a42a324eaafa71891a`，1024×1024）。比较复制此 RawImage 和子文字的视觉配置，保留标题／五条内容安全区；禁用副本原 AspectRatioFitter 后按原图比例统一缩放，不修改源纸面或其导入设置。

两张完成时，在释放前置演出的 PresentationLease 之前先获取比较演出的租约，因此没有世界输入解锁间隙。运行时生成 `Ch3FerryCostNote/Ch3 Final Choice (Runtime)` Canvas（1280×720 参考分辨率、Scale With Screen Size、排序 110、GraphicRaycaster），复用现有 EventSystem。暂停菜单的既有排序 200 位于其上方。使用控制门后，原 LetterInspection Hub、互动提示与准星依其既有 CanExplore 规则隐藏；便签／售票对白由前置演出正常清理。没有覆盖原 UI 的显隐配置。

## 新状态与失效规则

`SharedStateStore.FinalChoice` 定义新键 `S08_FINAL_CHOICE`，类型为新增 `SharedStateKind.Chapter3Choice`。通过 `State.FinalRoute` 读取 `Chapter3FinalRoute.UNSET / FERRY / HOME`；`TryCommitFinalChoice` 仅在 UNSET 时接受 FERRY 或 HOME，重复提交返回 false。

`BeginChapter3FinalChoice(chapterGeneration, sessionGeneration)` 仅在代次变化时清除前局结果。同代次的重新绑定不会擦除已经提交的分支。本章 Restart、全局新会话均清除当前选择并使旧 Submission 失效。没有从旧 `FLAG_S08_PATH`、A／B 或已有统计值迁移新选择，也不会将 HOME 写入原来的 A／B Route 类型。旧定义及其使用者保持原语义。

| 新状态 | 选择 | 正式 PostOffice 参数 |
|---|---|---|
| UNSET | 尚未主动点击 | 无 |
| FERRY | 坐船去岛上送信 | WorthDeliver |
| HOME | 直接回家 | Later |

## 交给任务 6 的事件契约

`ChoiceCommitted(Submission request)` 在本地锁定及共享状态写入成功后立即发出一次。Submission 是不可变对象，带 `Route`、`Generation`（章节）、`SessionGeneration`（全局会话）及 `VideoId`。这个事件用于记录选择；正式 PostOffice 交接仅使用淡黑后的 EndingRequested。VideoId 只保留历史兼容含义，不参与加载路由。

`EndingRequested(Submission request)` 在淡黑全黑时发出一次。接收器先调用 `choice.IsCurrent(request)` 核对代次，并在回调中调用 `TryClaimPresentation(request, out ownedLease)`。只有首个接收器可成功领取现有世界控制租约，成功后比较界面隐藏，由接收器在领取前准备独立遮罩，再请求 PostOffice 加载并验证实际到达。没有成功领取时继续显示开发占位；后到的接收器仍可核对 `Committed` 并尝试领取，不能重新提交选择。暂停期间不能领取。

租约领取后由接收器负责 Dispose；接收器同时应监听 `ChapterResetting`、`SharedGameSession.RunResetting`，在自身禁用时取消媒体、回调及所属 UI／音频。每个异步回调再次核对 `IsCurrent(request)`，旧请求不允许启动 PostOffice 结局。Foundation 在章节重开时也会回收其登记的租约。不要把获取通知或加载接受当作正式结局已经完成，或在失败时重新放开世界控制。

提交时 Console 输出 `Ch3 choice committed: FERRY` 或 `HOME`，并带章节／会话代次和 `commits=1`。缺少接收器时额外输出明确的 DEV endpoint warning。`CommitCount`、`Committed`、`Diagnostic` 提供只读调试接口。

## 实际改动与 proposal 对照

以下路径以 `I'mPossible` 为根，除明确标注父目录文档外：

| 文件 | 操作 | 对应影响范围 |
|---|---|---|
| Assets/Scripts/Chapter3/Chapter3FinalChoice.cs 与 .meta | 新增 | 双便签布局、提交、淡黑、取消与结局交接 |
| Assets/Scripts/Chapter3/Chapter3FinalChoiceButton.cs 与 .meta | 新增 | 仅响应新鼠标点击，排除长按和菜单穿透 |
| Assets/Scripts/Chapter3/Chapter3FerryCostNote.cs | 修改 | 既有组件自动绑定最终选择控制器 |
| Assets/Scripts/Shared/State/SharedStateStore.cs | 修改 | 新状态、一次写入与代次失效 |
| Assets/Resources/Localization/en.json、zh.json | 修改 | 两按钮及开发占位的双语文本 |
| openspec/changes/1109-kx-ch3-final-choice/tasks.md | 修改 | 实施与交付状态，保留手动验收待办 |
| ../docs/Chapter3_FinalChoice_Handoff.md | 新增 | 本交接与验收记录 |

Scene／Prefab／美术与媒体资源实际改动：无。proposal 所列 Ch3_Dev uGUI／TMP／Button 绑定由现有便签组件在运行时完成，没有生成新的持久化 UI 资源，没有覆盖用户场景摆放。Package、项目设置、主设计文档、开发计划及其他 change 产物未修改。

Perforce：修改前已通过当前 client 的 fstat 确认 FerryCostNote.cs 与 tasks.md 为 pending add，SharedStateStore.cs、en.json、zh.json 为 open for edit。本轮新增的两份脚本、两份 meta 与本交接文档尚未 p4 add；apply 未包含新增跟踪授权，交由用户在审核后 Mark for Add。本轮没有执行 checkout、add、delete、revert、reconcile 或提交。只读连接使用 P4V 已有的 server／user／client：`ssl:perforce.etc.cmu.edu:1666`、`kshuai`、`kshuai_ETC-KSHUAI_PC`。

## 静态核对结果

- 双语 JSON 可解析，无重复键；新增三个键与快照所需十条便签文本均存在。
- 保存的 Ch3_Dev 中，前置控制器及 noteView 引用完整，纸面 GUID 与指定原图一致。
- 按 CanvasScaler 的参考分辨率及 0.5 匹配系数计算，1920×1080、1440×1080、2560×1080 中两张纸面和两个按钮均在画布边界内，两侧使用同一缩放。这个结果只核对几何边界，不代表实际 TMP 字形和换行已经验收。
- 新增两份脚本的 meta GUID 在 Assets 中各出现一次；静态复核了一次写入、先锁定后通知、暂停释放保护、重开及旧请求身份核对的调用顺序。
- 未主动运行 Unity 编译、EditMode／PlayMode 自动化测试、人工 Play 验收或 Player 构建。所有运行时结论仍须以下手动检查确认。

## 用户手动验收记录与步骤

| 任务 | 当前结果 | 操作与可观察标准 |
|---|---|---|
| 2.1 主动选择及一次提交 | 待用户执行 | 两张写完后不操作一分钟，无自动选择。分别重开后短按左／右按钮，日志仅有对应分支的一次 commits=1；快速交替点击不覆盖结果。两信息源各覆盖一次。 |
| 2.2 画幅／输入／暂停／重开 | 待用户执行 | 在 1920×1080、1440×1080、2560×1080 查看中英文。长按左鼠标跨进入界面或超过 0.65 秒后松开均不提交；新短按才提交。测试快速双击、Tab 暂停后点击 Continue、按键 Submit；菜单操作不选择。比较和淡黑中暂停均冻结，恢复后同内容／同进度。Restart 清空旧分支、旧占位和回调，新局可选择另一侧。 |
| 2.3 原纸面与文字安全区 | 待用户执行 | 比对第一张便签与最终两张的原纸面比例、标题和五行区域；窗口缩放及 EN／ZH 切换后无裁字、条目重叠或按钮挡字。确认两侧十条均完整。 |

还需用户复查全章重开后的旧信件检查、蓝屋对话与 TimeSign／售票员两路是否保持既有行为。当前接线由 `1109-kx-ch3-dual-endings` 负责，正式进入 Henry 的带参 PostOffice 双结局；独立 V10 已不属于当前路线。完整叙事及片尾素材覆盖仍须实看，不能凭加载 API 接受确认结局通过。

## dual-endings 接线后的状态补充（2026-11-11）

FinalChoice／蓝屋的普通离场清理不再清共享状态；显式 Foundation.RestartChapter 和全局新局才清除本章分支／线索。正常启动由 FerryCostNote 自动绑定同对象 Receiver；新增脚本、Inspector 开关、独立加载黑幕、到达验证和五项联合验收均见双结局交接。本文件上方原文件清单与静态检查保留任务5交付记录，不能当作任务6新增文件清单或运行时验收结果。
