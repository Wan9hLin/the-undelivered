# Design

## Context

见 `proposal.md` 和 `specs/postoffice-s1-opening/spec.md`。Unity Editor 版本为 6000.3.23f1。场景检查确认四个 `Sorting_Bin_*` 在 `PostalOffice_MODELS` 下；HOLD 篮体使用 `yellow`，DELIVER 使用 `Solid_metal_green`，RETURN 使用 `pink'`，CLOSE 也使用 `Solid_metal_green`。每只框的五块可见篮体 Renderer 中，带印刷标签的前板还使用第二个标签材质。实际 Game 视角检查发现，RETURN 前板的共用 `postal_detail_atlas.png` 不只绘制文字标签，也绘制粉色前板；仅替换第一个材质槽会留下明显的粉色正面。当前 RETURN、CLOSE 框的材质不是独占，直接改原材质会波及其他对象。四枚章各有带 `S1WorldTarget` 的场景根对象（`DeliverStamp`、`HoldStamp`、`ReturnStamp`、`CloseStamp`），现有选择／盖章动画移动这些根对象。

## Goals / Non-Goals

**Goals:** 两只目标框的篮体呈现与现有 L3S 蓝色 RETURN、L1S 红色 CLOSE 印记相近、从坐姿可辨认的颜色；四枚实体章在面向玩家的一侧显示与其分类一致、从坐姿可读的英文名称；四类分信交互仍由现有碰撞与分类数据决定。

新增字幕目标：S01 桌面入口立即说明左键拿信和长按右键转动视角；前两封信拿起后立即说明可以翻面或点击信外放下，每次放下都提示选章，不以是否翻面区分；成功入篮时让旧操作提示快速收尾。第三至第五封不再显示操作教程，同时保留错误反馈和其他非教程文本。

时间字体目标：S01 的四组时间与现有 S02 `5:47` 共用同一字体资产，并在相同 Game 分辨率下实际显示等大；开场及分信教程字体与字号维持原值。

傍晚接缝目标：S01 完成后，现有黑幕停留约 0.35 秒，再用 1.5 秒柔和显现 S02 傍晚办公室和 `5:47`；沿用当前自动分信与阶段计时。

新增声音目标：将已交付录音接入现有动作与 S01／S02 环境，复用 AMBIENT／SFX。S02 自动分信、起身等待及留下工作保持房间循环，V02 播放和淡出期间暂停邮局录音，进入选择阶段续播；选择音量稍减弱，地点变化后释放。

S02 交互目标：坐姿提示 W/A/S/D 起身；站姿显示中心白点与出门／回去工作的英文提示。中心射线命中近处且无遮挡的椅子时才显示 E 提示并允许坐下，替换椅子旧左键入口。

2026-10-06 步行目标：邮局实例步速 4.5→3.5，独立第一人称镜头组件提供轻微实际行走起伏；静止／碰墙回稳，坐下／视频／输入占用／重开清理。不更换 Kx 移动实现、不加入人物身体或骨骼动作。

2026-10-08 正式视频目标：完整播放已交付 V00／V01 的画面及混合音轨；V00 结束直切首信，V01 完整结束后保持末帧渐隐并在露桌前完成原桌面准备。原占位字幕／编号／进度不叠加，异常回退原占位，重开与取消清理自身资源。

**Non-Goals:** 不修改四个信封印记贴图、原印章网格／材质／颜色、HOLD／DELIVER 篮体、已有分信框标签或基础框／章 Prefab；不加入剧情选择按钮、评分或分类规则。除鼠标关闭、正确章直接落印及 2026-10-22 仅打开即可盖章的指引外，保留现有教程文字的英文句子、本轮所选五封的原 ID、内容和类别。叙事文字只覆盖明确授权的 V02 十句、V04 十五句与地址／便条，以及本轮 V05 十一句英文稿；H3 其余字幕保持。本批不制作新录音、音乐、时钟、VO 或 H3 正式视频音轨，不改 Kx 逻辑或现有 Mixer 资产。正式 V00／V01 仅播放已交付片源，不修改视频、拆分混合音轨或重制片内字幕。后续优化经 Henry 逐项确认后再扩展本 change。

## Decisions

### 2026-10-23 白天体积雾跟随现有灯光预设

现场确认 `Directional Light/volumeLight` 下有 `Cylinder`、`Cylinder (1)` 两个 MeshRenderer 体积雾对象，均默认启用。S02 的 `eveningSun` 已引用同一 Directional Light；其 S02Evening 入口在原黑幕下设置傍晚，`PrepareWeekEnvironment()` 和 Restart／取消／禁用沿用 `RestoreLights()` 恢复原白天。

在 `PostOfficeS02Controller.Awake` 从所引用太阳光的 `volumeLight` 子层级缓存两个现有渲染对象及原 activeSelf，不新增序列化引用或运行组件。有效 S02Evening／V02／Choice／S02Stay 入口统一关闭这些对象，原 RestoreLights 恢复逐对象的初始状态。只改显隐，不操作父容器、全局 Volume、对象 Transform、Mesh、Material 或原光照值；其他没有该可选层级的场景仍正常工作。

复用当前阶段事件和原环境重置，避免独立 Update 反复改显隐，也不把 S1TimePassage 对太阳方向的过渡当成夜晚判定。S04 返回的是原白天预设，因此同时恢复体积雾。对应 GameDesign S01 白天→S02 傍晚 5:47→S04 工作日，与 Henry 已确认的范围一致。

本轮已获编译及专项 Play 授权。验证两对象在白天启用、S02 黑幕／5:47／V02／Choice／Stay 全部关闭、S04 和 Restart 恢复；检查取消／禁用恢复、原 Transform／材质和父容器不变。当前 PostOffice 有用户未保存改动，保留该编辑现场，不保存或重新加载覆盖；验证辅助文件仅置于实际 Library，退出 Play 后核对原未保存状态和场景数据。

### 2026-10-22 S01 时间、桌钟与阳光同步

对应 GameDesign S01.5 的 9:16→10:48→12:03 自动工作段及 DevPlan H2；保留现有约 15 秒的自动分信节奏、时间文字、末尾淡出与自由环顾。S01 控制器将开场和三次自动时间集中为分钟值，原标签从同一数值格式化，新增通知在原时间变化处发出，供独立视觉组件及未来 Sound Design 使用；不按每帧解析 UI 文本或另开一套叙事计时器。

场景 `H3 Chapter Flow/Clock/QuartzClock_FBX` 已有 HourArm、MinuteArm、SeecondArm；直接复用独立时针／分针及其原枢轴，按钟面校准零点和顺时针方向。小时角包含分钟偏角；在连续分钟上插值后再计算角度，保证跨小时和跨 12 点都向前快进，不使用会取最短路径的指针端点 Slerp。默认约 1.2 秒并行过渡，在现有 1.7 秒盖章前等待内完成。秒针保留原静态姿态，AlarmArm、钟体、玻璃、材质及钟体摆放不动；不新增时钟音效，遵守 S10 首次秒针声的指导文档。

阳光复用现有实时 Directional Light。捕获本次场景的美术旋转作为 8:43 起点，以可调的小幅相对方位／高度角预设逐次变化；默认累计约 10–15 度，保留当前颜色、色温、强度和台灯。原父子层级中的体积光随光源移动，使用现有实时阴影。独立组件不参与分信、输入或相机接管，不额外等待动画结束来改变剧情节奏。

S02 使用原章节 PhaseEntered 通知，在傍晚入口遮挡下将桌钟设为 17:47，并停止 S01 的阳光写入；事件回调顺序不得让白天预设覆盖原 S02 傍晚灯光。Restart 回到 8:43 和捕获的原光照，取消／禁用／旧世代清理过渡。后续 S04 仍由原 S02／周流程准备光照，不扩展本轮时间演出。

新增运行组件与幂等 Editor 挂载工具，全部引用放在现有 Clock 场景实例，不修改 FBX、贴图或墙钟。专项验证以原自动分信驱动三次变化，另核对钟面方向、途中值、标签到位、原分信计数、阳光／阴影可见移动、S02 接管与 Restart；提供手动调节与验收说明。Henry 已授权本轮编译、场景挂载保存与专项 Play，不执行 Player 构建。

### 2026-10-22 新信模型与行走碰撞重新贴合

场景当前八封信的新可见模型约宽 0.336 m、深 0.187 m、厚 0.008 m；旧信根 BoxCollider 多为 0.41×0.036×0.24 m，第一封的模型中心也与后续信不同。逐封收集当前启用且可见的新模型 Renderer 的局部边界，将角点换算回原 Letter 根的局部坐标，分别更新原 BoxCollider.center／size，留少量边缘与厚度余量；隐藏旧 Envelope 模型不参与。保留 Letter 根、S1WorldTarget、模型层级／材质／位置、Collider 的层和触发属性。

Walk Collisions 按本次美术实际布局一次调整：复用仍对应当前家具的代理，重新贴合位置、朝向与体积；对已移动或移除的物件清除旧位置阻挡，对新增桌体、椅子、书柜及地面包裹补代理。整组桌面含装饰和椅子时按桌体与椅子拆分；转角桌按实际占地区分盒体，避免以整组大包围盒封住内侧空隙。墙、地面按现有室内几何核对，门洞留出开门后的通路；不根据外景或整组墙体总范围生成实心房间盒。

保持原 `Office_Chair` 与 `Closed Door` 碰撞组件实例及现有引用；门的显隐／开门停用由原 DoorPresentation 控制，椅子仍供原中心射线交互使用。站立点、座位／门口标记、玩家尺寸／速度、地层矩阵、剧情触发与章节逻辑不修改。通过 live Editor 修改已 checkout 场景，保留 Undo；临时测量／验证脚本和记录放在实际 Library 中。专项 Play 验证原信件动作及实际 CharacterController 行走、阻挡、门／椅接缝后再勾选验收。

### 2026-10-22 打开当前信即可盖章和入篮

Henry 确认去掉必须翻面的监测，同时保留未打开当前信时四个章全部不可操作。复用 S1RunState 的 PickLetter 所置 IsHoldingLetter／ViewedFront，SelectStamp 与 PlaceInBasket 不再读取 ViewedBack／ViewedArchive；保留尚未打开时的 NotReady、正确分类、已盖章、防重复计数与自动阶段保护。S04 的 PostOfficeMailDeck 同样只依赖本封 PickLetter 所置 IsHoldingLetter，不以共用 ReadMemory 或背面状态判断盖章／入篮资格。回桌动画不调用 CancelLetter，因此打开资格在回桌后保留；入篮后原 CancelLetter／Advance 清零，Restart 和新会话同样从未打开开始。

实际翻面仍按原逻辑写入背面／Archive 记忆，仅取消其作为操作门槛的作用；不在拿信或放下时伪造已读记录。前两封 ReturnLetterHome 统一显示 `Choose the correct stamp to imprint the letter.`，兼容性 NeedsInspection 提示改为先打开信，移除强制翻面的文字。首封闲置突出与提示改按 IsHoldingLetter 判断；开场说明仍持续到首次拿起，30 秒闲置提示不覆盖它。错章句子、翻面方向／速率、外侧关闭、落印／入篮动画及自动段保持。

更新原有 S1RunStateTests：未打开时四类章均 NotReady；只打开、不调用 ViewBack／ViewArchive 也能盖章与入篮；下一封重新锁章；原完整教程／追加流程直接按只打开的路径执行。补同一测试文件中的共用周桌面场景，覆盖空检查记忆及此前已检查两种情况，证明 S04 仍需本次打开且不要求翻面。不运行 Unity 编译或测试，源代码核对不作为运行通过证据。当前实现／验收见 29.1／29.2；本节覆盖此前各段保留背面检查门槛的描述。

### 2026-10-21 正确章单击直接落印

Henry 确认将原“先选章、再点击信”改为正确章单击直接开始落印。保留 `DeskState.SelectStamp` 的分类、打开当前信与可操作状态判定；仅在 Accepted 分支保存所点章的原姿态后直接调用 `ImprintLetter`，同步切入 Stamping，复用原 `AnimateStamp(..., false)`，不再停留在轻微浮起等待点击信的中间状态。删除不再使用的 `RaiseSelectedStamp`；错章仍走原 BounceWrongStamp、英文错误句和声音。真实翻面记忆保留，但按 2026-10-22 最新规则不再约束盖章或入篮。

原动画在接触点调用 `ImprintSelectedStamp`、切换作者盖章贴图并播放一次 StampImpact，回位后才恢复 Desk。已有 Update／Activate 模式判断及共用入口 CanUseDesk 阻止动作中再次选章、检查或入篮；保留共用接口，不改调用方或 Kx 脚本。自动分信仍直接调用原自动动画分支，不受手动入口调整影响。Restart、禁用、取消及阶段切换沿用原协程停止和章回位。

前两封完成检查并放下后改为 `Choose the correct stamp to imprint the letter.`；首封长时间未操作提示移除过时的“Click the letter to imprint.”分支，其余英文提示保留。S01 第三封起及 S04 不新增教程。对应 GameDesign S01.2／S04.1 的检查→选章→盖章→入篮，合并选章和启动盖章两次点击，不改变信件数量或章节流程。仅修改原控制器与四份规划，无新资源或场景挂载；运行验收见 28.2。

### 2026-10-21 读信时点击外侧放下

Henry 最新明确选择移除 `Put down` UI，改用左键点击信外区域关闭。沿用 `S1OpeningController` 的手动读信状态，不再创建按钮、标签、按钮事件或按钮位置缓存。通过当前相机的鼠标射线，转换到各可见信件 Renderer 的局部空间，与 `localBounds` 相交判定信内／信外；不使用世界轴对齐外框或桌面／篮子 Collider，确保任意拿信前朝向、正反面及子模型缩放下都按镜头前实际信模型判断。

信上按下左键开始既有左右翻面；信外按下只记录一次外侧点击。松开时仍在外侧、总移动未超过 EventSystem 点击容差，才调用原 `CloseLetterView`；从信内拖到外侧松手、从外侧拖入信内、明显拖动外侧以及点击其他 UI 均不关闭，也不同时激活桌上章／框。翻面吸附期间不接受新关闭，暂停、剧情输入占用、换阶段、回桌、Restart、取消或禁用时清理旧按压，不能在后续信件上补交一次旧点击。

Henry 最新要求取消首次翻面才能关闭的限制。`CanPutDownLetter` 只检查有效读信状态、信件存在、没有翻面拖动、未暂停且交互输入可用，不再检查 ViewedBack／ViewedArchive；外侧点击、备用 Esc 与共用 `TryReturnDeskLetter` 使用同一关闭条件，E 继续禁用。信到达镜头前后即可放下，不需要先翻面。首次背面／Archive 检查与同局每封信的记录仍由真正完成翻面写入，关闭不会标记已检查；盖章与入篮改按最新仅打开规则判断。

关闭仍复用 0.22 秒回桌动画与放信声。前两封拿起后立即显示 `Drag left or right to turn the letter, or click outside the letter to put it down.`；翻面吸附回正面时也显示可点击外侧的指引，翻到背面后仍显示 `Drag to turn back, or click outside the letter to put it down.`。回桌后统一提示 `Choose the correct stamp to imprint the letter.`。仅 S01 前两封显示上述教程，错误反馈及后续非教程文字保持。

本次替代此前按钮及按钮定位方案；历史实施／几何核对保留在 tasks，但不作为新外侧点击的 Unity 验收证据。对应 GameDesign S01.2 拿信→检查→放下→选章及 §7 点击／Esc 关闭特写，S04 共用同一手动桌面；DevPlan H2／H3 与补充场景 S01／S04 的流程不变。本次仅修改同一脚本和四份规划，无新资源、场景挂载或编译／测试／构建要求，实际运行仍在 27.3 验收。

### 2026-10-09 S02 玩家脚步声

Henry 确认本次四份规划、`PostOfficeWalkMotion.cs`／声音说明 checkout，以及本轮脚本导入／编译、场景挂载与专项 Play 验证。复用该组件现有 LateUpdate 位移采样和 CanAnimate 条件：只有 S02 Choice 允许移动、已站立、身体着地、玩家控制有效、光标锁定且剧情未持有移动／环顾时参与。按 CharacterController 移动后的实际水平距离判定，停步与被墙完全挡住不发声；站立首帧、超过 0.5 米的单帧重定位和纯转头不触发。

在 `H3 Chapter Flow` 下新增场景子对象 `SFX Player Walk`，挂专用 AudioSource；给现有 PostOfficeWalkMotion 增加 `footstepSource` 引用。录音使用 `SFX_PLAYER-WALK.wav`（约 1.958 秒、48 kHz、双声道），2D、Loop 开启、Play On Awake 关闭，输出到已有 H1 SFX，初始 Source Volume 0.65、Pitch 1。Awake 提前加载未预载的短录音；真实移动开始时 Play，持续移动不逐帧重播，停止实际位移立即 Stop。ClearMotion 在坐下、视频／输入占用、暂停、Restart 与禁用时同时停止自身脚步源，场景卸载由现有对象生命周期清理。

S01 AMBIENT 的 Distant Footsteps 仍是远处他人脚步，不改其录音、间隔或视频暂停；房间循环也不因玩家脚步启动／停止而重播。脚步录音和原 Importer、Mixer、Kx 移动源码与街区配置均只被引用或保留。本次批准的新录音覆盖旧镜头起伏“不增加新音效”的范围限制，旧波形与运动参数保持。场景挂载使用 live Editor，保存前核对 P4 Edit、非 Play 和已保存起点；生成的临时配置与验证脚本只留在 Library。

验证覆盖自然持续行走超过两个录音周期、松键、纯转头、顶墙、E 坐下、门口进 V03、输入持有、Restart／禁用和再次起身，检查单一循环源、SFX 路由及环境独立。最终响度与循环接缝需实际试听；程序播放状态不能代替听感验收。对应 S02.3 门／椅选择，无新分支或倒计时。

### 2026-10-09 S01 纸鹤出现前回正

Henry 选择重新开启本 change，仅追加纸鹤镜头优化，并明确要求从当前姿态平滑回正。`S1OpeningController.Awake` 已记录 `deskStartPosition`／`deskStartRotation`。在 `LandCrane` 将阶段切为 CraneLanding、模式切为 Video 后，记录该时刻的实际相机世界位置与旋转；新增 `craneCameraReturnSeconds`，默认 0.8 秒、Inspector 可调，运行时最小 0.1 秒。以 `Time.unscaledDeltaTime` 累积过渡，`SmoothStep` 产生缓入缓出系数，`Vector3.Lerp` 与 `Quaternion.Slerp` 同步插值到开场位置／角度。首帧系数为 0，保留真正起点；旋转按最短路径回正。到位后才用现有 `SetDeskViewPose` 对齐终点、`deskLookBaseRotation` 并清零 yaw／pitch，然后激活纸鹤并开始原下降。当前目标对应场景 X=26°、Y=180°、Z=0°；不写死数字，今后开场姿态调整沿用真实记录。

`Update` 的右键环顾仅允许 Desk／AutoSort 等可操作模式，因此 Video 期间已有输入限制可保护平滑过渡及纸鹤镜头，无需新增控制器或持续固定相机。过渡在 `LandCrane` 同一个协程中执行，沿用 Restart／OnDisable 对 `sequenceRoutine` 的停止，不另起可能残留的相机协程。V01 从到位后姿态开始，回桌使用已同步的基准和零偏移，防止首个环顾输入跳回旧方向。新增回正时间不压缩原 1 秒下降及声音剩余等待；现有 FOV、信／桌落点、声音提前量与完整播放、V01 片源和回桌准备保留。这次恢复用于看见 Unity 纸鹤，不补偿正式片源构图差异。

本轮沿用已授权且仍 checkout 的 S1 控制器与四份规划，无需新对象、资源或场景保存。已有 S1 Opening 组件自动提供 Paper crane entrance／Crane Camera Return Seconds 字段。手动验证不同环顾方向的连续过渡、过渡及下降时持续右键、V01 回桌环顾、回正中 Restart／禁用及再次进入；只读代码差异与 OpenSpec 校验不代替 Unity 运行验收。其他 H3 工作仍暂缓。

故事板补充决策见本文末的 V02／V03／V04／V05 段落；此前决策保留为对应已实施批次的范围记录。
1. **独立材质资产，场景实例引用。** 从当前兼容 URP 的篮体材质复制 `Sorting_Bin_Return_Blue.mat`、`Sorting_Bin_Close_Red.mat`，仅给 `PostOffice` 场景中对应实例的五块篮体 Renderer 的篮体材质槽赋值。另复制原印刷标签材质为 `Sorting_Bin_Return_Label_Blue.mat`，沿用同一图集并只调整该副本颜色，赋给 RETURN 前板第二材质槽；CLOSE 及其他框的标签材质槽保持原值。三份资产均放在 `Assets/PostalOfficeART/Materials/`。这样保留印刷字样和各框原表面质感，同时避免更改共享材质时影响其他物件。备选直接改共享材质会误改 DELIVER 或其他标签，故不采用。
2. **颜色按现有贴图校准。** 以 `L3S.PNG` 的明亮蓝印记、`L1S.PNG` 的红印记为参照。可先在 Editor 中用中亮蓝约 `#4DA3DF` 和红约 `#C74D44` 作为材质基础色，再在现有办公室光照下微调；规范以玩家最终看到的“蓝而不深／红”及类别辨认为准，不把候选色值写成玩法条件。备选直接给渲染器运行时 tint 会增加重开和共享材质管理，故使用保存到场景的材质引用。
3. **保持交互层与 S01 数据不变。** 原 `Basket Hotspot`、分类枚举、信件作者 ID、Lx／LxS 贴图、自动入篮目标均不重配。此项仅影响 S01、S02、S04 共用 PostOffice 的视觉，不新增脚本、Prefab 改动或场景入口。
4. **章侧文字跟随现有根对象。** 在 `PostOffice` 场景四个章根对象下分别放置无碰撞体的 3D TextMeshPro 文字子对象，显示 `DELIVER`、`HOLD`、`RETURN`、`CLOSE`。以默认坐姿的 Game 视角校准它们在章朝玩家一侧的局部位置、旋转、字号和对比度；保持每枚章原有 `S1WorldTarget`、模型与碰撞体。子对象随根对象现有的浮起、飞行、落印和回位动作移动，无需在动画中单独同步文字，也不使用始终朝相机的悬浮 HUD。若原章尺寸限制长单词，优先调整排版和字号，保证不串到邻章或遮住模型关键形状。
5. **字幕仅按 S01 信件进度显示。** 在 `S1OpeningController` 复用既有 `statusText`，以 `externalDesk == null`、`FlowStage.Tutorial` 和 `run.CompletedCount < 2` 判定前两封的操作教程范围；手动数量独立固定为五，不再提供追加信或计时推进。V00 结束转入桌面时显示持续的英文开场提示，首次成功拿起信时立即清除；原首封 30 秒操作文字不覆盖这条持续提示，15 秒轻微突出仍保留。查看中的翻面／关闭提示和落印后的拖篮提示只在前两封显示；错章、错框等错误反馈仍按原触发条件显示。
6. **放下与入篮的时机。** 每次点击信外区域或按 Esc 关闭查看后，待信回到桌面，对前两封统一重新显示 `Choose the correct stamp to imprint the letter.`，不按背面／Archive 记录区分；移除只在第二封首次提示的状态位。正确入篮后，把当前操作提示的剩余显示时间缩短到约 0.75 秒。本轮已取消追加阶段，原句 `Keep sorting the new letters.` 不再出现；H3 的外部桌面会话不显示这些操作教程。
7. **独立音频组件与现有分组。** `S1AudioFeedback` 在 `S1 Opening/PostOffice Audio` 下持有房间、远处脚步、操作音效三个专用 AudioSource，以及八段 AudioClip 与独立音量。房间和脚步输出到 `H1SharedAudio/AMBIENT`，操作音效输出到 `H1SharedAudio/SFX`，并配置现有 `SharedAudioRouter` 的五路引用。沿用录音的立体声，采用 2D 播放；不重新把已录出的远近感套进未知空间衰减。源均关闭 Play On Awake，仅本组件停止自身源；原音频文件及现有 Mixer 不改写。
8. **声音跟随动作，不参与规则。** 拿信成功或开始拖起已盖章信播放 PICKUP；检查时一个真实翻转手势最多播放一次 FLIP，微小点击不发声；E 返回桌面完成或无效拖篮回位播放 LETTER_DROP；正确落印接受后、章接触纸时播放 IMPACT；错章选择的轻微回弹播放 WRONG；信飞入框后在落点播放 BASKET_DROP。直接点击正确篮的原入口只播放一次入篮声，动画入口不重复。现有自动分信在章接触、拿起及入篮处复用同样声音，H3 共享动作无需改写其控制器。音频引用缺失不会改变读信、分类、计数或转场。
9. **S01 环境生命周期。** V00 期间环境保持关闭，回桌后房间 45 秒录音循环，短淡入；远处脚步每段结束后再等约 14–26 秒，避免高频循环。按 Henry 2026-10-05 的修订，V01 开始前调用 `SetVideoPaused(true)`：房间源 Pause，脚步和交互源 Stop，暂停期间跳过环境更新并拒绝新音效。保持到 V01 播放与淡出全部完成，再由自动分信入口解除暂停：房间 UnPause，脚步重新计时，不补播旧短音。独立 S01 结束短淡出房间并停止脚步；连续章节的 S02 在同一阶段切换中明确接管房间，避免先停止再重新播放。Restart 在开始 V00 前停止本组件全部声音、重置脚步计时、房间倍率与视频暂停状态；禁用或销毁同步清理。外部桌面动画本身不启动环境，由相应场景控制器决定。正式片源到来后另行协调片内音轨。
10. **时间标签共用字体并换算实际字号。** S02 `timeCaption.font` 与 S1 `videoFont` 共用 `NotoSansSC-S1-Dynamic`。S1 `timeCardText` 为 44，Canvas 参考 1280×720；S02 为 38，Canvas 参考 1920×1080。两者 Scale With Screen Size／Match 0.5 一致，S02 字号改为 `44 × 1080 / 720 = 66`，不把两个 Inspector 数字直接设成相同。核对屏幕字形高度，保留各自位置／时序、S1 statusText 与全部教程字号。只通过 live Editor 改已有 timeCaption，不新增字体或 Canvas。
11. **纸鹤落地声略提前且完整播完。** `LandCrane` 保留原 1 秒下降，在末段约 0.1 秒前启动一次 LETTER_DROP。S1 增加可调 `craneLandingSoundLeadSeconds`（默认 0.1，运行时限制 0～0.25）。以真实时间记录播放起点，落点完成后只等待录音尚未播放的剩余时间再进 V01；当前 0.3 秒录音通常只需落地后约 0.2 秒。没有纸鹤／音频时不额外等，不修改原 wav 或其他放信声音时机；Restart 仍停止旧序列和录音。
12. **复用 S02 入口遮罩，放慢渐显。** `PostOfficeS02Controller` 的固定 0.25 秒线性渐显改为 `eveningBlackHoldSeconds = 0.35` 与 `eveningRevealSeconds = 1.5` 两个 Inspector 时长字段。保持原先黑幕下调整傍晚灯光和准备桌面；既有 `5:47` 时间标签位于遮罩下，与办公室一起显现。按现有 `phaseElapsed` 扣除黑幕停留时间后，用 Clamp01 和 SmoothStep 将遮罩 alpha 从 1 降到 0，完全显现后关闭原遮罩对象。运行时分别将停留下限约束为 0、渐显下限约束为 0.1 秒。保持自动工作启动时机、10 秒工作参数、留下路线消息和 V02 触发条件；本次改变覆盖画面的时长，不暂停或重排原自动动作。新字段自带初值，沿用现有组件与引用，无需修改场景或配置工具。H3 其余待办仍暂缓。

13. **S02 持有房间声，V02 暂停后续播。** 有效 S02Evening、V02、Choice、S02Stay 阶段持有现有房间源，关闭 S01 远处脚步。V02 使用 `SetVideoPaused(true)` 暂停房间、停止短音并拒绝新邮局录音，保持到播放及淡出结束；Choice 入口解除暂停并沿用游标。Choice／Stay 默认乘 0.85，保留基础 roomVolume。离开至 V03／V04、取消或禁用时仅释放自己的环境，复原倍率，并解除自己留下的 V02 暂停；Restart StopAll 同步复原。未持有 S02 环境时不解除 S01 V01 暂停。沿用既有录音、源、分支、计时与片源。

14. **在现有 Canvas 加运行时提示和白点。** `PostOfficeS02Choice` 只创建一次提示根对象，放在已存在的 H3 Presentation Canvas 下。TMP 默认字体与 S01 一致，文字颜色 `(1, .83, .55)`；按父 Canvas 参考分辨率换算 S01 的字号与位置。白点用默认字体的圆点字符，固定在屏幕中心，所有文字关闭 Raycast Target。坐姿 `Press W/A/S/D to stand up.`；站姿普通状态 `Go outside or return to work.`；命中椅子替换为 `Press E to sit down and return to work.`。仅可操作的 Choice 显示，视频／自动工作／离开／Restart／禁用隐藏，销毁时清理运行时对象；不用新资源或场景保存。

15. **中心射线与 E 共用判断。** 相机视口中心向前发射最多 chairMetres（现有 3 米）的射线，忽略 Trigger，最近命中必须为已有 chairCollider。提示与 E 使用同一条件，转开、超距、遮挡、控制被占用或非 Choice 时不提交。去掉左键和 chairHalfAngle 角度锥入口；门口身体位置／Trigger 的 Follow 及原 owner 互斥提交保留。不修改邮局坐站适配器或 Kx 移动／检查源码。

16. **速度只改邮局实例，镜头起伏独立接入。** 通过 live Editor 将当前 PostOffice `Standing Player` 的序列化 walkSpeed 设为 3.5，不改 `CompactDistrictTestPlayer.cs` 或街区场景。新增 `PostOfficeWalkMotion`，引用已有 modes 并挂在其根对象；LateUpdate 在原移动完成后、选择控制器的中心射线前应用毫米级水平／厘米级垂直位移，不加倾斜或旋转。只有真实站立、允许自由移动／环顾、光标锁定、身体着地且镜头在 standingView 下时参与；按实际水平位移驱动波形，站立首帧／瞬移不触发。停步与碰墙时平滑回零，坐下、视频、锁定、禁用与重开立即释放自身偏移。移除旧偏移时校验父对象和自身最后姿态，避免覆盖剧情或模式适配器刚设置的镜头。

17. **正式视频局限在 S01，复用原序列持有。** 新增 `S1VideoPlayback`，使用 Unity 6000.3.23f1 的 VideoPlayer、RenderTexture 与现有 Canvas 下的 RawImage。准备时以原全屏遮罩覆盖、隐藏旧占位文字；保持片源长宽比，独立 2D AudioSource 输出到现有 VO 分组。S1 仍由 SharedSequencePresenter 获取输入锁、发事件、执行 beforeReveal 和回桌淡出；正式片播放期间不以旧 18／10 秒释放锁，而在 VideoPlayer 自然结束后才允许原序列完成。V00 无淡出，V01 结束后冻结末帧并用原 1.5 秒渐隐；beforeReveal 先准备纸鹤／咖啡／自动信，原恢复环境和自动分信入口保持。共用呈现器和 Kx 源码不改。

18. **播放、失败与资源按单次运行持有。** 每次正式播放单独记录句柄和回调，旧回调不得结束新局；准备／解码失败或超时释放本次资源，恢复原占位画面与计时继续流程。缺片源直接走原占位。Restart、取消、禁用和销毁停止自身 VideoPlayer／AudioSource，释放 RenderTexture 与显示对象并还原呈现引用。V01 整个准备、播放和渐隐期间现有邮局录音暂停，视频自己的音轨不经过邮局三路 StopAll。已交付音轨混合在片中，本次整体走 VO，不声称 MUSIC／VO 已分轨。

正式片源实际参数：V00 为 1916×1080、24 fps、约 27.79 秒，V01 为 854×480、约 24.04 fps、约 15.06 秒。Henry 已确认完整播放及移除旧占位字幕，覆盖指导文档的旧时长；旧 18／10 秒只用于缺片源／失败回退。首末帧构图与实际响度需在正式画面中核对，不自动移动玩法相机补偿片源差异。

## Risks / Trade-offs

- [临时 UI 提前出现或等待时背后继续盖章] → 仅接管有效 V05 完成到 FinalStamp 的边界。S02 两路继续原 S03／S04，V05 回调只准备遮罩，实际进入 FinalStamp 才启动自动盖章。组件默认关闭，现有 PostOffice 实例开启；关闭 `Enable Temporary Exit` 后继续原最终盖章。
- [街区在普通 Player 中没有背包／信件，或构建不含目标场景] → 加入启用的街区构建场景，点击时检查可加载性并调用既有 `DistrictDeliverySession.EnterFromS06`，不依赖仅 Editor／Development Build 才执行的独立演示重开。

- [旧占位计时提前截断正式片、重复叠字幕或视频声被环境静音一起停止] → 以自然结束触发后续流程，正式画面期间隐藏占位 UI，片内音轨使用独立源；环境暂停只处理原邮局源。
- [重开时旧解码回调推进新局或释放新资源] → 使用每次运行句柄并在释放／回调中核对当前持有，取消与自然结束分别处理。

- [S01 结束后 S02 缺少房间声，或坐站切换重启循环] → S02 根据阶段入口持有房间播放，不按每封信或玩家坐姿启动／停止；V02 暂停后在 Choice 续播，离开 S02、取消或禁用时释放并清自己的暂停状态。

- [办公室灯光会让材质比贴图显暗] → 在 Unity Scene／Game 视角按坐姿与傍晚、星期光照核对，优先提高 RETURN 蓝色亮度，不只看 Inspector 色块。
- [RETURN 原印刷前板仍显粉色] → 仅对 RETURN 第二材质槽使用沿用原图集的独立蓝色标签材质；核对四个类别文字可读，其他三框的标签材质不变。
- [将新材质误赋给共享 Prefab 或其他篮] → 只在 `PostOffice` 场景实例上赋值；对比 HOLD／DELIVER 的材质引用和渲染结果，检查其它使用原材质的物件未变化。
- [章侧文字太小、被网格挡住或与邻章重叠] → 从 S01 默认坐姿按实际 Game 分辨率核对四词；逐一微调文字子对象的本地姿态和字号，确认字样固定在各自章侧。
- [新文字遮挡点章或在盖章动画中留在桌上] → 文字子对象不加 Collider／Raycast Target；保持在章根对象下，并在选中、手动／自动盖章中核对跟随与点击。
- [教程提示泄漏到第三至第五封或 H3] → 将信件范围判断限于独立 S01 会话的前两封，并逐条区分操作教程与错误反馈；不在通用 `ShowStatus` 上全局过滤。
- [旧入篮提示遮住下一阶段文案] → 正确入篮时缩短旧提示，第五封后时间字幕随阶段切换接管，取消的 Keep sorting 不再出现。
- [盖章和入篮声提前或重复] → 只在原动画接触点发声，区分直接篮入口与已发声的动画入口，不在计数后再补一次；自动动作共用同一动画音效。
- [翻面每帧触发或点击即发声] → 按每个实际翻转手势设置一次性标记，角度越过小阈值后发声。
- [视频／Restart 残留环境和旧音效] → 三路专用源只由本组件控制，V01 暂停房间并清理短音，播放和淡出期间不触发新声；重开清声音及暂停标记，S01 结束淡出。每段音量可在 Inspector 调整；最终响度与循环接缝由 Henry／Sound Designer 手动试听。
- [纸鹤落地声被紧接的 V01 截断] → 接触后等待当前 LETTER_DROP 片段时长再切视频，现片段约 0.3 秒；无音频时直接继续，回桌不补播。
- [渐显参数被误用于其他转场或改变自动工作计时] → 仅在非留下路线的 S02 入口现有遮罩更新中应用两个时长字段；工作开始时刻和阶段完成判断沿用原实现。Restart／取消仍通过现有 SetCover(false) 清理遮罩。

## Migration Plan

先在非 Play 状态确认目标场景已按 Perforce 规则 checkout，再新增三份材质及 `.meta`，赋给场景实例，并在四个章根对象下配置文字子对象后保存。字幕调整只修改已 checkout 的 `S1OpeningController.cs`；若需要撤回本项，恢复这两只框原来的材质引用及 RETURN 原标签材质引用、移除新增的章侧文字子对象和不再被使用的材质资产，并撤回本次字幕触发条件；不迁移存档或分信状态。

本批声音先更新已确认规划，再编辑已 checkout 的 S1 控制器并新增音频组件及幂等 Editor 配置工具。Henry 于 2026-10-05 明确授权本轮编译、导入和场景挂载；在非 Play 状态引用现有八段录音和五路 Mixer，保存 PostOffice。撤回时移除本批音频子对象、控制器的音频引用和调用即可，不迁移信件状态，不删除录音。编译与静态绑定核对不等于已完成听感验收。

随后 V01 暂停与纸鹤落地声修订只修改现有控制器和音频脚本，沿用已保存的场景引用，无需重新挂载。本次只做静态核对，未主动进行 Unity 编译、Play 或自动测试；初次接入的编译记录不作为这次修订的编译证据。

2026-10-05 傍晚渐显修订按 Henry 授权 checkout 现有 `PostOfficeS02Controller.cs` 后实施，复用现有遮罩和字幕引用，不保存场景、不新增资源。仅做代码差异和 OpenSpec 静态核对，实际节奏由 Henry 在 Unity 验收；撤回这项时恢复原 0.25 秒透明度公式并移除两项时长字段即可。

2026-10-05 S02 房间声修订复用已开单的 `PostOfficeS02Controller.cs`、`S1AudioFeedback.cs` 与声音说明。若撤回，只移除 S02 对环境播放／倍率的接管方法和调用，并移除音频组件的运行时倍率 API；不改变已有场景引用、基础音量、原 wav 或 H3 分支。验收覆盖同地点持续播放、起身等待、留下／跟随两路、Restart 与原 V01 全静音。

## 2026-10-08 临时 playtest 接缝

这是 Henry 确认的展示覆盖，最新触发点为 **V05 完整结束后、最终盖章开始前**。S02 两路正常续接 S03／V04 与 S04，再以原英文试玩入口接到 S06 出口之后的街区投递演示。第 19 项保留旧 S02 截止点的历史验收，第 21 项记录本次移动；原主线和暂停 H3 待办仍分别记录。

19. **将可选接管移至 V05 完成边界。** `PostOfficeChapterOneController.TryCompletePhase` 只在当前阶段为 V05、下一阶段为 FinalStamp 时询问 `PlaytestExitRequested` 处理器，替代原 S02 专用事件。无人接管时沿用原 Enter；有人接管时保留 V05 的 generation／serial 票据，不进入最终盖章／黑幕。S02 跟随与留下完成直接沿原阶段图进入 S03／V04，S04 星期与 V05 自身时长保留。
20. **复用临时组件的结束卡。** 继续使用已有 `PostOfficePlaytestExit`；场景对象保留旧名称 `H3 Chapter Flow/Playtest S02 to Street`，实际触发按阶段票据判断。默认关闭的 `enableTemporaryExit` 在现有实例中开启。订阅新的可选出口事件，只接受有效 V05 票据；首次接管仍创建一套 Overlay Canvas，显示原英文标题、街区说明和按钮。输入锁阻止旧场景移动／环顾／交互，鼠标释放供点击；重复完成不重复创建。取消／Restart／禁用清理自身 UI 和控制持有，等待卡上关开关后继续原 FinalStamp。
21. **用现有街区接口直接切换。** 按钮核对当前票据、等待状态和目标可加载性，防止重复提交；通过 `DistrictDeliverySession.EnterFromS06` 初始化背包和已有信件，再用 `SceneManager.LoadScene("CompactDistrict_dev", LoadSceneMode.Single)` 直接切场景。使用同步单次加载，避免不可取消的后台加载与 Restart 竞争；加载失败保留结束卡和可重试按钮并显示英文错误。旧场景正常卸载时由原组件清理音源，街区按原逻辑获取输入与光标。
22. **保留现有挂载与构建条目。** 已有 PostOffice 实例和启用的 `CompactDistrict_dev` 构建条目继续复用，本次不新增对象、资源或保存场景。Kx、共用实现、Build Profile 与 Package 保留；本轮不构建 Player。
23. **避免在 V05 遮挡下提前开始最终盖章。** 原 `PostOfficeFinaleController` 的 BeforeReveal 会调用 BeginAutomaticDesk，协程不受操作输入锁暂停。改为 V05 回调只显示已有遮罩，完成后直接交由有效阶段推进；进入 FinalStamp 的现有逻辑在首个可见帧前准备环境／信件并启动一次自动盖章。临时出口接管时不进入 FinalStamp，也不启动其工作；等待卡上关开关与开关自始关闭两种路径均恢复原一次盖章和黑幕结尾。

测试后在非 Play 状态取消该组件的 `Enable Temporary Exit` 并保存 PostOffice，即恢复 V05→FinalStamp→Blackout 原结尾；S02→S03 始终正常续接。可保留街区构建条目。以后彻底移除临时组件／接口另按 P4 删除授权处理。本轮专项验证 S02 两路续接、V05 完整自然播放后出卡、等待时无盖章、真实点击进入街区、Restart／旧票据和开关关闭；V00／S01 长流程不重复验证。


## V02 故事板呈现

2026-10-08，Henry 已确认四份修订、受控文件 checkout／新增 Add，以及本轮 Unity 编译、资源创建、保存场景和专项 Play 验证。用户最新英文稿为本段文字依据，动作由六张原图表达。

- 新增邮局专用 `PostOfficeStoryboardTimeline` 数据资产，保存有序图段和源图片比例。图片选择使用同一 `SharedSequencePresenter.Elapsed`，不另启计时器；断帧也按当前绝对时间直接选择正确图段。缺图、无效窗口或未绑定时回退现有编号呈现。
- 现有 S02 控制器只补可选故事板呈现引用、V02 的隐藏／还原和清理；共用呈现器、章节图、Kx 实现、S01 正式视频、原音频 API 不改。依旧由原有效完成事件进入 Choice；Restart／取消／禁用清理自身 UI，后续 V03／V04 恢复原共用呈现元素。
- 画面使用现有 Canvas 下的 RawImage 和 AspectRatioFitter；按源 PNG 比例 Fit In Parent，留出下方对白区。原 PNG／Importer 不修改，不用导入后 NPOT 缩放尺寸误判源图比例。信封原图的空白标签用小号 `NO KNOWN ADDRESS` 文字叠层补齐，替代旧大号道具方框；其他文字均在图片下方。
- 图段：01 0–5.5，02 5.5–15.5，03 15.5–16.8，04 16.8–20，05 20–23.5，06 23.5–25 秒。十句对白分别为 0.6–1.8、1.9–2.7、2.8–5.3、5.7–10、10.1–12.1、12.2–13.3、13.4–15.5、16.8–18.5、18.8–19.7、20.6–22.7 秒。原 DLG_S02_01–10 英文值以用户原句更新并标说话者；其他键与中文表保持本轮起点。
- V02 邮局声全暂停、无新 VO／音效／音乐，片尾沿用零淡出：第 06 张留到 25 秒，原 BeforeReveal 准备开门和 DoorView 后直切 Choice。手绘与 3D 不能逐像素相同，Henry 已接受此占位限制；正式片仍需同机位首末帧制作。不给玩家增加点图、跳过或选择按钮。
- 新增幂等 Editor 工具，仅对已 checkout 的目标资源／PostOffice 保存；生成一份轨道和专用显示子对象，重复配置不重复创建。配置完成后逐图核对、自然播放 25 秒、字幕阅读／门口输入及重开清理；测试记录与截图存在本地 Library，不运行 Player 构建。

## V03 故事板呈现

2026-10-08，Henry 确认本轮四份规划、控制器 checkout／新增 Add，以及 Unity 编译、资源创建／场景保存和 V03 专项 Play 验证。完整 script 明确无对白，故不在图下增加动作说明、对白、旁白或 VO。

- 复用既有 `PostOfficeStoryboardTimeline`，新建 `V03Storyboard.asset`，sequenceId 为 V03。窗口依次为 01 0～2、02 2～6、03 6～10、04 10～15、05 15～20 秒。01 实际是邮局空桌，按 Henry 已确认方案作短过渡；后四张表达临时住宅、见居民、看信和挥手。此为对旧镜头表细分节奏的已批准覆盖，总长 20 秒及 18～20 秒渐隐保留。
- `PostOfficeChapterVideoController` 增加可选 V03 时间轨与 RawImage 引用，以同一个 presenter.Elapsed 选图。进入 V03 且轨道完整时，保存并隐藏本次共用 title／subtitle／progress／still 的 activeSelf；图片全屏 Fit In Parent，按源 PNG 比例显示，不修改 Importer。无对白因此不用 V02 的下方对白留白与信封标签。
- 共用呈现器只对自己已知组件设置 alpha，不能假设新增 RawImage 自动继承渐隐；V03 图片单独按原 duration／fadeOutSeconds 计算 alpha，最后两秒在现有黑色 bridge 前渐隐。共用呈现器和 V03.asset 不改，原输入锁与时间轴推进保持。
- 自然完成在进入 V04 前清理图片并还原保存的共用元素；取消、Restart、禁用、开发预览切段走同样的自身清理。V03 批次保留 V04 当时的字幕和道具，后续 V04 批次按下节新稿替换；原环境准备、55 秒与渐隐保持。留下分支不会启动 V03 图片。缺失／无效轨道或显示引用直接保留原编号占位，不推进假完成。
- 新增幂等 `V03StoryboardSetup`，仅创建一份新轨道与现有 panel 下的一个 V03 图片子对象，并保存已 checkout 的 PostOffice；重复配置复用同一对象。沿用原图，不改 V02、本地化、Kx、共享源码、Build Settings 或暂停 H3 tasks。
- 授权验证只覆盖新呈现与接缝：20 秒自然播放、各图边界、等比布局和末图渐隐、Follow／Stay 到 V04、首／中／末图 Restart、取消／禁用、缺资源回退及重复进入。证据留在 Library；原最终响度试听任务 6.2 仍待人工确认，不构建 Player。

## V04 Dinner 故事板与新稿

2026-10-09，Henry 确认本轮四份规划、V04Captions checkout／新增 Add，以及 Unity 编译、资源创建／场景保存和专项 Play 验证。使用已交付的十张静图，不创建 V07 或新音轨。

- 复用 `PostOfficeStoryboardTimeline`，新建 `V04Storyboard.asset`。01～10 时间窗为 0～4、4～7、7～12、12～14、14～17、17～25、25～42、42～48、48～50、50～55 秒；沿用 `V04.asset` 的 55 秒、53～55 秒渐隐和同一个 presenter.Elapsed，不建立额外计时器。
- 控制器为 V04 增加可选轨道、RawImage 和 viewport 引用，复用 V03 的隐藏／还原与取消清理。V04 图片等比完整显示在上部约 78% 画面，下面用原专用 caption 显示英文。使用源 PNG 宽高而非可能改变比例的导入尺寸；原图及 Importer 不改。
- 十五句对白窗口为 4.2～6.5、7.1～8.6、8.8～10.1、10.3～11.8、19.8～21.4、21.6～24.8、25.2～26.2、26.4～27.2、27.4～28.6、28.8～34.6、34.8～36.8、37～39.2、39.6～42、42.4～45.5、45.8～47.2 秒。仅修改 DLG_S03_01～15 的英文值，采用 Henry 原句并标 Bodhi／Emilia；中文和其他键保持。
- 图 06 的 17～19.5 秒在下方显示 `The blue house past the old breakwater`；图 10 的 50～55 秒显示 `Sunday. Drag Bodhi along if I have to.`。地址／便条与对白窗口不重叠，使用同一 caption 阅读区，不叠旧道具方框；没有轨道／图片引用时仍用原道具框和新稿占位回退。
- 有效播放隐藏共用 title／subtitle／progress／still，图片和字幕独立按原渐隐计算 alpha；无对白停顿不显示动作说明。自然结束、Restart、取消、禁用、开发预览切段清空纹理和文字、隐藏自身 viewport，并还原保存的共用元素。V03 原五图、无对白与全屏布局保留。
- V04 的 BeforeReveal 继续在遮挡下准备 S04 当前所选五封信及坐姿／环境；同一纸鹤保持原桌边位置。两路入口、输入持有、有效票据、临时 V05 出口和暂停 H3 tasks 不变。V07 复用同机位／光照／饺子、酱、杯、外套和单只袜子的要求写入素材说明；本轮不伪称已制作后续场景。
- 新增幂等 `V04StoryboardSetup`，只保存新轨道、已 checkout 的 V04Captions 和 PostOffice；配置字幕区域并绑定引用，重复配置不重复创建。专项 Play 自然观察 55 秒、十图和十五句／两道具、16:9 与较窄画幅、两路入口与 S04 准备、清理与回退，并复核 V03。证据留在 Library，不构建 Player；6.2 人工声音试听仍待确认。

## V05 Saturday night 故事板与新稿

2026-10-09，Henry 确认本节四份规划、V05Captions checkout／新增 Add，以及 Unity 编译、资源创建／场景保存和专项 Play 验证。十一张交付图中的 10／11 为 V05 之后的最终盖章画面，本轮采用 01～09 九张，不插入提前盖章。

- 新建 `V05Storyboard.asset`，复用现有 `PostOfficeStoryboardTimeline`。图顺序为 01／02／03／04／06／05／07／08／09，窗口为 0～6、6～9、9～12、12～13、13～14、14～17.5、17.5～22.5、22.5～26.5、26.5～30 秒。图 05 的 14～15 秒留无对白目光，15 秒后接文件问题。三次各一秒的时钟→桌子→Emilia 节奏严格保留，总长 30 秒且不渐隐。
- `PostOfficeFinaleController` 增加可选轨道／RawImage／viewport，使用同一个 presenter.Elapsed。完整资源时保存并隐藏共用 title／subtitle／progress／still，将等比源图放在上部约 78% 画面，原 videoCaption 放在下方。缺轨道／图片／显示引用保持原编号占位及新稿；共用呈现器和此前 V02／V03／V04 控制器不改。
- 十一句对白窗口为 3～4.3、4.5～5.8、6.1～7.3、7.5～8.8、9.8～11.4、15.1～17.3、17.7～18.5、18.7～20.1、20.3～22.3、22.7～24.5、25.1～26.1 秒。DLG_S04_01～11 英文逐句采用 Henry 新稿并标说话者，留言 DLG_S04_VM、其他键和中文表保持。V05Captions 原三条 shot beat 保留为 12～13 SHOT_CLOCK、13～14 SHOT_DESK、14～15 SHOT_EMILIA，不把这些制作键显示成动作字幕。
- 原 30 秒／fadeOutSeconds 0、BeforeReveal 的 ShowCover、阶段票据和输入持有保留。自然完成先清空自身图片和字幕、恢复共用元素，再调用原 TryCompletePhase。试玩开关开启时满 30 秒显示原结束卡，等待不盖章；从始关闭或卡上关闭时仍进入原 FinalStamp 之后的黑幕。Restart／取消／禁用／预览快进清理本次 viewport、纹理、隐藏记录，旧运行不推进新局。
- 新增幂等 `V05StoryboardSetup`：读取原 PNG 源宽高，创建一份轨道及 panel 下的专用 viewport／Frame，配置原字幕区域，保存新轨道、已 checkout 的字幕资产与 PostOffice；重复配置复用同一对象。原图、Importer、V05 序列资产、试玩脚本和 Build Settings 保持。
- 静图体现三个视线方向，不宣称已制作连续镜头运动或 Scene 8 的复拍。Scene 8 后续需按此三次一秒节奏和正式机位实现 gate／Noah 的对应；10／11 留给 S04.3 素材制作。沿用现有声音生命周期，本轮不补未交付音轨。
- 授权专项验证自然 30 秒、九图／十一句、目光与关门末帧、16:9／较窄布局、片尾卡片与关闭开关原结尾、Restart／取消／禁用／缺资源／重复进入，并复核 V04。证据留在 Library，不构建 Player；H3 tasks 暂缓，6.2 主观声音试听保留。

## 两位坐姿工作同事（2026-10-23）

Henry 已确认重新开启本 change、以下规划及实施，并授权新增文件 Add、Unity 编译、资源创建、场景保存和专项 Play。两位新同事只覆盖 S01／S02，进入 S04 前隐藏，保留原 S04 周事件同事。

- 复用 `S1 Opening/NPCs` 下两位 POLYGON 角色的现有骨骼。新增两份可在 Animation 窗口编辑的原生骨骼关键帧 `.anim`，各约 4.8／6 秒，以不同初始进度循环。动作包含固定坐姿、桌面手部小幅工作、呼吸与轻微点头，不创建角色位移曲线。
- 在 NPCs 父对象使用 Animation 播放两个独立混合子树；只在这两个场景实例停用原空 Animator 并关闭根运动，不修改源 prefab、Avatar、FBX。按当前桌椅实测高度布置骨盆、膝盖、脚和手，人物根在循环中固定，不移动家具或碰撞。
- 独立 `PostOfficeAmbientWorkers` 监听原章节阶段事件：S01Opening、S01StandaloneComplete、S02Evening、V02、Choice、S02Stay 显示并播放；V03／V04／S04 及后续隐藏。暂停随 Time.timeScale 停止，恢复续播；Restart 重新开始各自循环，取消／禁用停止并清理订阅。视频保留原遮挡和声音，不新增交互或音效。
- Editor 配置工具幂等创建新动画资源并挂载到已 checkout 的 PostOffice。验证坐姿／桌面位置、自然循环、节奏差异、固定根、暂停、阶段显隐与 Restart；证据保存在实际 Library，提交由 Henry 执行，不构建 Player。

## 邮局临时开发跳过视频（2026-10-23）

Henry 已确认重新开启本 change 并实施本节，授权本轮目标文件 checkout、新增 Add、结束 Play、编译、资源挂载／场景保存和专项 Play。覆盖邮局 V00～V05，H3 其余任务继续暂缓。

- 新增独立 `PostOfficeDevelopmentVideoSkip` 和 `Enable Development Skip` 开关。仅 Editor／Development Build 且开关开启、当前有效视频播放时显示右上角 `Skip video (DEV)`；使用现有字体与 uGUI，新 Canvas 只让按钮区域接收射线。普通正式包不可见且入口无效，不改 Build Settings。
- S01 局部暴露当前视频标识与受当前序列／generation 保护的跳过请求；正式片源通过 S1VideoPlayback 的显式入口停止片内音轨、保留当前画面并结束解码等待，再沿原协程完成回调及 V01 的 1.5 秒渐隐／桌面准备。缺片／失败占位也能跳过，跳过不作为 Cancel 或解码失败。
- V02～V05 复用章节有效票据和现有 SharedSequencePresenter.AdvanceClock，让原 BeforeReveal／Completed 回调执行；不直接切换章节，不改变共用播放器或 Kx 逻辑。V04 仍准备完整 S04 桌面，V05 仍只到试玩结束卡或原结尾。
- 按钮出现时用现有 PlayerControlGate 的 Free 光标租约，不解锁玩家移动或世界交互；点击消费当前输入，防止点穿。每段视频、generation 与按压建立关联，重复点击、按住跨视频、Restart 后旧松手不能跳下一段。非视频、暂停、关闭开关、取消或禁用时隐藏按钮并清理光标租约。
- 幂等 Editor 工具只在原 S1 Opening 根挂载组件并绑定现有 opening／chapter；界面仅运行时创建。专项验证六个视频的跳过、关闭开关后正常结束、V00／V01 真实片源与缺片回退、V01／V04／V05 接缝、重复点击和 Restart；证据仅放实际 Library。

## 盖章后单击送信（2026-10-23）

Henry 已确认本轮四份规划及实施，继续在本 change 追加；允许 Unity 编译和 S01／S04 专项 Play。脚本与规划保持 checkout，无新增资源、场景修改或文件 Add。

- 已盖章当前信的 Activate 入口改为调用现有 TryDropDeskLetter，并从当前信类别获取目标篮；未盖章仍进入原拿起／查看流程。沿用原 CaptureLetter、拿起声、PlacingLetter、飞至箱口后下落、入篮声和完成回调，不增加鼠标松手步骤。
- 删除仅用于把已盖章信拖入篮的专用模式、屏幕拖拽偏移与输入处理，保留阅读期间的翻面拖动。入篮协程统一为当前单击送信入口使用；外部 H3 共用 API 保留签名。
- 飞行中维持原 PlacingLetter，重复点信／章／篮不再进入 Activate；落篮声音只在接触时播放一次，完成计数只在动画结束回调提交一次。Restart／禁用／取消仍由原停止协程与回位逻辑清理。
- 前两封盖章完成、再次点已处理章或闲置时统一提示 `Click the stamped letter to send it to its basket.`；入篮后沿原短收尾清除。第三封起和 S04 不显示操作教程；错章与其他叙事文字不改，已取消的追加阶段不显示 Keep sorting。S01 自动三封、S02 自动工作及原篮子直接点击入口保持。
- 验收实际信件点击、四种类别飞行落点、每封只完成一次、前两封／后续文本、未盖章查看、S04 共用桌面和动作中 Restart；证据仅在 Library，不保存场景，不构建 Player。

## 新版篮子与印章碰撞适配（2026-10-23）

Henry 已确认重新开启并实施，允许本轮保存场景及 S01／S02／S04 专项 Play。场景和四份规划保持 checkout，无新增资源或编译需求。

- 四个旧 Basket Hotspot 的世界中心约高出新箱体中心 6～7 cm，部分平面范围也偏移。按现有 `box2/boxempty`～`boxempty (3)` 的实际可见网格，结合 `Prop_Note_deliverable`／`hold`／`return`／`undeliverable` 标签确认分类，排除隐藏 Hotspot Renderer、标签和框内装饰信堆；将真实模型的局部包围盒角点转换到原 Hotspot Collider 局部坐标，仅调整 center／size。保留原 Transform、组件实例、分类、层及 isTrigger。
- 四章的原 Collider 仍跟随新的根位置／旋转，但顶部有少量漏包。按当前 Stamp_Set 下启用的 Ink_Pad／Stamp_Base／Stamp_Handle／Stamp_Neck 几何统一计算局部边界，留小量点击余量，排除 TextMeshPro 标签。只调整现有 Collider.center／size，保留根和子模型的全部摆放与文字。
- 原 AnimateStamp 每次记录当前章位置／旋转并根据可见模型计算接触，原 FlyLetterIntoBasket 使用对应 Collider 的中心和顶面。优先复用现有能力，以实际盖章接触／回位及飞入新箱口的专项验证确认，不因摆放变化重新配置分类、改交互或写入固定坐标。
- live Editor 中修改已 checkout 的场景、保留 Undo。先记录完整场景与保护文件，再只保存本轮八个碰撞体的调整；测试期间的计数、位移、声音和临时对象不得写入场景。验证实际点击、四种章／篮、S01／S02 自动工作、S04 手动桌面、重复输入及 Restart；证据只放实际 Library，不构建 Player。

## S01 五封短流程（2026-10-23）

Henry 已确认所选贴图对应 L01（Blue／CLOSE）、L02（DELIVER）、L03（RETURN）、L05（CLOSE）、L08（HOLD），授权五份文件 checkout、编译、场景同步／保存和 EditMode／专项 Play。本节覆盖旧五封加三封追加、二十秒计时、三封操作教程的要求。

- S1RunState 的手动作者数统一为五，保留三封自动演出。所有五封均正确盖章并入篮才发出原 TutorialCompleted 边界并立即进入 BeginTimeCard；状态层也禁止提前启动自动阶段。教程显示数量独立为二，不把显示教程结束当成完成手动工作。
- 删除追加信的状态、计时、打乱、重排和 Keep sorting 入口。五封按 Inspector 的选定顺序，ID／类别／front／back／archive 不改；常量范围、初始化校验及默认内容与所选五封一致，不再假设连续 L01～L08。
- live Editor 将现有选中模型按五个贴图槽重排并同步数据、交互索引；移除原 L04／L06／L07 的场景信件对象，保留源资产和所选信的子模型／碰撞／材质。五封信使用原信堆的前五个位置形成紧凑信堆，其余场景美术、八个已校准章／篮碰撞不动。
- 自动模型使用最后三个手动信的原信堆槽位作独立运行时克隆，贴图／类别仍复用选中组的前三项。五封完成后桌面无手动信，纸鹤落在原信堆位置；原平滑相机回正、纸鹤声音、V01、遮挡准备、三次时间与自动飞篮保持。
- PostOfficeMailDeck 的验证和周工作排列使用相同五封作者数据，PostOfficeAutomaticWork 的索引范围统一为 0～4。S02 的三封自动、留下工作、最终一章和 S04 的共用手动信组仍走原接口、时长及回调；不修改 H3／Kx 章节控制器或周事件。
- 验证前两封及反复打开提示、第三封起无教程；在 0／2／4 封完成时等待超过旧二十秒阈值不推进，第五封盖章但未入篮也不推进；正确入篮只推进一次。复核无额外信／重复内容、ID／材质／类别对应、纸鹤与 V01 后三封自动、S02／S04 接入及 Restart。证据仅写 Library，不构建 Player。
