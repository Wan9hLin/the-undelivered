## Context

动机及来源见 `proposal.md`。已确认 Unity `6000.3.23f1`，不需要升级 Package。

- `Q1DeliveryController.CompleteDoorAttempt` 已在有效交信与 `CAP_Q1_MAILBOX`／`CAP_Q1_DOOR` 检查通过后提交 `FLAG_Q1_COMPLETE` 并发出 `QuestCompleted("Q1")`。老人回屋在完成之后发生，不另作为计时前置。
- `DistrictDeliveryHub` 使用已保存 Canvas，验证完整三卡绑定，并持续更新整体 CanvasGroup。`Q2Card`／`Q3Card` 已存在；移除卡片或数组项会破坏验证。
- `DistrictDeliveryInspectionController` 的检查逻辑执行顺序为 -150，目前其他输入所有者出现时会主动关闭检查；Q1 自身的特写分支在普通输入门禁判断前响应 ESC／点击。
- `PlayerControlGate` 支持叠加 lease 与光标恢复；`InspectionInputAdapter` 可标记当帧 ESC 已消费。仅设置 `Time.timeScale = 0` 不能停止 Update 中的鼠标输入和特写关闭。
- Q1、NPC 路径、检查与对白主要使用 scaled time。音频不随 timeScale 自动停止，需要单独暂停；LateUpdate 中的头部朝向等仍需检查暂停时是否写入。
- `CompactDistrict_dev` 当前 `standaloneDevelopment = 1`，入口按 `memoReadAtStart = 0` 开新局并清截图。PostOffice 的 S01 初始化调用已有 NewGame／桥接，进入正常开场时会自行开启新轮。该跳场景是展示重入，不是保持第二章故事会话的正式接续。
- Editor 构建列表只有 PostOffice。`H1SampleDriver.GoToOtherScene` 已示例使用 `EditorSceneManager.LoadSceneInPlayMode` 按场景资产路径加载，适合本次 Editor 展示。

## Goals / Non-Goals

**Goals:** 以场景所有的单一 demo 控制者协调暂停、计时和加载，复用现有真实完成及会话清理；所有全局暂停资源均可确定释放；特写与剧情暂停后接续原进度。

**Non-Goals:** 不创建通用存档／全游戏暂停系统，不修改邮局章节，不实现 Q2/Q3 展示内容，不更改 `ReadyForS07`，不添加可见倒计时或发布构建任务。

## Decisions

### 1. 显式场景配置与保存的 Canvas

新增拟定 `CompactDistrictDemoController`，引用当前 Q1、玩家、控制门禁、保存的暂停 Canvas、两按钮及两个准确场景路径。控制者随街区卸载，不设为 DontDestroyOnLoad。提供显式 `demoEnabled`，仅在目标街区配置启用，非 demo 保持原行为。

Hub 增加可由 demo 配置驱动的仅显示 Q1 策略，对卡片根显隐，保留 `cards` 三项及标签引用。状态刷新只更新文字，不把被隐藏卡片重新打开；退出 demo 恢复原显隐。保存的 Q2／Q3 卡片隐藏状态需与配置一致，Edit 模式可预览，运行时不重建布局。整体 Hub 的检查／视频显隐继续由已有逻辑管理。

暂停 Canvas 使用 uGUI／TMP，置于现有检查 Canvas（sortingOrder 65）和字幕之上，遮罩拦截射线。只激活菜单内容，不通过关闭控制者来隐藏菜单。沿用本地化目录增加 EN／ZH 菜单文字，复用或补齐单一 EventSystem 及现有 Input System UI 路由，菜单 UI 音效若存在不受世界音频暂停影响。

考虑过直接删除 Q2／Q3 卡片或生成另一份 runtime Hub：会破坏三卡验证与制作约定，因此保留完整卡片，仅控制可见性。

### 2. 完成事件加本轮标识的有效时间等待

控制者在 Q1 开始前完成事件订阅，以 `QuestCompleted("Q1")` 为起点记录本轮 Generation 和 remaining = 20。收到重复事件不重置或叠加；只在该轮未暂停、未加载、Q1 仍有效且完成结果存在时减去 scaled deltaTime。下一帧达到零请求一次邮局加载。场景配置本身不把已有完成 flag 直接解释为新事件，避免旧轮误启动。

订阅共享 RunResetting／RunReset：现有 F5／F6 或其他显式新局同样取消旧等待。控制者禁用、Q1 停用、轮号改变、重开或跳场景均失效旧回调。独立重载由 Q1 现有 Start／RestartPrototype 开新轮，demo 控制者不再额外开一轮，避免双重 reset。

考虑过从敲門、对白开始或离开老人门口起算：不能代表完整交信。也不使用 real-time 等待，因暂停必须保留剩余时长。

### 3. ESC 统一优先级与可恢复的暂停所有权

demo 控制者在 -300 的共用输入与 -150 的信件输入之前处理 ESC（具体执行顺序在实现时与已有控制门禁核对）。暂停／继续当帧同时消费 ESC 和世界输入；相关检查分支应尊重已消费状态。暂停需要独立可查询状态，不能将任何其他普通输入 lease 都当作暂停。

进入暂停：记住原 timeScale、AudioListener.pause 与光标／控制状态，取得 ControlChannels.All 的 Free 光标 lease，显示菜单，冻结游戏时间并暂停世界音频。resume 只释放自己拥有的资源：恢复原 timeScale 与音频暂停值、隐藏菜单、释放自己的 lease。原检查或剧情 lease 保留，恢复后它们仍决定光标和操作权限。无其他输入所有者时恢复普通街区锁定光标。

暂停期间 Q1 及信件检查先检查 demo 暂停状态，不处理 ESC 关闭、点击、数字键、F5／F6、特写取消或世界交互。`DistrictDeliveryInspectionController.CanOpen` 的普通外部占用取消规则仍保留，但独立 pause lease 不得使原特写自动 Close。暂停菜单全屏遮罩阻挡检查 UI；直接点击关闭、翻页等回调也需遵守暂停状态，避免只靠 Update 判断造成穿透。继续当帧继续消费输入。

对白及普通 scaled coroutine／Animator 随 timeScale 暂停；检查 NPC 的 LateUpdate、零时长 coroutine 回调和任何不受 scaled time 约束的推进入口，必要时加只针对 demo 暂停的早退或等待，不通过禁用组件触发 OnDisable／Cancel。世界 AudioSource 由 AudioListener.pause 暂停；若已有 ignoreListenerPause 或 unscaled 动作仅对受影响来源补充处理。当前 demo 不新增 VideoPlayer；既有演出如有独立媒体时钟需要显式暂停／恢复。

考虑过只释放鼠标或只令 timeScale 为零：都无法满足暂停。考虑过禁用整套 Q1／检查组件：会触发清理和回调，破坏保留进度要求。

### 4. 单一场景操作入口与清理

自动到期和两按钮共用一个场景操作入口。校验目标存在／可加载后以 loading 状态锁定本次请求、取消计时、禁用按钮与 ESC，消费输入，释放暂停全局资源，再 Single 加载目标。Editor 路径加载复用现有示例并限制在 Editor 条件编译中；普通运行时如使用 SceneManager，只接受已配置可加载的场景并给出明确诊断，本次不改 Build Settings 也不宣称支持 Player demo。

重新开始使用街区当前准确资产路径，确保场景布置／角色／门回到保存入口，Q1 已有 standalone 初始化负责清本轮状态和截图。邮局由其已有 S01 初始化开启正常演示，无需改邮局脚本或提前手动 reset。

按钮双击、自动到期与菜单点击同帧均受同一 loading 标识保护；旧轮与旧控制者事件不再请求加载。加载前校验失败保留当前可操作场景；请求抛出异常时解除 loading、恢复原暂停／游玩状态及菜单重试能力。自动加载失败取消自动重试，记录明确诊断，避免每帧请求加载。

OnDisable／OnDestroy 清理需幂等，恢复自己持有的暂停资源、退订事件、失效轮标识；不把共享输入门禁所有 lease 一次清掉，不把 scene unload 当正式故事完成。

## Risks / Trade-offs

- [Q1 动画 change 仍在进行且共享相同文件] → 实施前重读当前完成事件和动画逻辑，合并最小改动，保留用户本地修改；本 change 不替对方补验收。
- [暂停新 lease 自动取消信件查看，或 Q1 特写分支先处理点击] → 明确暂停状态与消费顺序；以信件／信箱／告示牌／入口便条手动覆盖。
- [timeScale 为零但输入或 LateUpdate 仍执行] → 同时使用控制 lease、菜单遮罩和受影响消费者的暂停分支；不能只依赖缩放时间。
- [全局时间／声音暂停泄漏至 PostOffice 或退出 Play] → 在 resume、加载、失败、禁用和销毁路径统一释放资源，保存原值，幂等清理。
- [重载街区造成新局开启两次] → 让既有 standalone 初始化独占开新局；demo 控制者只取消旧等待和请求重载。
- [Editor 演示与 Player 场景列表不同] → 本次按 Editor 手动演示验收，Player 构建／支持需要后续明确需求。
- [只隐藏卡片仍允许 2／3 查看] → 这是本次明确范围；不自行扩大为禁用任务和查看内容。
- [正式章节与展示跳转不一致] → 显式 demoEnabled、关闭后的手动回归；对照 proposal 所引用文档记录例外，不更改正式主线出口。

## Migration Plan

1. 实施时核对拟改脚本、场景和本地化文件当前内容及可编辑状态；只修改已确认可写入的目标，场景改动遵守项目 Unity 场景制作方式。
2. 接入控制者、Hub 策略与检查暂停兼容，保存 Canvas 和完整引用，启用街区 demo 配置。
3. 交付下列 tasks 中的 Editor 手动步骤和文件清单，由用户在当前版本 Editor 中运行并审核。
4. 回退展示行为时关闭 demo 配置并重新运行：恢复三卡、既有 ESC、无自动邮局跳转；保留场景中可编辑的隐藏菜单，不改正式状态契约。
