# H4：S05 V06 与 S06 交接

> **2026-11-03已归档，41/41。** [归档记录](../openspec/changes/archive/2026-11-03-implement-h4-postoffice-chapter-two-entry/tasks.md)保留取消原9.1–9.4的决定；新S05／S06主规格已同步，街区主规格和游戏逻辑保持。后续正式视频／声音等素材另起change，P4归档开单待Henry审核提交。此前41/45及“剩余9.1–9.4”文字属于本次范围撤回前记录。

## 当前配置（2026-11-13，V06 V3／已移除V07）

第30批改用`Assets/PostOffice/Video/V06_v3.mp4`，同步场景与H4V06BridgeSetup默认路径：1920×1080、30fps、451帧、约15.033秒、一条音轨，自带Henry制作的黑框。移除第29批播放器黑框／Picture框内缩放，恢复原面板等比FitInParent；不改片源／Importer、原音轨／时长推进、暂停／跳过／回退和S06交接。V05同换V3，S04房间声保持。下方第28／29批说明只保留历史，不再执行程序黑框方案。

第29批补充：V06正式播放器调用显式开启同款上下各8%纯黑框，首帧起存在，暂停时保持，结束／开发跳过／失败／取消／Restart随当前Playback释放；视频文件和Importer不变，无场景保存或额外配置参数。黑框不拦截鼠标，沿用原V06音轨及S06遮挡交接，不给V00～V04或S06添加覆盖。

原片等比完整适配框内Picture区域，左右剩余位置同为纯黑，不拉伸或裁切原片。V05同样处理以免顶边人物被黑框遮住；开发跳过按钮仍显示在覆盖层上方。

`refine-postoffice-chapter-one-experience`第28批将Video 06 Clip及H4V06BridgeSetup默认路径改为`Assets/PostOffice/Video/V06_v2.mp4`。片源为1280×720、约24.04fps、363帧、约15.10秒、一条音轨，按实际解码完整播放自身画面与声音。原V06.mp4（约14.583秒）与两版Importer保留；暂停／开发跳过／失败回退及后续S06流程保持。本轮仅直接替换视频引用，不重跑会重置无关参数的完整配置工具。

本批自然播放／实际音轨、暂停恢复、开发跳过、最终盖章→V06→S06及重开清理已定向验证；失败回退沿原实现，仅静态核对。编译0错误／0编译警告，作者摆放与原开发设置保持；未重跑整章或构建Player。证据实际Library/CodexV05V06V2_20261113/verification.md。

S06现已接通，完整配置与当前验收见 [H4SimplifiedS06.md](H4SimplifiedS06.md)。下方第13批临时出口及此前待S06黑场记录保留为历史，不能视为当前停止点。

Henry在`refine-postoffice-chapter-one-experience`第22批明确移除V07占位。V06播完直接交接S06，不再播放空房图片或等待5＋1秒；此前25＋3秒及5＋1秒的验收均保留为历史。共享ch2-p5图片文件不删除。

Henry已确认停用临时自动出街区路径。现在的主线为：

`V05 → 原最后落印／黑屏 → 完整V06 → 遮挡下直接交接S06 → 坐姿主管来访／Next对白 → 黑幕起身 → 推车开包／收齐三信 → 开门／Loading → 原Street入口`

本次是Henry对原S05接续的明确修订，不以移除占位宣称完成正式V07或公寓素材制作；不改其他视频、原片源与Importer。S06自己的渐亮、近处主管路线、两位工作同事和后续玩法保持。

### 挂载与参数

- 沿用场景已有`H4 V06 Temporary Bridge`根与`PostOfficeS05V06Bridge`脚本身份，保留既有序列化引用；这是历史技术名称，目前已执行S05正式方向，代码不再调用街区加载器。
- `Enable Chapter Two Entry`启用本段；原启用字段通过FormerlySerializedAs迁移。保持旧试玩卡关闭，仍在最后落印及黑屏之后才接管。
- `Video 06 Clip`使用V06_v3.mp4。旧Empty House素材／时长字段已移除，S06消费`IsReadyForS06`，不再依赖EmptyHouseFinished。
- 清理原`V06 Canvas / Video Panel/V07 Empty House`RawImage及presenter的静帧引用；正式视频仍由现有播放器创建自己的临时画面，影片释放后回到黑底交接。
- 菜单为`ImPossible → PostOffice → H4 → Configure S05 V06 to S06`。确认PostOffice已p4 edit、退出Play后可配置；重复执行会清理旧V07对象且不重建，不恢复旧Loading流程，不移动家具／NPC／章／篮。菜单会保存当前场景；通常已配置好，无需重跑。
- 无需挂新脚本。沿用现有Editor／Development跳过开关，本段只有V06；跳过直接交给S06。普通发布包仍按原规则不创建开发按钮。

### 运行与终点

V06自然结束、明确DEV跳过或失败回退后，释放播放器／音轨，同帧进入AwaitS06并通知S06。S06先持有自身黑场及控制锁，再释放S05面板，随后使用原渐亮开始主管来访；不增加新的定时停留。失败有诊断且不记为自然播放成功。

S05的Stage为V06→AwaitS06，保留AwaitS06原序列化数值3。S06未配置／禁用时仍保留安全黑场和S05控制占用。S06已实现主管来访、起身、开包、三信收取和门口Loading；Restart仍回V00。

### 手动复查

1. 经最后落印／黑屏完整播放V06，确认片尾直接接原S06渐亮和主管来访，不显示p5空房、不再多等6秒，也无旧Demo卡或Loading。
2. 主管仍按原短路线走到桌前，Next两句后才黑幕起身；后续收齐三封、走到门口才加载街区。
3. 开启开发跳过另测：V06跳过直接进入同一S06边界，不再出现V07按钮，连点不重复启动。
4. V06中暂停／恢复、取消和Restart，无提前交接或残留音轨／输入锁；缺源／解码失败有诊断且直接回退到S06，下游禁用时保持安全黑场。

此前长版占位50项专项验证通过，自然V07实测25秒停留＋3秒淡出（28.0006秒）；对应当批H4进度8/46，仅保留为历史。旧证据在H4 tasks第14批及`Library/CodexH4V07Placeholder_20261102/verification.md`，不能作为当前V06→S06接缝的验收。

### 第22批验收（2026-11-10，完成）

本次change为61/61。Unity6000.3.23f1编译通过，49条专项Play检查均通过；刻意缺片源／模拟解码失败有四条预期诊断，其余没有新增运行错误。自然V06完整到349／350帧，3795次音轨采样均走VO，3481次实际非零输出、峰值约0.29048，影片期间其他办公室音源播放计数0。自然片尾与S06就绪同为第5639帧、间隔0秒，S06接管时自己的遮罩alpha1；DEV跳过一帧后就绪。主管沿原路线到达并显示原首句／Next，没有p5图片或额外6秒停留。

视频中暂停0.55秒游标保持，缺源／解码失败直接回退、下游禁用安全黑场、重复／旧局通知、取消／桥接禁用、视频或S06渐亮中Restart均通过；5849次渲染帧采样未出现V07对象或旧阶段。此次从定向FinalStamp准备自然V06，其余边界定向Completed准备，不宣称从V00重跑整章或完整开包／街区验收。

前两轮自然起播因当前Editor视频停在0帧而未通过，诊断时V00也有解码无进度警告。确认无未保存场景／可编辑主资源后，有序退出并以同一6000.3.23f1重开；原生播放恢复，随后本轮自然与全套专项通过。保留失败记录与隔离探针，没有为绕过验证修改公共播放器或片源。

修改代码为`Assets/Scripts/PostOffice/H4/PostOfficeS05V06Bridge.cs`、`PostOfficeS06Controller.cs`及`Assets/Editor/PostOffice/H4V06BridgeSetup.cs`；另有PostOffice场景、本文／H4SimplifiedS06说明及本change四份规划。原其余3324个Transform及11音源保持；364份保护文件仅上述三份代码改变，媒体／共享图片、其他PostOffice／Shared／Kx源码与ProjectSettings保持。两次重复配置字节一致；最终Edit且场景干净，S10起点／NewLetter选择和原后台／音量／FPS恢复。无新增Add／Delete、Player构建、提交或归档。

证据：`Library/CodexV06DirectS06_20261110/verification.json`、`setup.json`、`preservation.json`、`v06-playing.png`及`s06-supervisor.png`；此前未通过的自然起播记录为`verification-attempt1.json`／`verification-attempt2.json`。

---

## 历史记录：2026-10-30 V06 临时街区接缝（已停用）

以下Loading接法、旧菜单、原4/45与对应证据为历史批次，保留以核对已批准的临时演示；不代表当前运行路径。

本批对应 GameDesign 的第一章最终落印出口与 S05.1／V06。Henry 于 2026-10-30 明确先实现：

`V05 → 原最后一次自动盖章 → 原黑屏 → V06 → 黑底 Loading... → CompactDistrict_dev 现有入口`

V07／S06 递钥匙、柜、包与正式主线来源尚未实现，本批不能计作完整 H4 或正式 S06 验收。当前 Street 的七图、Hub、模式与任务逻辑保持，不通过这条临时路径跳过。

## 场景配置

- 场景：`Assets/Scenes/PostOffice.unity`。
- 新根：`H4 V06 Temporary Bridge`，挂 `PostOfficeS05V06Bridge`、`SharedSequencePresenter` 和独立 `S1VideoPlayback`。
- 子层级：`V06 Canvas / Video Panel`，Screen Space Overlay，1280×720 参考尺寸、sort 4500，初始隐藏；只用于本批播放器，不含影片编号、字幕或进度条。
- `Video 06 Clip`：`Assets/PostOffice/Video/V06.mp4`，导入元数据约14.583秒、1280×720、一条音轨。原片完整播放，不裁剪、不重叠加字幕或音乐；音轨走既有VO总线。
- `Loading Font`：当前第一章 `AlegreyaSans-BoldItalic SDF`；使用已有可读性材质。加载遮罩为纯黑，英文 `Loading...` 居中、32pt，sort 7000，最短可见约0.35秒，不要求玩家点击。
- 旧 `Playtest S02 to Street / PostOfficePlaytestExit.enableTemporaryExit` 已关闭，保留原组件以便历史演示配置，不再截获V05或创建结束卡。
- 原 `PostOfficeDevelopmentVideoSkip` 的 `Chapter Two` 指向新桥接组件；Editor／Development开关沿用原规则，V06可以通过现有右上角开发按钮跳过。

若丢失接线，在退出Play并确认场景可编辑后执行菜单：

`ImPossible → PostOffice → H4 → Configure V06 temporary street bridge`

该工具重用已有H4根及组件，保存引用和场景，不改变既有家具、NPC、章、篮或玩家开发起点。工具保存当前场景改动；本批已先保存原有美术摆放为基线。

## 生命周期与临时初始化

桥接只接当前代数的 `ChapterCompleted`，不拦截V05结束回调。自己的不透明画面接管后，才通过 `ReleaseCompletedBoundary` 释放H3原黑幕与输入占用。

视频开始前暂停仍在播放的邮局音源，不暂停新建的视频音轨；视频暂停时冻结媒体，并显式静音其外部音频流，恢复时还原原mute值。播放结束先建立Loading遮罩，再释放视频纹理、音源和占用，避免露桌。

`PostOfficeH4SceneLoad` 只携带短生命周期遮罩／加载协调者跨场景；不保留原玩家、摄像机或音源。加载前沿用旧试玩的 `DistrictDeliverySession.EnterFromS06()` 初始化两封活动信与包装备，该调用不重开，不提交实际已读、钥匙、柜或正式S06来源。街区现有 `standaloneDevelopment` 入口随后可能按原逻辑建立开发会话；这仍是其独立演示行为，不计作完整H4的同局交接验收。有效目标sceneLoaded后，本加载协调者停止监听办公室的重开信号，避免把Kx正常Start初始化误判成用户Restart。

普通重复完成通知不重播或重复加载。Loading等待受暂停控制；若新局在异步加载发出后发生，遮罩保持，旧街区根在Start前停用，加载收尾优先回到PostOffice，再于遮挡下显式Restart至V00；这也清除原Editor S04起点在Awake预备的开发状态。Unity加载请求本身不可撤销，不能只取消协程后让旧加载自行开放街区。

片源缺失／解码失败输出诊断，随后进入本批临时Loading，而非伪报自然影片播放成功。目标场景不可加载时显示错误并记录Console诊断，不恢复旧Demo按钮。正式媒体回退和V07仍属于原待办。

## Editor 手动验证

1. 保留当前 `Chapter / Editor Play Start`：FromBeginning可从V00玩；S04开发入口可从周一开始。该选项沿用用户已有配置。
2. 正常走到周六和V05，确认没有旧结束卡；最后盖章与黑屏正常完成，随后才播放V06。
3. 不点击开发跳过，等待V06完整约14.58秒；画面不叠额外字幕或占位编号，听不到邮局环境音。
4. 片尾应直接显示纯黑 `Loading...`，无需点击即可进入CompactDistrict_dev原入口；现有街区导览／Hub继续，办公室没有残留声音或UI。
5. 另起测试局，在V06点击右上角开发跳过，应只进入一次相同Loading；普通画面点击不能跳过。
6. V06中暂停后恢复、显式Restart；分别再试Loading等待和已发出加载时Restart。应回V00新局，无旧视频、加载遮罩或旧街区Hub。
7. 在Inspector重复运行配置工具，应只有一个H4根、一个V06面板；既有物件摆放与Kx源文件／场景保持。

## 本批实际改动文件

以下路径相对项目根；上级DevPlan位于父目录docs。新增资产及全部对应meta均已Add，受控编辑均已Edit，提交由Henry审核。

| 状态 | 路径与用途 |
| --- | --- |
| Add | `Assets/Scripts/PostOffice/H4/PostOfficeS05V06Bridge.cs`：完成事件、V06与清理；`PostOfficeH4SceneLoad.cs`：Loading、异步加载与重开收尾；两份`.meta`和父目录`Assets/Scripts/PostOffice/H4.meta` |
| Add | `Assets/Editor/PostOffice/H4V06BridgeSetup.cs`及`.meta`：可重复挂载与保存配置 |
| Add | `Docs/H4V06StreetBridge.md`：本说明与验收记录 |
| Edit | `Assets/Scripts/PostOffice/S1/PostOfficeDevelopmentVideoSkip.cs`：将现有DEV按钮接入V06 |
| Edit | `Assets/Scenes/PostOffice.unity`：H4根／引用与关闭旧Demo卡；原美术摆放保留 |
| Edit | `openspec/changes/implement-h4-postoffice-chapter-two-entry/`中的proposal、design、`specs/postoffice-chapter-two-entry/spec.md`、tasks；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md`：确认范围与4/45进度 |

现有S1VideoPlayback、H3控制器／最终盖章代码、Kx／Shared脚本、街区场景、字体／片源原文件、Package和Build Settings未修改。`Library/CodexH4V06Bridge_20261030/`仅为本地测试证据，不属于提交清单。

## 本批验证记录

2026-10-30，本批专项通过，change tasks第13节4/4，总进度4/45；原H4 41项保持待办。

| 检查 | 实际结果 |
| --- | --- |
| 编译 | 当前6000.3.23f1脚本编译成功，编译器0错误／0警告 |
| 自然主链 | 沿现有S04开发入口正常经历周六／V05，约2.995秒最终落印与1.003秒黑屏后进入V06；未使用开发跳过 |
| V06媒体 | 播放至第349帧（350帧片源末帧），结束事件成功；实际约14.65秒含准备，元数据14.583秒；只启动一次 |
| 声音与界面 | 143份V06采样中邮局其他音源播放数为0，142份采样视频音轨正在输出；无旧结束卡；Loading黑底与字体已看截图核对 |
| 正常加载 | Loading后到CompactDistrict_dev原入口，加载遮罩消失，无残留VideoPlayer；已核对原导览与包装备绑定，未改Kx逻辑 |
| 隔离组件Play | 暂停／重复完成／视频中Restart10项，DEV UI点击／重复点击／Loading暂停／加载前Restart11项，真正发出加载后的Restart10项，故意缺片源的回退5项，共36项通过 |
| 场景与文件 | 215份Kx／Shared／H3／既有Editor工具／相关字体和配置保护哈希一致；原2393个场景文档均保留，新增13个H4文档。既有变化只有旧出口开关、DEV跳过引用和SceneRoots列表；无原Transform改动 |
| 测试收尾 | 回到PostOffice Edit Mode，非暂停／非Play，场景已保存；保留原Editor Play Start=S04、runInBackground=false、targetFrameRate=-1、timeScale=1，无加载遮罩 |

具体组件检查、逐帧记录及截图位于 `Library/CodexH4V06Bridge_20261030/`，该目录不是提交资源。自然主链从现有S04开发起点开始，没有本轮重玩完整V00或重新审核两条S02路线；音轨路由与静音状态已验证，影片剧情终审／主观混音与V07仍待后续。

Console诊断另存：CLI对旧Pipeline尝试 `editor status`／`script recompile*` 时产生的兼容性探测日志、两次工具主线程请求超时、现有街区负缩放BoxCollider警告、WindowsMediaFoundation片源色彩提示，以及故意缺片源的两条回退警告。未修改这些第三方／街区内容；本批检查未发现桥接的运行异常，不能把工具探测／请求错误计作游戏脚本编译失败。


## 2026-11-03 本轮补验收

当前V06.mp4技术播放通过：350帧、24fps、14.583秒，实际到349帧、14.690秒含准备；872份播放采样均路由VO，805份有非零输出，峰值0.292，办公室其他音源播放数为0。自然接V07的5秒停留＋1秒淡出，并一次接入S06。

图片核对显示当前片源为雨中散落信件／地上蓝屋信特写，后段黑屏；不是GameDesign中的7:12手机提醒、来电和医院完整段落。Henry确认本轮3.1仅作为视频／声音／回退技术验收，正式剧情素材、最终VO／主观混音继续后续制作，不覆盖原文档要求。

V06／V07最终49项中断恢复检查通过：暂停／恢复、DEV连点、重复／旧局完成、准备前后／停留／淡出／片尾Restart、所属播放器或序列取消、禁用／关闭H4、缺片源／模拟解码失败／缺静帧。V07缺图仍为渲染后黑场。辅助断言改为在LateUpdate之后采样呈现状态；H3已Completed时CancelChapter本身是无效调用，实际取消检查使用视频所属播放器／序列。未改产品代码。

证据：Library/CodexH4Acceptance_20261103/media.json、interruptions.json、v06-0～5.png；两路和入口开关仍在本轮后续检查。

本轮最终结果：两路38项及入口64项也已通过，加媒体11项／中断49项共162项。H4现41/45，余9.1–9.4正式Street实现及联合验收；完整报告Library/CodexH4Acceptance_20261103/verification.md。所有99份保护文件保持，Editor已退出Play并恢复原设置。本轮只更新规划／验收说明／DevPlan，无代码／场景修改、资源Add、构建／提交／归档。


## 2026-11-03 Henry取消原Street扩展并完成归档

原9.1–9.4已明确撤回：同局来源／七图旁路、跨场景阅读／蓝屋／包带、任务节点未读补特写及相应联合验收均不再属于H4。保留取消记录，不标成已实现、不默认迁移后续。现有Street入口／导览与游戏逻辑保持；本change修订为41/41，已归档到openspec/changes/archive/2026-11-03-implement-h4-postoffice-chapter-two-entry，Perforce待Henry提交。此前41/45及相关剩余工作描述是本次取消前的历史状态；正式视频／声音等素材缺口继续如实记录。
