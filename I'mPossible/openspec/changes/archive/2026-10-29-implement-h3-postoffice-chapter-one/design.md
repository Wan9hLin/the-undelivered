# Design

## Context

动机和故事范围见 [proposal.md](proposal.md)。本次新增规格为 [postoffice-chapter-one-flow](specs/postoffice-chapter-one-flow/spec.md)，S01 只修订 [终点与重开契约](specs/postoffice-s1-opening/spec.md)。

项目版本是 Unity 6000.3.23f1。现有 `S1OpeningController` 在 Awake 绑定 H1 的控制门／呈现／状态桥，保留自己的实体信件逻辑；`OpeningCompleted` 来自最终自动段，`FinishOpening` 当前直接显示结束页。H1 已有 `SharedGameSession`、`PlayerControlGate`、`SharedSequencePresenter`、`InteractionZone` 和 JSON／TMP 文本。SharedSequencePresenter 公开 Elapsed 和 BeforeReveal，但原字幕是均匀分配行，不能直接表示 V04 的道具特写窗口。Kx 的站立 Player 公开重置姿态／抑制输入入口；其移动算法、正式街区及检查／对白／会话／截图消费者保持原实现。

只在 PostOffice 内串办公室段落；东三街和公寓是视频槽。现成美术包含 Office_Chair、Staff_Door、Wall_Clock 和 Arched_Window，但使用前需确认场景实例与锚点，不能凭 prefab 名称判断现有布置或碰撞已正确。

## Goals / Non-Goals

**Goals:**

- 单一阶段所有者负责推进和取消，单一坐／站模式所有者负责相机与光标；门／椅子竞争只能结算一次。
- 桌面动作共用现有实现，阶段数据与 S01 教程进度分离；S04 时间轴不依赖当前操作数量。
- 物件替换、镜头锚点和时长通过序列化数据调整，缺正式素材时仍能完整走两条路线。
- 每项实施任务可按指定 GameDesign 段落在 Editor 中核对，并在无法由代理完成场景操作时给出完整挂载步骤。

**Non-Goals:**

- 重写 Kx 库、接入街区任务、增加另一个对话／本地化系统或改变正式街区。
- 正式 VideoPlayer／音轨／Sound Design／KO 全量交付、S05 以后流程、持久化检查点或 Player 构建。
- 对办公室美术做整体重摆；仅处理保证门／椅子可达、周边事件可见与原桌面可操作所需的布置。

## Decisions

### 1. 连续入口是可配置消费方，S01 保持自己的进度判定

新增 Henry 的 `PostOfficeChapterOneController`，监听真实 OpeningCompleted。在场景上配置连续模式，在 S01 显示结束页前决定是否使用连续出口。保留默认独立 S01 模式供已有回归与示例使用；PostOffice 正式入口配置连续模式，开发跳段只在 Editor／Development 配置提供。

控制器在 S01 起局之前完成绑定／模式配置，或通过场景序列化配置保证顺序；不能等结束页闪现后再隐藏。正常接续只调用 EnterSegment，显式重开继续走现有 S01 NewGame → S1SharedBridge → BeginNewRun。段落切换不能再 BeginNewRun，桥接不能由重复订阅产生两次完成。

推进按状态与 Generation 校验；BeforeReveal 只准备场景，不开始下一次播放，正常完成再进入下一阶段。取消和 OnDisable 只清理本消费者资源。不要靠关闭整个 S1OpeningController 来夺取输入，其 OnDisable 会取消现有演出和运动；应增加明确的桌面控制交接或暂停入口。

备选：直接把所有新章节加到 S1OpeningController 的原协程中。舍弃，因为教程／追加计时与后续星期时间轴会耦合，独立 S01 更难回归。

```mermaid
flowchart TD
  S1[S01 完成] --> E[S02.1 傍晚自动工作 10秒]
  E --> R[平滑回正约1秒，锁住转头]
  R --> H[默认停留0.8秒，保持镜头与黑框]
  H --> V2[V02 25秒]
  V2 --> C[S02.3 预摆信件，初始坐姿等待15秒]
  C -->|进入门前约2米| V3[V03 20秒]
  C -->|起身后瞄准椅子或桌心左键| ST[S02.4b 自动工作15秒和消息]
  C -->|15秒仍未起身| ST
  V3 --> V4[V04 55秒]
  ST --> V4
  V4 --> W[S04.1 Monday入场；五天窗口35秒；留言至38秒]
  W --> V5[V05 30秒]
  V5 --> F[S04.3 最后盖章3秒]
  F --> X[黑屏1秒；第一章完成出口]
```

### 2. 抽出必要的桌面动作接口，分别配置阶段邮件状态

增设 Henry 的办公室共用桌面层，路径建议 `Assets/Scripts/PostOffice/Common/`。从 S01 必要代码中提取或暴露“呈现信件、检查／归位、待盖反馈、触纸换材质、盖章、落篮、取消与恢复”的接口，使 S01 和 H3 消费同一动作代码。选择最小可行抽取，不复制完整 S1OpeningController，不顺便重构 Kx 的检查实现。

S1RunState 仍负责现有五封、三封／20 秒与一次提交；H3 有自己的邮件排列、当前状态与消费记录，不写 S01 完成数。检查记忆仍按作者 ID 保存本局已读事实，不因为转入新阶段强制玩家重读同一内容。S04按2026-10-28修订仅保留L02／L03／L05／L08，按ID排除L01后仍使用完整作者索引，随机不放回，用完即等待剩余时间；这一临时素材复用发生在另一个故事时段，S01 内的无重复约束不变。所有类别读取作者数据，不能把某张固定 CLOSE 材质临时指定为 HOLD。素材绑定跟随原 ID，保持 Visual 子模型与 Lx／LxS，使用实例材质，避免修改共享美术资产。

自动段使用同一个盖章／落篮接口和独立演出配置；S02.1 总约 10 秒，留下段总约 15 秒，每个正在处理的视觉信都有正确章／篮。最后盖章是另一个配置，只自动落印一次，不接篮子或下一封。

2026-10-26 的预摆采用共用桌面的 PrepareAutomaticDesk：只建立匹配留下配置的自动信批次，保持 End／不可操作模式，不启动协程、计时、盖章、声音或计数。V02 的 BeforeReveal 在遮挡下调用；开发快进到 Choice 也在原遮挡收起前补一次幂等准备。Choice 允许存在这种已准备的自动批次，仍允许 WASD、门口与准星／左键工作区判定，不能被原 HasExternalDeskSession 条件误拦。BeginAutomaticDesk 识别同一配置、同一运行代次的已准备批次并直接启动，不取消、重摆、重建视觉或重置材质；Follow／取消／禁用／Restart 清理未启动批次，不发出工作完成／工作取消事件。

2026-10-09 教程修复：共用桌面的分信操作提示统一由 `ShowSortingTutorialPrompts` 判定，只在原 S01 教程阶段、无 H3 外部桌面会话且完成数小于 3 时显示。短时拿信／翻面／未检查／选章／已落印／拖篮操作建议通过受此条件约束的提示入口；检查模式的持续提示也使用同一条件，H3 外部会话不再绕过它。错误反馈继续调用独立 `ShowStatus`，保留错章／错框原英文和反馈动画；S04 正确落印后清掉已纠正的旧错误文字。准备 H3 桌面时沿用现有文本清理，防止旧教程跨段残留；星期、留言、手机和 `Keep sorting the new letters.` 不走教程入口。

备选：反复 Restart S1 或另写自动章颜色替换。舍弃，因为会重置本局状态／重播教程，或丢失已交付贴图与落篮表现。

### 3. 坐／站模式适配负责相机与光标，选择使用直接物件交互

新增 Henry 的 `PostOfficePlayerModeAdapter`，只有当前模式更新相机。S01／S02 自动工作／S04 使用原坐姿鼠标方式与约 ±90°／±40°；V02 返回时仍是朝门的姿态，进入选择后首次 WASD 移动输入允许起身并切至站姿，站姿使用 Kx 已有 Player 公开接口，原脚本不改。点击椅子后切回座位锚点，锁定留下；座位、门视角和站立落脚点在遮挡下设置，碰撞体不会放进桌子或椅子内部。

站立锁光标并用中心射线，坐姿保留自由指针／右键环顾；控制门先过滤被演出占用或本帧已消费的输入。H1 的站立适配入口同时抑制走路和环顾，因此“坐着只能环顾”交给 Henry 的坐姿消费方，不能假设它已支持独立通道。H3 相机只用一个 AudioListener，当前不播放声音。

门根挂约 2 米的 trigger 与 InteractionZone，playerRoot 指实际玩家，triggerId=`TRG_S02_DOOR`。2026-10-26 的坐回目标采用独立 `S02 Return Work Area` BoxCollider，覆盖整张椅子及主桌中央约60%宽度，保留原chairCollider引用；区域为Trigger、Ignore Raycast层，只在Choice启用，不更改原椅子／桌子实体或Walk Collisions。相机中心射线直接查询该区域，距离仍用原chairMetres（约3米），并用忽略Trigger的世界射线拒绝位于区域前面的实物遮挡。提示和点击复用同一判定，英文为`Click to sit down and return to work.`；原E坐回取消。门和点击都请求同一个TryCommitBranch，要求Choice且未选，先锁分支再关目标并写FLAG_S02_FOLLOWED，不新增选择UI。

左键须在有效目标上按下和松开才提交一次；转开、超距、遮挡、暂停、输入接管、阶段退出或Restart清理旧按压。站姿第一次用左键重新锁住自由光标只恢复控制，不同时坐回；不修改Kx Player源码。既有初始坐姿15秒自动Stay与预摆信复用保持不变。

遮挡查询排除真实玩家自己的CharacterController及其子Collider；低头查看椅腿时视线可能先经过自身胶囊，这不应算作外部遮挡。使用可复用命中缓冲，满缓冲时回退完整查询，墙体／其他实体在工作区边界之前的命中仍阻止坐回。

初始重叠检测：门区布局必须不包含座位／返回姿态；仅开启选择段后才接受真实玩家进入。非玩家 Collider、旧 generation、重复启用及正在持信时的输入不得提交分支。选择结束后起身入口失效。

2026-10-26 Henry 明确覆盖旧无限坐姿等待：PostOfficeS02Choice 进入有效 Choice 后以可配置 seatedAutoStaySeconds（默认 15 秒）累计初始坐姿可操作时间，暂停或输入接管不累计。首次观察到起身即永久取消本次计时；起身与阈值同帧时先尊重已经成立的站姿。只有仍坐着、当前票据有效且输入允许时才经原 TryCommitBranch 提交 Stay，沿用原子互斥锁、坐回工作姿态和原 15 秒工作／消息；不加可见倒计时。重开／取消／禁用清空计时，站姿选择继续无限等待。

备选：椅子 trigger 自动坐下或两个独立 bool 协程。舍弃，因为路过即选、以及同帧竞争会偏离明确物件行为和互斥要求。

### 4. 占位呈现继续用 H1，H3 单独配置绝对时间字幕轨

V02–V05 配为 SharedSequenceDefinition，H3 增加数据驱动的定时 caption track，包含 key、开始／结束秒数和显示层。监听现有呈现 elapsed／完成／取消，绑定自己专用的字幕／道具 TMP；不与 SharedSequencePresenter 原均分字幕写入同一文本对象，不修改 Kx SubtitlePresenter。序列运行、延迟清理和语言变化使用同一 generation，刷新文字不重播。

| 槽 | 当前时长／接缝 | 字幕与返回准备 |
| --- | --- | --- |
| V02 | 25 秒；同地点返回不额外淡出 | DLG_S02_01–10 按镜头表分组，6–12 秒 OST_S02_ENVELOPE；遮挡下打开门并设 DoorView 出口锚点 |
| V03 | 20 秒；包含地点切换淡出 | 不配对白；结束只通知合流，不再让办公室闪现一次 |
| V04 | 55 秒，最后 53–55 秒淡出 | DLG_S03_01–15；17–19.5秒信封，50–55秒便条；BeforeReveal 准备周一桌面与纸鹤 |
| V05 | 30 秒，出口为直接切回桌面 | DLG_S04_01–11；12–15 秒的三个视线运动只记录为视频制作节拍；BeforeReveal 准备 FinalStampView 与未盖章信，结束才落印 |

字幕来源固定于 `06_dialogue_and_text`，涉及已指出误译的道具采用主 GameDesign 明文，其他对白按 ID 搬运并核对已存在的原稿；只做翻译，不改台词次序或补对白。V02 的 DLG_S02_07 保持独立 ID 供未来 V09。NA 留言按数据展示约 8 秒，不把 H1 默认行后 1.5 秒额外加到已批准的 38 秒后；VD 字幕遵循镜头绝对时间，不用普通自动对白间隔估算视频时长。

为每个办公室返回显式配置 exitCameraPose；仅在 BeforeReveal 设置 transform 会被 H1 完成时的旧姿态恢复覆盖，不能依赖这一偶然顺序。必要的段间 fade 由 H3 的遮挡层拥有，达到完全遮挡后才回收旧交互。播放完成时释放自身 lease／HUD 隐藏，消费本帧输入，下一演出占用仍存在时不能解锁。H3 UI 不复制 H1 sample HUD 或进度条。

备选：均分所有台词、把蓝屋道具加入普通对白队列。舍弃，因为会挤占 现行17–19.5／50–55秒特写并失去素材交接时间。

### 5. 星期调度用一条阶段时钟，观察只写统计

新增 H3 周事件数据与消费方，以进入 S04 时的 elapsed 为唯一时间轴；每个事件有开始、结束、目标锚点和已执行状态。窗口处理基于前一时刻／当前时刻跨越，而不要求某帧恰好等于起点，长帧跨过整个窗口要结算已发生，但不迟到补演。检查输入不暂停时钟。

| 时间（S04 起点） | 内容 | 看见统计 |
| --- | --- | --- |
| 0–7 | 周一；手动分信 | 不增加 MON flag |
| 7–14 | 周二；7–11 两名背景同事交谈 | FLAG_S04_SAW_TUE |
| 14–21 | 周三；窗外雨 | FLAG_S04_SAW_WED |
| 21–28 | 周四；22.4–25.4 空走廊中的笑声预留窗口（亮场后，仍3秒） | FLAG_S04_SAW_THU，只统计转向空走廊 |
| 28–35 | 周五；28–33 员工离场；28–30 手机震动 | FLAG_S04_SAW_FRI，可观察当时有效的员工／手机目标 |
| 30–38 | 来信通知与可忽略点阅窗口；跨日结束后没有常驻星期 | 点击才看原S04全文，38秒仍结束逻辑窗口并按原定义写FLAG_S04_HEARD_VOICEMAIL |

各可见目标需无遮挡且中心约 ±30°连续超过 2 秒，退出角度／遮挡／时间窗口重置本次累计；统计只置 true，不追加剧情条件。背景锚点应在后侧、玩家保持现有坐姿限位仍能主动转向观察的范围（例如后左／后右斜侧），不是强行把相机转到正后方。手机出现后不争抢相机，不改变目标 UI。

字幕分层：跨日中央星期、原分信状态、底部来信通知和点击后的阅读卡分开。原weekdayText在S04工作画面保持为空；原voicemailText及注视phonePanel不再显示正文或界面，改由独立S04手机组件在点击后呈现。错误反馈沿用原独立短暂层。点击、关闭和忽略均不触碰周计时。HEARD 表格释义有冲突，本次继续作为留言逻辑窗口完成值，不能视为实际点开或听到音轨，也不控制章节出口。

38 秒请求下一段，立刻阻止新检查／选章／拖拽；遮挡渐入时当前完整提交只能结算一次，完全遮挡后未提交动作归位并取消，不伪造入篮，不无限等玩家 E 放下。该时间驱动回收仅作用于新 S04，不改变 S01 追加段到时等待安全结束的既有规则。

备选：分够信才结束星期、盯手机才播放、用五个长协程互相启动。舍弃，因为玩家可以把事件停住／重播，且重开后旧协程容易继续写状态。

### 6. 新资产留稳定交互根，当前没有声音仍保留素材入口

场景新增 `H3 Chapter Flow` 根：服务引用、阶段配置、消息／caption／遮挡界面。门、椅子、手机、背景同事及雨各保留稳定根与 Visual 子对象；优先绑定已摆好的美术实例。手机可用扁 cube／plane，同事用两个 capsule／简单身体块，雨优先验证现有 FX_Rain 的 URP 兼容性，否则简单粒子占位。背景同事不承担互动对白，不采用 Emilia 的人物外观，不显示 Bodhi 的脸、背或影子。

现有桌面锚点／信、章、篮的交互根不整体挪动，补碰撞和可达走路区域时核对摆放。光照用本办公室的早／晚配置，不引入新后处理或改全项目 RenderSettings 资产。纸鹤继续用同一个对象，S02／S04 不删、重建或恢复到落信位置。

音频复用现有Shared路由与S1AudioFeedback：已交付房间声、玩家脚步和分信交互声按阶段控制，V01／V02暂停邮局音源；正式V00／V01保留片源音轨，故事板不补未交付VO或临时音乐。周四只有 3 秒逻辑事件，不能添“Emilia is laughing”提示来补缺声音；周五仅在点击手机后用既有正文显示故事，忽略时不自动泄露全文。V04／V07 制作清单包含同机位、夜光、桌椅、盘／杯／酱、夹克、袜子和包位置，本次仅记录，不建公寓 scene。正式影片和声音不能用 H3 占位验收结果代替。

备选：用第三方新角色／雨／视频 Package、生成临时声音。舍弃，因为现有资源足够验证流程，且 Henry 要求声音之后再接。

### 7. 实施交付记录与保护范围

每完成一个可玩功能，在实现说明中记录对应 S02.1／S02.3／S03／S04.1 等段落、修改路径、实际挂载、可观察成功条件与未验证项。不能操作 Editor 的步骤必须交付实际 GameObject 名、脚本名、必填引用、Collider／Trigger 参数和运行方法；不只写“在 Unity 接一下”。可提供只创建 H3 新资源的 Editor 菜单；修改已有 scene／资产前仍检查 checkout，不强行保存未授权文件。

H3 输入与剧情只调用 Kx 公开库，不修改 `CompactDistrictTestPlayer`、正式 CompactDistrict scene、Kx Shared/Session、Shared/Interaction 的已有检查源文件、Shared/Dialogue 的已有播放器／字幕源文件、MemoryCaptureService 及 Q1 业务。EN／ZH JSON 只追加本 change 的故事 key；先确认已有值，不能覆写 Kx 内容。

手动验证覆盖两条完整路线、长期不选、五天注视／错过／离屏留言、持信到时、同日用完四封、重开和独立 S01 回归。没有本次明确授权，不运行 Unity 编译、自动测试或构建；是否实际通过按用户／代理的具体证据分别写入 tasks，不把写好脚本当作场景验收。DevPlan 在 apply 收尾时按实际完成与未验证项更新，保留 Kx 的最新自由排序安排与其他人的状态。

### 2026-10-26 只从信件启动手动入篮

S1OpeningController.Activate 在清理闲置提示或修改状态前忽略 Basket 目标，删除原先直接调用 Place 的分支。已盖章 Letter 继续通过 TryDropDeskLetter → PlaceLetterIntoBasket → FlyLetterIntoBasket 完成位移、接触声音和落篮，之后才调用 Place 提交。保留 PlacingLetter 输入门禁，连点不重复启动或提前消费；Restart／取消仍走原归位清理。篮子 Collider、S1WorldTarget、类别和 FindDeskBasket 均保留，自动工作与动画目标查询不变；不修改场景、美术摆放、教程、S02 或 Kx 逻辑。

本次 postoffice-s1-opening 增量同时修改“盖章后单击信件自动飞入匹配篮”与“已交付分信声音与物理动作同步”：保留完整已验收场景，明确正确／错误篮点击均无动作、无入篮声，消除旧直接篮点击约定。原八封／E／拖拽／静音等旧章节按原交付日期理解，现行五封与鼠标流程沿用已归档体验主规格。

### 2026-10-26 S02 自动工作结束后回正进入 V02

仅在 PostOfficeS02Controller 的初始 AutomaticWork 完成原时长与实际自动动作后，执行 ReturnToVideoView；Stay工作不执行。新增可配置 eveningCameraReturnSeconds，默认1秒，使用当前相机位置／旋转到 chapter.seatPose 的 SmoothStep 与 Quaternion.Slerp，不瞬移或套回旧转头角度。每次通过既有 SetDeskViewPose 同步环顾基准，归零yaw／pitch；不改S01共用脚本或坐站适配。

回正开始获取专有Look lease，原workLease继续锁Move／Interact；手持右键或继续拖动也不能抢写相机。暂停或其他Look接管时不累计回正时间。按2026-10-29修订，回正完成仍保留lease，先在目标姿态停留默认0.8秒，随后沿原TryCompletePhase进入V02；Enter释放本消费者lease并在同一调用中让视频呈现接管，不留可操作帧。StopOwnedWork统一处理取消／禁用／重开释放，旧票据不完成新局。V02原座位入口、朝门出口、声音暂停及预摆保持，Choice仍恢复原环顾／起身及15秒规则。无需场景保存或新GameObject。

### 2026-10-26 S02 可忽略手机阅读（S04后续呈现见下方本日修订）

新增独立PostOfficeS02PhoneMessage消费方，复用当前S04的Nokia网格／材质外观，创建S02专用模型实例与点击Collider，不让S04控制器和S02同时写同一个Transform。模型在Stay开始就位，使用现有Stay工作时钟在第5秒通知；初始不可点击，通知后轻微震动，按2026-10-27修订在点开拿起时立即停止，未点开则持续到阶段结束。底部只提示固定英文New message from Emilia.，不泄露正文；现有OST_S02_MSG内容及旧通知本地化key保留，通知层使用S01信教程字体。

使用已有S02消息面板作为居中阅读卡，新增外部点击区和右上角X；手机约0.3秒移到相机中心前，UI不要求贴合真实屏幕。关闭后约0.25秒回桌，停止震动、当前Stay内不可再开，打开同次鼠标按压须释放后才能关闭。无E或关闭教程。仅阅读时持有独立Look／自由光标lease；S02工作继续锁Move／普通桌面Interact，公开只排除本workLease的手机输入许可，其他接管仍被尊重。不得暂停Time.timeScale、工作协程或叙事时钟。

状态为Hidden／Waiting／Notifying／Lifting／Reading／Returning／Closed，按阶段票据隔离；V04接管、Follow、取消、禁用、Restart直接回收自身UI、模型姿态与lease，旧鼠标／旧动作不处理新局。读取时钟只使用S02Controller.PhaseElapsed，原约15秒出口不等待阅读结束。通知和阅读分别刷新本地化，不改原文字；原S04实例及其震动／注视语音UI均保持。Editor配置复用旧面板、保留原场景物件摆放，只新增独立手机与必要UI／引用，校准点击盒且不增加实体行走碰撞。声音不添加。

### 2026-10-27 通知停震、字体与傍晚咖啡杯

手机的震动条件收窄到 `Notifying` 状态，点开进入 `Lifting` 即停止；`Reading`、`Returning`、`Closed` 不叠加抖动，不等待关闭才停震。通知固定英文 `New message from Emilia.`，继续由原独立通知层显示，点开即收起；使用与S01的 `Temporary Status` 相同的 `TMP_Settings.defaultFontAsset`，Editor配置和Awake均一致，保留当前通知布局／字号及消息正文的字体和本地化。

S02Controller在 `S02Evening` 盖住桌面后通过 `opening.coffeeCup` 记录该实例原显隐并隐藏；V02／Choice／Stay期间不重新显示。`PrepareWeekEnvironment` 在V04遮挡下恢复记录的显隐，不改S04原手机和其他道具。取消／禁用释放本次显隐覆盖，Restart先执行取消再走S01的NewGame，原V00隐藏、V01后出现咖啡杯的规则保持。没有新增对象、材质、资源或Perforce Add。

### 2026-10-27 S04 同事演出与跨日视觉

PostOfficeAmbientWorkers为S04周一／三／四开放现有坐姿循环，并增加仅供S04消费方切换显隐的接口。新增PostOfficeWeekCoworkers复用原Colleague A／B稳定根，停用胶囊Visual，在其下配置同款角色独立站姿Visual和原生Legacy骨骼曲线，原两位坐姿工作实例／工作clip不改。站姿角色交谈时有不同节奏的手势／点头，离场时按沿路距离采样步态；根位置仅由可编辑路线推进，不使用根运动。周一显示坐姿、周二7–11秒交谈后在剩余窗口离开，周三／四显示原坐姿工作实例，独立站姿隐藏；周五新日期后重新就位并于28–33秒离场。记录与释放仅属于当前有效周票据。

路线使用当前通道上的可编辑锚点，从靠近后门的交谈点经门口再转到墙后；以角色半径检查完整路线并留出两人间距。门在到达前平滑打开，角色越过门框并在遮挡处隐藏，不穿闭门；周二门在周三黑幕下复位，周五离场后关闭，退出／重开恢复原门状态。不给NPC新增阻挡玩家的实体碰撞，也不改家具或玩家Walk Collisions。

新增PostOfficeWeekDayTransition消费同一elapsed：按Henry本日后续修订，每个7／14／21／28秒边界前约0.6秒淡黑，边界处约0.6秒黑底，随后约0.8秒渐亮，共约2秒，中心显示下一天的既有本地化星期文字。脚本默认值与正式PostOffice序列化参数同步。PostOfficeWeekController.RefreshPresentation在S04清空原weekdayText，包含首次周一及语言刷新；转场退出不再恢复旧星期组件状态，中央dayLabel随遮罩收起。四次遮挡独立于片尾exitCover，原总时长38秒不延长，不修改Time.timeScale；按2026-10-28修订仅在黑底内平滑回正，渐亮前完成，亮场不继续覆盖玩家视角。遮挡期间持有自己的控制lease以屏蔽新点击／环顾，在黑底内依下述每日重置规则取消旧桌面并建立新四封；退出时消费旧输入并释放lease。遮挡期间不累计观察统计，长帧跨窗口不补播旧转场，暂停／取消／禁用／Restart均可清理。

本项明确补充原同地点不淡出的约定；它表达跨日时间跳跃，而非地点改变。声音仍留给后续素材；不自动追着玩家镜头演出，不把本批验证替代原八项全章验收。

### 2026-10-27 S04 周五点阅手机

新增PostOfficeS04PhoneMessage独立消费原S04手机，不改PostOfficeS02PhoneMessage及其场景实例。沿用S02的0.3秒拿起／0.25秒放回、0.48米镜头前位置、覆盖消息卡、X与外部关闭区及同次按压保护；Editor工具从现有S02 UI复制独立界面，正文绑定原DLG_S04_VM，通知使用S01教程字体和固定英文New message from Emilia.。原S04手机摆放不变，只补贴合模型的Trigger点击区。点击查询排除本座位椅子代理、保留其他实物遮挡，不改Walk Collisions。

WeekController继续拥有唯一elapsed及逻辑窗口，在30秒调用消息到达；28–30秒震动和原事件顺序不变。正式场景的手机姿态由新组件单独写入，Week不再逐帧写手机变换；原自动底部正文与注视UI停用。新增最小只读桌面就绪接口，以Desk状态和现有输入许可保证不能在拿信／落印／送篮时同时拿手机。阅读持有自己的Look＋Interact控制lease与自由光标，既保护桌面又不暂停周时钟；关闭及释放时消费旧输入。

状态按当前周票据隔离。30秒前Waiting，消息到达后Notifying，点击后Lifting／Reading，关闭Returning／Closed。未点击不显示正文，关闭后不重开；阅读和通知随原exitCover渐隐，V05接管前以及取消／禁用／Restart清理自身UI、姿态与lease，暂停不推进动作。原统计HEARD继续表示38秒逻辑窗口结束，周边观察独立记录；不把点开或关闭作为剧情条件。Scene、四份规划及交接说明同步，S02代码／既有界面、NPC路线、跨日2秒参数及Kx源码保持。

### 2026-10-27 Monday 入场黑底与渐亮

PostOfficeWeekDayTransition增加周一0秒入口窗口，直接使用blackHoldSeconds（当前0.6秒）和revealSeconds（当前0.8秒），起始不再额外淡黑，因为承接V04已有黑底。PostOfficeWeekController在进入S04并准备好桌面／同事后同步调用BeginWeek：先清理旧转场，再立即ApplyTime(0)，在完成事件返回及首个渲染帧前就显示Monday黑底并取得输入lease。V04的现有桥接遮罩持续到S04交接，复用现有同步回调，不改Shared呈现源或新增遮罩对象，避免先露桌面再闪黑。

日常Update继续用同一周elapsed刷新，约0.6秒后平滑渐亮、约1.4秒后收起文字并释放输入；周一仍在7秒切到周二，约38秒出口不延长。正常V04最后一段、实际开发跳过和合法阶段预览都走相同入口。取消／禁用／Restart沿现有Clear清理，原四次约2秒转场、相机与手机行为保持。该入口是对旧“周一没有日期卡”的补齐，不新增场景或资源引用。

## Risks / Trade-offs

- [提取桌面动作导致 S01 回归] → 保留原 S1RunState 判定和独立模式；抽取最小行为，逐项复查五封材质／可选翻面／错章及点篮无效／8:43／自动段。
- [坐／站控制同时写相机，光标卡住] → 明确当前模式和控制所有者；所有恢复基于当前阶段，不无条件启用旧控制器。
- [门区起始重叠／同帧重复回调] → 只在 Choice 接受指定玩家；TryCommitBranch 原子锁定并关闭两路输入。
- [周事件超过一帧或重开时继续执行] → 单时钟窗口交叉检测、执行记录与 Generation 保护；取消只释放自身资源。
- [过渡到时信件正在操作] → 新 S04 遮挡下收尾，未入篮不算完成；不改 S01 的既有等待边界。
- [静音时周四不可感知] → 列为素材限制，只验收空走廊和事件调度，不增加未设计 UI。
- [旧信跨故事阶段再次作为模板] → 明确S04每天仅复用L02／L03／L05／L08；同一天不重复，跨日按已批准重置，原信内容和类别不改，正式新信由团队提供。
- [HEARD 统计释义不一致] → 暂按逻辑播放完成，注明非音轨验收；观察独立记录，二者均不改变主流程。
- [本地场景不是队友最新版本] → 不自动 sync／覆盖；复用本地公开接口，保留 Kx 源文件与 scene，H3 不等待其反馈。

### 2026-10-28 Editor Play 直接从 S04 启动

在现有Chapter控制器增加仅由 `UNITY_EDITOR` 编译的 `editorPlayStart` 枚举，默认 `FromBeginning`，可选 `S04`。控制器现有-200执行顺序在Awake向原Opening声明本次开发起点；Opening保持同一NewGame初始化和新局桥接，但本次Awake不启动V00，直接准备可交接的安静桌面。该准备不调用TutorialCompleted／OpeningCompleted，不消费S01邮件或填写虚构分支；仅设置外部桌面所需的内部就绪状态，原纸鹤使用记录的桌边姿态，咖啡杯和12:03状态对齐正常S04前置。

所有场景Awake／订阅完成后，Chapter在Start进入原S04Week，复用ChapterVideo的PrepareWeekDesk、S02的PrepareWeekEnvironment及周控制器的Monday同步遮罩。当前四封S04队列、NPC／灯光／体积雾和手机生命周期由原消费者初始化；不复制周循环、跳播前置视频或修改共享状态库。消费者的同票据保护防止后续Start重复重置时钟。正常入口完全沿原NewGame／V00；显式Restart继续调用公开NewGame并从V00启动，仅下次进入Play才重新读取开发选项。缺少连续模式或必要S04消费者时保留正常入口并给出Editor警告，不进入半初始化的周阶段。

代码和Inspector字段均限Editor；正式Player无此选择／启动路径。无需新增组件或改场景摆放。使用现有文档说明配置位置及两种起点，专项Play核对重复进入、Monday首帧、桌面操作／周事件、V05、切回V00及显式Restart，按实际证据回写DevPlan，不替代原八项整章验收。

### 2026-10-28 黑幕内回正与排除蓝房子信

PostOfficeWeekDayTransition继续消费同一周时钟及原0.6／0.6／0.8秒参数，仅在黑底阶段采样当前相机到chapter.seatPose.position及S01记录开场旋转的平滑姿态，渐亮前完成；通过原SetDeskViewPose同步yaw／pitch及环顾基准。显式持有的原控制lease覆盖整个转场，亮后不继续追踪或覆盖玩家视角。首次Monday也保证原座位姿态；长帧或预览跨过整个窗口时在下一亮场前补足目标姿态并消费旧输入，取消／Restart清理采样状态，不在清理旧转场时写新局相机。

上一批Opening增加的信件保留接口仍保留供原调用使用，不改全局SetDeskViewPose的其他调用行为。本批S04先依每日规则取消旧桌面，再调用原回正；因此跨日不再保持检查／落印／送篮状态，旧动作不会继续操作新一天队列。旧批次“持信随镜头”验证仅为历史记录。

CreateWeek仅筛掉definitions中id为S1-L01的原始索引，再对其余四个索引洗牌；保持完整作者数组和GetAuthoredIndexAt映射，避免重新编号导致L2／L3／L5／L8材质错配。每天内部为有限四封，下一天按下述接口重新建组。CreateAutomatic／S1PrototypeContent／S1RunState及场景模型不改。追加既有Editor测试覆盖有限四封、无重复、ID／内容／类别保持及S01／自动段仍可用L01；专项Play检查多方向回正、持信动作、自然周出口、Restart和直接S04，按真实结果回写DevPlan。

## 2026-10-28 每日信件重置与状态文字修订

PostOfficeWeekController记录当前已准备邮件的日期；Monday沿用V04遮挡下或Editor直达已准备的第一组，不重复初始化。PostOfficeWeekDayTransition在新日期全黑后、回正开始前，调用周控制器一次性重建桌面；重复采样、暂停或转场组件重新启用不多次洗牌。长帧跳过转场时，在下一次露出桌面前补齐当前日期的重置，不补跑中间日期，也不重置周时钟。

由ChapterVideo保有的weekDeck创建下一工作日队列并更新引用；PostOfficeMailDeck复用原作者副本与本局ReadMemory，重新Fisher–Yates洗牌，若完整顺序相同则交换前两项。新实例的计数、打开、选章、落印状态均从零开始，旧队列不变。BeginManualDesk沿既有CancelDeskSession清理拿信／翻面／回桌／章动画／入篮协程，恢复作者模型的桌面位置、旋转和未盖章贴图后重新排列四封；取消不记作完成，原版本号拒绝旧回调，旧鼠标按压被消费。历史背面记录保留，但新实例仍要求打开当前信。

移除WeekController中为旧语音正文调用的MoveStatusAboveVoicemail及其位置恢复代码；不改S01的Temporary Status RectTransform、文字、字体和其他界面。跨日关闭检查不额外播放放下音，原相机回正、NPC、手机、故事标记、S01五封及自动演出保持。新增状态测试与专项Play验证，说明和DevPlan按实际结果更新。

## Migration Plan

1. 盘点当前 S01、H1 与本地 PostOffice 锚点，记录受保护文件和需要修改的 Henry 文件。
2. 新增阶段／数据／字幕轨，接最小 S01 出口与桌面接口，配置 PostOffice 连续入口；独立模式维持原行为。
3. 绑定门／椅／手机／周边模型、姿态和碰撞，加入 V02–V05 配置与 EN／ZH key；提供手工操作清单。
4. 用户在 Editor 按 tasks 的观察结果分别验收，实施说明和 DevPlan 如实记录；正式素材待后续 change。
5. 需要退回独立 S01 时先关闭连续入口配置，停掉 H3 消费方并清其占用；不要删除或替换作者信、美术或 Kx 文件。Perforce 提交、revert 等由用户审核决定。

## Open Questions

- 正式手机、背景同事和雨素材的最终外观，以及办公室视频首末帧美术：当前简单占位与锚点足够实现，不改变流程契约。
- 正式片源、VO／Sound Design、最终 EN／ZH／KO 稿和配音字幕时间：本次使用正式V00／V01、V02～V05故事板、已交付邮局声音及既有故事ID；缺失正式素材不阻断H3逻辑交付，制作级验收另列。

## 2026-10-28 按日期呈现的雨天环境与S01开场旋转

新增PostOfficeWeekEnvironment仅由周控制器BeginWeek／ResetDeskForDay／ResetVisuals消费。进入周阶段后捕获当前SpriteRenderer的原sprite、主光颜色／强度／阴影、Flat环境颜色和两束阳光对象的activeSelf；仅day=2启用雨景，day=3及退出恢复捕获值。日期切换使用同一遮罩的全黑采样，重复同日无额外创建或累计乘算；暂停冻结，长帧预览按当前日直接就位，清理不改S02环境或故事时钟。

现有Golden背景是多Sprite导入，雨图是普通Texture2D；运行时Sprite.Create按原图源比例和原sprite纵横比居中取景，沿用原pivot；针对雨图NPOT ToNearest造成的GPU尺寸变化，使用原背景下的临时子视觉缩放到原world footprint，原SpriteRenderer仅切enabled，原Transform／导入／材质不变。运行时sprite仅在本组件拥有期间使用并在销毁时释放。雨天主光默认约原强度32%、偏蓝灰、阴影减弱，环境光偏冷且减弱；保留原室内点灯，volumeLight下两束阳光只在周三关闭。参数保存在独立组件，其他四天恢复原精确值。编辑器配置工具只挂组件和引用，不提前在Edit Mode改变画面。

PostOfficeWeekCoworkers统一定义周一／三／四为坐姿工作日，AmbientWorkers的阶段初始化调用同一判定，避免两套显隐规则冲突；复用原模型和工作clip，周二／五站姿演出与路线不改，不出现两套同事同时显示。S1OpeningController仅增加开场旋转只读接口，WeekDayTransition将目标旋转改为该值、位置仍用原seatPose.position；五天渐亮前完成回正并重设yaw／pitch，S02继续原SeatPose，避免修改共享锚点影响其接缝。

本批新建天气组件和配置工具及.meta，经授权P4 Add；保存已有PostOffice的引用，保留所有美术Transform／导入设置。专项Play包含自然周、天气恢复、NPC、26°、每日信件和原S01／S02、取消／Restart，不构建Player。
## 2026-10-28 S01自动分信上下黑边

在S1OpeningController.BuildInterface中创建Automatic Work Frame和上下两条纯黑uGUI Image，放在现有S1 Canvas的首个兄弟层以保持时间字幕／原视频覆盖层在其上；图片raycastTarget=false，不新增输入锁、EventSystem或Camera.rect／FOV变化。条宽随Canvas拉伸，最大高度为Canvas可见高度8%，屏幕尺寸变化时重算；按2026-10-29修订，S01入口直接延续V01完整黑框，连续模式末尾及S02直接保持全高；仅独立S01末尾仍约0.6秒SmoothStep收回。值为脚本常量，无新序列化字段或场景保存。

S01在PrepareAutoSortDesk的V01遮挡下先将amount／target都设为1并立即RefreshAutomaticFrame，暂将既有Frame移到同Canvas最后一个兄弟层，避免淡出的视频图片盖住黑边；StartAutoSort恢复Frame首个兄弟层并保持既有全高目标，ResetAutomaticFrame同样恢复原层级。S02初始傍晚按下述共用接口立即显示全高，不再渐入。Update在原交互早退前推进视觉，因此右键Look继续沿原条件工作，暂停时使用Time.deltaTime冻结。AutomaticSorting原末尾两秒文字淡出和完成边界保持；只在!continuousChapterExit时沿原最后约0.6秒收框并在FinishOpening清空。连续模式不收／清框，交给S02。CancelDeskSession及原重开／禁用／错误出口仍清理，直接S04不保留旧黑框，不增加等待或更改盖章／入篮／时间cue。

仅修改原脚本和现有规划／说明／DevPlan，无新增资产或Scene。专项Play检查实际三封、渐变采样、字幕和右键、原出口与S02、暂停／重开／禁用及窗口尺寸；不保存场景、不构建Player。
## 2026-10-28 S02初始自动工作沿用同款黑框

S1OpeningController提供SetAutomaticWorkFrame共用接口，按2026-10-29修订支持立即显示或立即清空，不改变控制／相机或自动动作。PostOfficeS02Controller记录是否拥有傍晚黑框；AutomaticWork中BeginAutomaticDesk成功后，仅非stay分支立即将amount／target设为1，取消第28批0.6秒入口展开。原5:47黑底停留／渐亮、约10秒工作和ReturnToVideoView约1秒运动均不改；运动完成后的默认0.8秒停留及已有占用保持。

分信完成后的回正继续保持full黑框。StartVideo先使用原SetCover(true)全屏遮挡，再清空傍晚黑框并取消旧桌面，随后在同一交接中原presenter／故事板接管；不在StopOwnedWork里无条件提前收框。取消／禁用和除V02外的新阶段通过有所有权判定的清理调用立即清空，重复安全；不让旧S02清理误擦S01新黑框。Choice／Stay不请求展开，S04不新增请求。

同步两份现有spec中的范围：S01连续模式在完成边界保留全高，S02接管生命周期并立即保持全高；独立S01仍收框。旧S01回调不控制后续S02，StartVideo原全屏遮挡优先再清理。沿用现有开单，不新增资源／Scene保存，专项Play验证跨阶段完整黑框、原Look与回正锁、清理及独立S01回归。

## 2026-10-29 S02回正后的稳定画面

在现有PostOfficeS02Controller的S02 to V02 camera transition区域追加非负参数eveningCameraSettleSeconds，默认0.8。ReturnToVideoView在原运动及最终SetDeskViewPose完成后，使用同一有效ticket、viewReturnLease和workRoutine执行可取消的逐帧停留；只在Time.timeScale大于零且没有其他Look占用时累计Time.deltaTime，与原回正暂停规则一致。停留不释放Look、Move或Interact，不收回黑框，不重新发出工作／字幕／声音事件。

停留完成才返回AutomaticWork的原TryCompletePhase，StartVideo原遮挡优先顺序保持。StopOwnedWork原取消／重开／禁用路径直接停止同一协程并释放占用，无新协程、延迟回调或场景配置；0值可退回立即接入。仅初始傍晚调用ReturnToVideoView，Stay及其他场景不执行。专项Play采样完全回正到V02接管的时差、黑框／锁、持续右键、暂停与取消／Restart／禁用，以及视频后控制恢复。

## 2026-10-29 V01淡出前预置黑框

在原PrepareAutoSortDesk完成桌面准备后追加完整黑框状态与立即刷新，并在淡出期间临时置于同Canvas视频上方；自动开始或清理时恢复原首个兄弟层，无新Canvas或GameObject。该回调由PlayVideoSlot传入现有sharedSequence的beforeReveal，正常结束、开发跳过和占位均先准备再降低遮挡；run.IsAutomaticPhase原防重复判定保持。播放正文不提前展开，进入AutoSort不新增插值或协程。按后续同日修订，连续模式末尾与S02不再收／展开，独立S01收框和默认0.8秒停留保持；无需新资源或场景保存。专项Play检查实际黑像素、原右键／清理恢复层级及S01→S02全高。

## 2026-10-29 S01自动收尾至傍晚连续黑框

连续模式只跳过原AutomaticSorting末尾的黑框收回，不跳过原两秒字幕淡出；FinishOpening仅独立模式重置黑框。共用SetAutomaticWorkFrame的可选immediate参数统一控制立即显示／隐藏：显示时amount／target同时设1并刷新，隐藏沿原Reset；省略仍保留旧目标过渡能力。S02初始工作成功后使用立即显示，原PrepareExternalDesk内部的CancelDeskSession仍保留通用清理；在同一同步调用且原傍晚全黑遮挡下重新就位全高，下一绘制帧没有0高度或渐入，不改通用取消语义。

S02启动失败清理承接黑框，正常V02全屏接管后沿原路径清理；Choice／Stay／S04不新增效果。独立S01沿原收框／终点页，其他控制、黑幕和灯光时序及0.8秒停留不变。专项Play逐帧观察12:03末尾、连续边界、5:47及回正停留的高度与实际黑像素；清理用例与独立模式分别验证，不保存场景或资源。

## 2026-10-29 整体验收与收尾方法

验收清单9.1–9.5与13.2按已批准现行规则刷新，计数仍85项，不以新增空任务或旧行为替代验收。主门／工作区两路从V00自然播放到V05／原出口，主路时钟1倍、实际站立90秒，记录真实输入和影片时长。另用有效真实S01完成后的开发入口／时钟定向覆盖周事件、每日有限四封耗尽、中途动作、重开与语言，方法与自然流程证据分开。同日耗尽可在验证脚本中固定周时钟、保持桌面动画运行以触发有限队列边界，不改正式配置。

运行中临时切换已有entryMode、语言、试玩开关或测试帧率后恢复，场景／资源不保存；Kx与Shared仅使用现有公开接口。每项通过才勾选并据实回写DevPlan，原最终盖章和临时街区试玩卡分开记录，完整VO／正式V02–V05、KO、持久化与Player构建仍为后续项。若发现实际缺陷，仅修必要Henry邮局逻辑，受控文件未开单时先按AGENTS取得checkout授权；不借收尾扩大玩法。

### 2026-10-29 周四观察窗口可达性修复

完整收尾发现周四原21–24秒与每日前1.4秒转场锁冲突，亮场只剩1.6秒，无法满足连续观察超过2秒。Henry明确批准仅将THU事件调整到22.4–25.4秒；时长仍3秒，日期仍21–28秒、整周仍38秒，不延长转场或新增提示／声音。修改S04WeekTimeline现有资源，黑幕不统计注视规则保持；以自然时钟从转场结束后观察超过2秒复核，开发固定时钟仅用于遮挡／阈值等逻辑定向测试。
