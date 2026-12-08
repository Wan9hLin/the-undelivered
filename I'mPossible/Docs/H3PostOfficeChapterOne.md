# H3 第一章：分批实施与验证

## 2026-11-03 S04当前规则

`refine-postoffice-chapter-one-experience`第15批采用49秒自动蒙太奇：Mon 0–8／Tue 8–20／Wed 20–29／Thu 29–39／Fri 39–49秒。五天持续自动盖章飞篮，Mon／Fri固定桌面，Tue看同事交谈和两人离场后回桌，Wed雷暴预留时点转窗，Thu笑声预留时点抬头左右寻找后回桌；右键不抢控。39秒手机震动、41秒通知，点阅不暂停自动工作，49秒接现有周六晚／正式V05与已完成H4。当前配置、操作与验收见 [S04自动蒙太奇](H3S04AutomaticMontage.md)。

以下2026-10-29及更早段落是H3归档时的历史快照，38秒、手动每日四封、主动观察及旧视频／临时出口描述不覆盖后续体验change和H4的现行交付。

## 2026-10-29 当前交付与复验入口

**H3已完成85/85，并于2026-10-29归档。** 原八项已全部恢复并完成：23/23既有邮件状态EditMode、八组841条Play检查通过。自然两路与定向夹具分别记录；唯一运行资源修复为周四事件22.4–25.4秒，整周仍约38秒。已回写DevPlan，下一项H4未开始；归档文件已开单，P4提交待Henry审核执行。

本节是当前行为与交接入口；以下各日期段落保留分批历史，其中“八封／E／拖拽／注视手机／静音占位／原八项暂缓”等按当时日期理解，不能覆盖本节和本 change 的现行规格。完整验收结果、方法差异及具体断言见 `Library/CodexH3FinalAcceptance_20261029/verification.md`；可审核的测试索引也回写在 `openspec/changes/archive/2026-10-29-implement-h3-postoffice-chapter-one/tasks.md` 第33节。Library证据为本机运行记录，不自动加入Perforce。

| 故事位置 | 现行可玩流程与观察点 |
| --- | --- |
| S01出口 | 正式V00后五封L01／L02／L03／L05／L08，仅前两封教程；打开后可立即鼠标点外关闭，正确章单击落印，点击已盖章信飞入篮，篮子点击无效。全部五封入篮才进8:43／纸鹤／正式V01；自动三封9:16→10:48→12:03。完整黑框从V01延续至5:47和V02接管。 |
| S02傍晚与身体选择 | 5:47自动工作约10秒、回正约1秒、停留约0.8秒后播25秒V02故事板。V02下预摆不可交互三封，初始坐姿15秒默认Stay，WASD起身即取消计时；站姿长期不选继续等待。实际走向门Follow，准星瞄准椅子／桌面中央工作区左键坐回Stay，E不再坐回。 |
| S02分支／S03晚餐 | Follow独有20秒无对白V03故事板；Stay继续工作15秒，第5秒仅手机通知，点击才拿起读原消息，点开停震，X／外部关闭后不可重开，忽略／不关闭不阻塞。两路各只汇入一次55秒V04故事板；蓝屋地址在17–19.5秒，便条在50–55秒。 |
| S04星期蒙太奇 | 原约38秒时钟；周一首帧黑底、四次约2秒跨日转场，亮后无常驻星期。黑底内回正到S01当前26°，每天恢复L02／L03／L05／L08四封未处理信、计数归零并洗牌，同日耗尽不补。无分信操作教程，错章反馈与S01同位置／字体。 |
| S04周边与手机 | 周一／三／四两位坐姿同事，周二交谈及通路离场，周五离场。仅周三雨景／冷暗光／两束阳光隐藏，周四恢复。周四空走廊／笑声预留改为22.4–25.4秒，保留3秒和38秒出口，亮场后能观察超过2秒。周五28–30秒震动、30秒来信；点击手机才读原留言，忽略或不关仍按时进入V05。 |
| V05与两种出口 | 30秒V05故事板完整结束后，临时试玩开关开：等待点击卡片进入CompactDistrict_dev；关：原单封L01正确自动落印约3秒、黑屏约1秒、一次章节完成通知。临时桥接不代表正式S05／S06已实现。 |

归档位置：openspec/changes/archive/2026-10-29-implement-h3-postoffice-chapter-one/，六份原文件内容完整保留；主规格postoffice-chapter-one-flow及postoffice-s1-opening已同步。后续替换正式视频、添加声音另起change；本轮归档只处理文档与Perforce跟踪，验收阶段的Library报告作为历史快照保留。

### 文件归属与已有能力复用

| 文件／目录 | 职责 |
| --- | --- |
| `Assets/Scripts/PostOffice/H3/PostOfficeChapterOneController.cs`、`PostOfficeChapterOneConfig.cs` | 同局阶段所有者、Generation票据、一次分支／完成、连续／独立S01入口；config是控制器内序列化配置。 |
| `PostOfficePlayerModeAdapter.cs`、`PostOfficeS02Choice.cs`、`PostOfficeDoorPresentation.cs`、`PostOfficeS02Controller.cs` | 原相机与Kx公开Player适配，坐站／门与工作区选择、傍晚／预摆信／回正／停留。未复制或修改Kx站立控制逻辑。 |
| `PostOfficeChapterVideoController.cs`、`PostOfficeFinaleController.cs`、`PostOfficeCaptionTimeline.cs`、`PostOfficeStoryboardTimeline.cs` | V03／V04、V05／原最终落印与遮罩、字幕／故事板绝对时间轴、长帧与重开清理。 |
| `PostOfficeWeekController.cs`、`PostOfficeWeekTimeline.cs`、`PostOfficeWeekDayTransition.cs`、`PostOfficeWeekEnvironment.cs`、`PostOfficeWeekCoworkers.cs` | 38秒周时钟、日期／事件／观察、每日信组与回正、雨天状态、真实同事循环与路线。 |
| `PostOfficeS02PhoneMessage.cs`、`PostOfficeS04PhoneMessage.cs` | 两个阶段独立手机实例／拿放／点阅／关闭，与分信互斥且不阻塞原时钟。 |
| `PostOfficePlaytestExit.cs`、`PostOfficeWalkMotion.cs` | 临时V05后街区卡；邮局站立步行镜头／脚步。 |
| `Assets/PostOffice/H3/` | V02～V05的Sequence／Captions／Storyboard配置和S04WeekTimeline。当前本轮唯一运行资源更改是THU起止两值：22.4／25.4。 |
| `Assets/Editor/PostOffice/H3*.cs` | 各阶段已有配置菜单和开发Inspector。正式PostOffice已挂载，不必为本轮重复创建对象或执行全部配置菜单。 |
| `Assets/Scripts/PostOffice/Common/`与`S1/S1OpeningController.cs` | H3复用现有桌面动画和有限邮件状态，S04四封独立消费，S01计数不被改写；既有读信／盖章／飞篮、材质和声音由同一实现消费。 |
| `Assets/Scenes/PostOffice.unity`、`Assets/Resources/Localization/en.json`／`zh.json` | 已有场景引用与本地化资源，本轮保持；不改CompactDistrict场景、Kx或Shared逻辑。 |

H1的控制锁／序列／会话接口，已归档`refine-postoffice-experience`交付的五封信、鼠标交互、音频、真实V00／V01、V02～V05故事板和其他邮局美术优化均为复用，并非本轮重新制作。原完整文件路径清单在本机 `Library/CodexH3FinalAcceptance_20261029/handoff-file-inventory.txt`。早期挂载细节见本文件后文及H3Foundation／分阶段交接文件；遇旧行为描述以本节和现行spec为准。

### Henry再次游玩时的设置

- 打开PostOffice，选中`H3 Chapter Flow`，在Chapter One Controller设`Editor Play Start = From Beginning`从V00开始；选`S04`则每次Play直接从Monday开始。显式Restart仍回V00。保持`config.entryMode = ContinuousChapterOne`验证整章，设`StandaloneS01`验证原独立终点。
- 场景`Playtest S02 to Street`上的PostOfficePlaytestExit：`Enable Temporary Exit = true`看V05后的试玩卡；关闭则验收原最后自动盖章。测试后恢复true，正式H4接缝另做。
- 先完成当前信，再看S04每天黑底回正／收信、周三雨景与周四恢复；第三封起及S04不应再有分信教程，错章仍应有英文反馈。两处手机均可忽略。
- 本轮场景无需手动补挂脚本、GameObject、素材或保存；仅现有S04时间轴资源调整。测试临时更改的入口／语言／开关／GameView／帧率／输入设置会在收尾恢复，最终状态见验收报告。

当前素材交付边界：正式V00／V01和已有邮局交互／环境／玩家脚步已接；V02～V05仍是静图故事板，正式影片、制作级同机位连续性、Emilia笑声／正式对白／留言VO及后续音乐尚需素材制作验收。EN／ZH功能切换不等于最终译稿审校，KO、持久化及全局发布各归后续change。临时进入街区只验入口，不把Kx的任务或第一阶段共同验收自动勾完。下一项为DevPlan H4（S05～S06），本轮不自动开始。
## 2026-10-29 S01末尾至5:47持续黑框

对应GameDesign S01.5→S02.1。第一章连续模式从V01淡出接入完整黑框后，S01自动三封、12:03原两秒文字淡出、原傍晚黑幕／灯光切换及5:47自动工作均保持上下各约8%的完整黑框，不再先收起再展开。后续约1秒回正和默认0.8秒停留继续保持，直到V02全屏接管才清理。原工作期间右键与回正后的转头锁、字幕／信件时序均保持。

独立S01模式仍按原末尾窗口收框并显示终点页；取消／Restart／禁用或S02启动失败会清理，不留给Choice／Stay／S04。无需挂载或保存场景。手动核对：看12:03末尾接5:47，字幕可以淡出、傍晚画面仍按原黑幕切换，但上下黑边不能缩小或重新长出；保持到V02接管。专项结果见OpenSpec第32批及Library/CodexContinuousWorkFrame_20261029/verification.md，原八项全章待办继续暂缓。

本批编译检查恢复连接后返回up_to_date、0错误／0警告，89项专项Play检查通过。连续模式1655个自动分信／傍晚绘制采样全部满框，12:03末尾与5:47截图上下黑边像素均为黑色；原字幕淡出、两段实际右键、回正锁、0.8秒停留、V02接管及Choice无残留均已核对。独立S01实际新局保留收框和结束页。前置与独立回归使用加速和开发视频跳过，主自动段及傍晚使用1倍／临时60FPS，不代替原八项整章验收。H3当前77/85，已退出Play并恢复原FromBeginning、4K、帧率与输入，场景未修改／保存，本轮未提交。

## 2026-10-29 V01黑框连续接入自动分信

对应GameDesign S01.5：正式V01淡出露出办公室前，在原桌面准备回调中预置上下各屏高约8%的完整黑框；视频结束后自动三封直接保持黑框，不再重新渐入。原9:16→10:48→12:03时间与右键环顾保持，正常播放和开发跳过沿用同一交接。末尾收框和S02入口按第32批改为连续保持，仅独立S01仍收框；回正后0.8秒停留保持，无需挂脚本、新资源或保存场景。

手动核对：玩到V01最后，观察视频淡出与自动分信开头，黑框应连贯保留，不先消失再展开；按住右键仍可环顾。连续模式12:03至5:47按第32批保持黑框，独立模式仍收框；Restart后V00／手动信无旧黑框。第31批入口证据见Library/CodexV01FrameContinuity_20261029/verification.md，原八项全章待办继续暂缓。

该批编译0错误／0警告，最终85项专项Play检查通过；正式V01自然播到第361帧及实际开发跳过均覆盖，淡出截图像素验证上下黑边为不透明黑色，自动开始恢复原UI层级。原自动段在验证60FPS下自然实测约15.583秒，当时收框／右键／Restart及S02渐入正常，收／展开现已由第32批覆盖。首次无限帧验证曾触发既有视频解码停滞回退，保留记录；限帧只用于验证，未修改播放器或正式帧率设置，结束已恢复-1。当时H3为75/83，场景未改／未保存，已退出Play并恢复原FromBeginning、4K及输入设置；该批未提交。

## 2026-10-29 S02回正后停留

对应GameDesign S02.1的傍晚5:47→V02。约10秒自动分信及约1秒平滑回正完成后，先在默认座位视角停留约0.8秒，再沿原全屏遮罩接入V02；黑框和Move／Interact／Look占用一直保持到视频接管。工作时仍可环顾，回正及停留时不能转开，暂停或其他Look占用不累计停留。取消／Restart／禁用仍清理同一协程和控制占用，Stay→V04及S01／S04不增加本项停留。

无需挂载或保存场景。以后先退出Play，在H3 Chapter Flow的Post Office S02 Controller组件内，找到S02 to V02 camera transition区域的Evening Camera Settle Seconds；默认0.8秒，调大可延长稳定画面的停留，设0则回到立即接入，Evening Camera Return Seconds仍只控制原回正运动时长。保存场景可保留你自行调整的参数；本轮只使用新字段默认值，不保存场景。

手动核对：正常玩到5:47，转头后等待自动分信结束；镜头应先平滑回正，再保持不动约0.8秒，期间上下黑框一直显示、持续右键不能转开，随后自动出现V02。停留期间暂停应冻结，Restart应直接回V00且之后不被旧停留带回V02。专项方法和结果见OpenSpec第30批及Library/CodexS02ViewSettle_20261029/verification.md；原八项全章待办继续暂缓。

该批编译0错误／0警告，118项专项Play检查通过；排除测试额外Look占用后，完整S02工作至V02实测约11.807秒，几何回正采样到视频的有效停留约0.826秒，符合默认0.8秒及逐帧采样误差。包含暂停／Look接管、持续右键、停留内Restart／禁用及视频后实际W起身。前置使用加速与原开发视频跳过，V02以原绝对时钟完成，不代替全章自然流程。当时H3为73/81；场景未改／未保存，已退出Play并恢复FromBeginning、4K及输入设置，提交由Henry审核执行。

## 2026-10-28 S02傍晚黑框接续至V02

对应GameDesign S02的5:47自动工作→回正镜头→V02。按第32批，初始傍晚直接承接S01 Canvas上下各约屏高8%的完整黑框，取消原约0.6秒展开；整个自动工作和原约1秒回正期间保持，并按上方第30批覆盖新增0.8秒静止停留，直到V02的原全屏入场遮罩已接管后才立即清理。5:47文字保留，工作期间仍可右键环顾，回正及停留期间沿用原转头锁定；原傍晚黑幕、灯光、工作时间及相机比例／FOV不改。

仅S02初始傍晚使用本效果，Choice、留下继续工作和S04不新增黑框。取消／Restart／禁用会清空本阶段持有的黑框，S02未持有时不清除S01的效果；暂停冻结过渡。无需手动挂脚本、新资源或保存场景。手动核对：正常完成S01自动段接到5:47，观察黑框展开、转头和末尾回正，V02出现前黑框不提前收回，视频返回后不残留。专项方法与结果见OpenSpec第29批及Library/CodexS02EveningFrame_20261028/verification.md。

该批编译0错误／0警告，132项专项Play检查通过；当时S02在1倍游戏时间下自动工作加回正实测约11.006秒，尚未添加第30批0.8秒停留；V02／Choice／Stay／S04及取消／Restart／禁用已覆盖。前置手动和部分自动段加速、视频使用原开发跳过或绝对时钟，不代替全章自然流程。当时H3为71/79，原八项待办继续暂缓。九份既有文件Edit，场景未修改／保存，已退出Play并恢复原FromBeginning、4K及输入设置，提交由Henry审核执行。

## 2026-10-28 S01自动分信的电影黑边

对应GameDesign S01.5，V01结束后处理三封自动信（9:16→10:48→12:03）时保持。入口按第31批改为V01淡出前预置完整上下各8%黑框，不再约0.6秒重新展开；按第32批，连续模式末尾保留全高接S02，只有独立S01仍沿原字幕淡出末段约0.6秒收框，不新增等待。当前16:9窗口也会显示黑边，中央可见区域更宽；相机比例／FOV和素材不改。

时间字幕保留，黑边位于其下且不拦截鼠标，玩家仍可按住右键环顾。S01手动／V00／V01、S02留下工作和S04不新增本效果；S02初始傍晚现按上方第29批独立展开并保持至V02。重开／取消／禁用清理，暂停冻结过渡。原S1 Canvas运行时创建一次，无新增资源、Scene配置或手动挂载。

手动核对：完成五封S01并看完或跳过V01，观察完整黑框从淡出连续保持、三个时间字幕与自动分信；按住右键应仍能看周围。连续模式按第32批保持黑框跨过12:03末尾至5:47；独立S01才收框显示终点页。过渡中Restart应立即清空黑边，下一局手动桌面没有黑边。第28批历史证据见Library/CodexS01AutomaticFrame_20261028，入口渐入按第31批覆盖、连续收尾／S02渐入按第32批覆盖，不代替原八项全章验收。该批编译0错误／0警告、126项专项Play通过，自动段自然实测约15.38秒且原等待序列不变，当时H3为69/77。场景文件未改／未保存，已退出Play并恢复原FromBeginning开发起点与窗口设置。

## 2026-10-28 周三雨天与S04视角

对应GameDesign S04.1。PostOffice已挂好PostOfficeWeekEnvironment，无需手动配置或替换美术物件。

- 周三14–21秒：窗外显示已交付Rainy Twilight Overlooking a Cozy Town，主光降至原32%并偏冷，环境光减弱偏冷，保留室内点灯，两个阳光体积光关闭，原雨粒子保持。周四黑幕内恢复原Golden Sunset背景、精确灯光和体积光状态；其余日期保持原环境。
- 两位原坐姿同事在周一／三／四工作，周二交谈／路线和周五离场保持。周四后侧走廊仍无Emilia，未新增声音。
- 五天渐亮前回正到S01记录的开场旋转，当前俯角26°；座位位置保持，共享S02 SeatPose仍是20°。亮场可正常环顾；每日四封重置、手机与约38秒出口保持。

配置在H3 Chapter Flow的PostOfficeWeekEnvironment：Window Background／Rainy Texture／Daylight及两个Sunlight Volumes均已绑定。雨图的导入设置不变；为兼容其NPOT导入，临时子视觉适配原背景显示范围，只有周三显示，退出／取消／Restart释放，不改原背景Transform或共享材质。以后调雨天明暗可在该组件调整Rainy Sun Multiplier、Rainy Sun Tint、Rainy Ambient Tint等参数。配置菜单ImPossible/PostOffice/H3/Configure Wednesday office weather只用于未配置的新副本，当前场景不需重跑。

手动核对：Editor Play Start=S04后Play，周三看向窗外应为雨图、房间更暗偏冷，两位同事坐着工作；周四应恢复原晴天图和光照，同事仍坐着。五天渐亮后桌面角度均与S01一致；雨天Restart不残留雨景。专项证据见Library/CodexH3S04RainyWorkdays_20261028及OpenSpec第27批，不代替原八项全章验收。 最终编译0错误／0警告，137项专项Play检查通过；自然周与原S01／S02／V04接入均已覆盖，H3当前67/75。原3022个物件Transform／显隐保持，原图与导入设置未改，场景已保存且退出Play后干净；Player构建及原八项全章验收未执行。

## 2026-10-28 S04 每日回正与四封信组

本批对应GameDesign **S04.1工作蒙太奇**。无需创建物件、重挂脚本或改模型摆放；正常V04接入和Editor直接S04共用同一实现。

- 每天沿原转场淡黑，在黑底内平滑回到H3既有座位位置及S01开场旋转（当前26°），渐亮前完成并同步环顾基准。转场期间锁住新转头，亮场后从回正位置继续环顾。原0.6秒淡黑／0.6秒黑底／0.8秒渐亮、五个7秒日期窗口和约38秒出口保持。
- 每次跨日全黑时收回打开／翻面／归还中的信，取消未完成落印和送篮，恢复章与信的桌面姿态；旧动作不计作完成，旧按压不操作新信。取消／Restart清理旧回正采样。
- S04每天只含 **S1-L02、L03、L05、L08** 四封，蓝房子信 **S1-L01** 不出现。每到新日期，重置为四封未打开、未盖章信和0/4，重新洗牌且不与上一天完整顺序相同；同一天内不补信。原ID、内容、类别、材质及全局背面已读记录保持，但新一天仍需打开当前信才可盖章。S01五封、S02自动信及最终自动落印保持。
- 错章反馈复用S01的Temporary Status位置／字体／原英文，不再为旧语音正文向上偏移；手机通知与星期界面保持。

手动核对：选Editor Play Start=S04，打开信不关或盖章后不送出，等下一天渐亮，应已回到默认座位、信都在桌面且恢复未处理；每天仍是四封且无L01，顺序与前一天不同。同一天四封用完等待下一天，不立即补信；约38秒仍进入V05。分别在S01和S04打开并放下信后选错章，两处提示位置应一致。Restart仍回原S01／V00。每日重置与提示验收见OpenSpec第26节及Library/CodexH3S04DailyReset_20261028；第25批保留持信的旧记录已被本批覆盖，不代替原八项整章验收。

本批最终验证：Unity6000.3.23f1编译0错误／0警告，23项EditMode和185项专项Play检查通过，H3 **62/70**。包含1倍自然约38秒周流程、受控日期采样和原V04完成入口，未代替原八项全章待办。无需挂载或保存场景；当前Editor开发起点S04、原4K／背景／输入设置已恢复，已退出Play且场景干净。未构建Player或提交Perforce。

## 2026-10-28 开发启动选项：直接 Play 到 S04

正式PostOffice已使用现有 `H3 Chapter Flow`，无需创建GameObject或挂新组件。对应GameDesign **S04.1 周一至周五工作蒙太奇**，仅增加Editor测试入口，不改正常故事顺序。

1. 先退出Play，在Hierarchy选中 **H3 Chapter Flow**。
2. 在 **Post Office Chapter One Controller** 组件的 **Editor Play start** 区域，修改 **Editor Play Start**：
   - **S04**：按Play直接从周一零点开始，先看到Monday黑底及渐亮，桌面四封（排除L01蓝房子信）、两位坐姿工作同事、座位／白天环境、咖啡杯和桌边纸鹤已准备。无需完成S01或观看V00–V04。
   - **From Beginning**（默认）：按Play从V00及正常五封S01开始。
3. 要让选择保留到之后的Editor会话，可保存场景；在Play中改值只属于本次运行。停止后再次Play，S04选项仍从新的周一开始，不延续上局计时或已处理信。
4. Play中已有 **Explicit Restart from S01 / V00** 按钮始终开始正常V00新局，即使本次Play起点选S04；下次重新进入Play才重新读取该启动选项。

S04开发局不伪造S01已处理数、教程完成或S02分支；教程不显示由原外部桌面规则保证。原信件操作、约38秒周时钟、周二／周五同事、周三雨、周五可忽略手机及V05／既有出口继续使用原实现。独立S01模式或缺少必要周消费者时保留正常入口并给出Editor警告。该字段和快捷启动代码仅在 `UNITY_EDITOR` 编译，Player始终使用正常入口。

本批实现及专项运行结果以OpenSpec第24节和 `Library/CodexH3S04PlayStart_20261028/` 为准，原八项全章验收／收尾继续暂缓；下面旧批次均按交付日期作为历史记录阅读。

## 第六批历史交付：7.1–7.2、8.1–8.3，V05 与第一章出口（2026-10-03）

H3 总进度 **26/33**。`PostOffice` 场景已挂上 V05 30 秒占位、11 句对白绝对字幕、视频内 12–15 秒制作节拍、遮挡内最后桌面准备、原 S01 单封约 3 秒正确自动盖章、约 1 秒黑色第一章出口；Editor Inspector 增加有前置条件的 Choice／S04 跳段、时钟和显式 Restart。无需 Henry 再创建物件或手动挂脚本。本批对应 GameDesign S04.2–S04.3；完整挂载和逐项手动验法见 [H3FinaleHandoff.md](H3FinaleHandoff.md)。

| 任务 | 已实现内容 | GameDesign 流程 | Henry 在 Unity 中核对 |
| --- | --- | --- | --- |
| 7.1 | V05 30 秒全屏占位、DLG_S04_01–11、12–15 秒影片制作标记、最后一帧前准备原桌和出口姿态 | S04.2 周六谈话、蓝屋约定和电话 → S04.3 切回办公室 | 等 S04 留言结束，V05 自动起播；30 秒后直接回桌面，没有 Emilia 场景模型和可见重摆 |
| 7.2 | 原 S01 CLOSE 章对 L01 单次落印并换 L01S；约 1 秒黑屏，ChapterCompleted 一次通知 H4 | S04.3 最后一次盖章、第一章收束 | 看约 3 秒盖章后无补信／入篮；黑屏约 1 秒后 Phase=Completed，不播放 V06 或章节卡 |
| 8.1 | EN／ZH 各追加 11 个原对白 key，V05 用绝对字幕时钟，沿用原语言回退 | S04.2 视频对白及既有 S04.1 星期／留言 | V05 中换语言，文字更新但时钟不回零；原信件和 Kx 文本保持 |
| 8.2 | 正式场景的 V05、字幕、黑屏、阶段引用与安全重建菜单已交接 | S04.2–S04.3 的场景与制作交接 | Inspector 查 H3 Chapter Flow 上 Finale 的 11 项引用；当前场景不再跑配置菜单 |
| 8.3 | 仅 Editor Inspector 的阶段／时钟／flag 观察、有效前置跳段和显式新局 | 从 S01 到 S04 的开发验收入口 | 先真实完成 S01，再按 Choice／S04 预览；Restart 回 V00，普通画面无调试 HUD |

本批按用户授权完成脚本导入／编译与资源挂载，Editor 最终 `compilationFailed=false`、当前 Console 无新红错；场景保存且非 Play，新增控制器 11/11 引用有效、唯一 Camera／AudioListener。EN 117→128、ZH 116→127，旧值不变；Kx／Shared／原 S01 受保护路径与本批基线一致，仅 `PostOffice.unity` 按计划修改。记录见 [finale-scene-review.json](H3Foundation/finale-scene-review.json)、[v05-localization-review.json](H3Foundation/v05-localization-review.json)、[finale-protected-review.json](H3Foundation/finale-protected-review.json)。**本批没有进入 Play、没有自动测试或 Player 构建**；7.x 的实际时序／画面、8.x 换语言和重开仍需 Henry 按交接步骤核对，9.1–9.5 不能据静态检查勾选。正式视频和声音素材尚未接入。提交由 Henry 审核执行。

## 第五批历史交付：6.1–6.5，S04 星期分信（2026-10-03）

H3 总进度 **21/33**。周时间轴、四个周边观察窗口、手机留言和到时遮挡收尾已实现；S04 物件、UI 与 38 秒时间数据已在正式 PostOffice 中创建并保存，**不需要再手动挂脚本或运行创建菜单**。EN／ZH 各追加七个 S04 key，原值保留。

| 任务 | 已实现内容 | GameDesign 流程 | Henry 在 Unity 中核对 |
| --- | --- | --- | --- |
| 6.1 | 独立于分信操作的 38 秒周时钟；五天各 7 秒，30–38 秒留言与周五字幕重叠 | S04.1 周一至周五工作蒙太奇 | Play 到 V04 返回；不分信／快速分完八封各跑一局，确认 35 秒周五字幕收起、留言继续至 38 秒 |
| 6.2 | 两名无碰撞同事占位、周二交谈、周五离场、窗边 URP 雨、周四空走廊 | S04.1 办公室周边线索 | 在相应 7–11／14–21／21–24／28–33 秒看向同事、窗、走廊；错过后不补演，周四无 Emilia 模型 |
| 6.3 | 中心约 ±30°、无遮挡、连续超过 2 秒才记录四个 `SAW_*`；离开目标即重置 | S04.1 可选择留意的周边信息 | 各有效窗口分别看够／看不够 2 秒，查同一局的 Shared 状态；比较 V05 仍按 38 秒进入 |
| 6.4 | 手机 28–30 秒视觉震动；30–38 秒自动底部留言；面板仅注视时出现，正常播完写逻辑 `HEARD` | S04.1 周五 Emilia 留言 | 一局不看手机，一局看→移开→再看；确认底部整句持续、手机面板随视线切换，提前重开不写 `HEARD` |
| 6.5 | 38 秒占用新输入、0.25 秒黑遮罩后取消未完成桌面动作，接 V05 编号边界 | S04.1→S04.2 影片交接 | 分别持信、翻面、拖拽和盖章到时，核对无悬信章、无未入篮计数、旧松手不触发 V05 后续动作 |

详细绝对时间表、场景物件和分路手动验收步骤见 [H3S04WeekHandoff.md](H3S04WeekHandoff.md)。本批不实现 V05 的30秒影片与第一章最终盖章，所以 S04 到时进入 V05 阶段后停在编号黑色占位属于本批边界。

本次按授权执行脚本导入／编译，最终 Unity Console 0 error／0 warning；Editor 静态核对 23 项必要引用、唯一 Camera／AudioListener、URP 雨效、五个可达且当前无遮挡的坐姿视线。37 项 Kx／Shared／原 S01 等受保护路径与本批基线一致，仅 PostOffice 场景按计划修改。记录见 [s04-scene-review.json](H3Foundation/s04-scene-review.json)、[s04-localization-review.json](H3Foundation/s04-localization-review.json)、[s04-protected-review.json](H3Foundation/s04-protected-review.json)。**本批没有进入 Play 或运行自动测试**；雨是否明显、持信边界以及实际计时仍以你的手动运行结果为准，9.2–9.4 尚未勾选。

本批新增 `PostOfficeWeekTimeline.cs`、`PostOfficeWeekController.cs`、`H3WeekSceneSetup.cs` 及各自 `.meta`；`S04WeekTimeline.asset`、`S04ColleagueBlue.mat`、`S04ColleagueBrown.mat` 及各自 `.meta`；`H3S04WeekHandoff.md` 与本批三份核对 JSON。修改已 checkout 的 `PostOffice.unity`、EN／ZH JSON、本文和 OpenSpec `tasks.md`；新文件均已 P4 Add，提交仍由 Henry 审核执行。

## 第四批历史交付：5.1–5.3（2026-10-02）

H3 总进度 **16/33**。V03／V04 资源、字幕与道具叠层、返回桌面控制器已经在 PostOffice 中挂载并保存，**不需要再手动挂脚本或运行创建菜单**。第三批末尾的“停在视频边界”说明已由本批接续实现取代。当前仍是静音视频占位，没有正式影片或公寓场景。

| 任务 | 本次实现 | GameDesign 对应 |
| --- | --- | --- |
| 5.1 | 跟随路线自动播放20秒无对白V03，再接V04；留下路线跳过V03；按有效阶段ticket和完成结果推进，取消／重复通知不重复合流；两个视频之间保持全屏遮挡 | S02.4a 跟随Emilia到东三街 → S03 晚餐 |
| 5.2 | 55秒V04，DLG_S03_01–15按原顺序；16–19秒蓝屋地址、48–53秒周日便条；最后两秒遮挡内恢复白天灯光、门与坐姿，创建原八封S04队列；画面返回前已准备完毕，保留原纸鹤 | S03 两人在晚餐中约定周日 → S04 周一桌面入口 |
| 5.3 | V04／V07同机位、夜光和道具连续性清单；V02／V05首末帧及游戏返回姿态锚点说明 | S03晚餐与后续S05空椅子的视觉呼应，办公室视频与玩法画面接缝 |

### 本批最短验证步骤

建议分两次Play验，不需要一次完成两路。先确认退出上一次Play，再从正式PostOffice开始新一局。

1. **跟随路线：** 按第三批步骤完成S01→傍晚工作→V02，在Choice起身走向门。自动显示V03，无对白且不能操作桌面，约20秒直接进入V04；交接不应闪出办公室。无需点继续。
2. **V04内容：** 约16–19秒显示蓝屋信地址；约48–53秒显示周日便条。对白共15句按顺序推进，没有递酱汁按钮／玩法。原稿校正内容为“旧防波堤后面的蓝屋”“等这次审核结束。”和“周日。必要的话把 Bodhi 拽去。”；英文使用对应翻译。时间可在Chapter Video Controller的Phase Elapsed查看，这是Inspector数据，不是玩家倒计时。
3. **回到桌面：** 约53秒开始最后遮挡，约55秒首次看见办公室时，应已坐回原SeatPose、恢复白天灯光和关闭的门，八封队列已准备，原纸鹤仍在旁边。不应看到随后才移动相机／改变光照／补出信。Phase应为S04Week，同局Generation不重开，原信的背面已读记忆保留。
4. **留下路线：** 退出Play，再Play至Choice；起身后瞄准椅子左键坐下。保留原15秒自动工作与5–10秒消息，然后直接进入V04；整路不出现V03。再按第2、3步检查晚餐与回桌。
5. 本批的S04入口可以按原交互处理八封信；用完不补重复内容。星期字幕、周边事件、手机留言和接V05仍属于任务6–7，因此此时停在S04Week是本批范围终点，不能据此认定周蒙太奇已完成。

### 实际挂载与素材交接

- `H3 Chapter Flow` 新增 `PostOfficeChapterVideoController`，共用既有Chapter、S1 Opening、Player Mode Adapter、S02、PlayerControlGate和Shared Sequence Presenter；13项Object引用已核对有效。
- `Assets/PostOffice/H3/V03.asset`：20秒、最后2秒淡出、没有对白；`V04.asset`：55秒、最后2秒淡出。`V04Captions.asset`提供15段绝对时间对白和2段道具文字；不使用H1的均分字幕来计时。
- 同一个Presentation Canvas下新增全屏黑色 `Chapter Video Backdrop`，位于H1视频层后面；独立 `S03 Absolute Subtitle` 与 `S03 Prop Overlay/Address Or Note` 使用原字体，不争写S02或H1的字幕对象。整个V03／V04期间黑底保持遮挡，直到S04准备成功才解除。
- `Assets/Editor/PostOffice/H3ChapterVideoSetup.cs` 的菜单 `ImPossible/PostOffice/H3/Configure V03 V04 and prepared week return` 只供尚未配置的新副本使用。当前正式场景已配置，重复运行会拒绝创建／覆盖已有资源。
- EN／ZH分别追加17个S03 key，原EN42、ZH41条值逐项保留。显示中换语言只刷新当前文字，不重计时；完整8.1任务仍待S04文本等后续内容。
- 美术交接见 [H3VideoContinuity.md](H3VideoContinuity.md)。V04／V07正式公寓机位与参考帧需在制作V04时冻结；当前办公室锚点数据不代表已有正式公寓布置或V07影片。
- SharedSequenceDefinition的 `replacementClip` 目前是预留引用，当前SharedSequencePresenter只呈现占位／静态图。正式影片播放接入及声音仍需后续处理，不能只填clip就视为已接入。
- 将来任务6的周时钟应从55秒的S04进入开始，不应从53秒的遮挡内桌面准备开始。

### 本轮核对与验证边界

- 本次已获准脚本编译，Editor返回 `up_to_date`，新类型已导入，最终核对 `compilationFailed=false`、`compiling=false`。已保存PostOffice，控制器启用，V03／V04绑定有效。
- `Docs/H3Foundation/chapter-videos-scene-review.json` 记录13项引用、20／55秒时长、53秒准备窗口、15句对白和2个道具窗口、独立UI及唯一Camera／AudioListener；这是场景配置核对，不是Play演出验收。
- `chapter-videos-localization-review.json`记录旧值保留；`chapter-videos-protected-review.json`记录32份Kx／Shared／原S01数据文件未变。原信件内容、ID、正确类别和材质不改。
- Console读取仍含上次Play留下的S1空引用（`S1OpeningController.Update`第304行，最后记录于20:42 UTC，早于本次场景挂载核对）。本批未修改该文件，也未重新进入Play，因此没有断言该运行错误已经解决；请以上文重新Play的实际表现为准。本次无脚本编译错误。
- 本轮未运行自动测试、未由代理进入Play、未构建Player。9.1–9.5仍未勾选，不用本批实现勾选替代整章验收。

### 本批实际文件清单

以下路径相对项目根。15份新文件（含Unity `.meta`）均已核对为P4 Add，提交由Henry审核执行。

| 动作 | 文件 |
| --- | --- |
| 新建／Add | `Assets/Scripts/PostOffice/H3/PostOfficeChapterVideoController.cs` 及 `.meta` |
| 新建／Add | `Assets/Editor/PostOffice/H3ChapterVideoSetup.cs` 及 `.meta` |
| 新建／Add | `Assets/PostOffice/H3/V03.asset`、`V04.asset`、`V04Captions.asset` 及各自 `.meta` |
| 新建／Add | `Docs/H3VideoContinuity.md` |
| 新建／Add | `Docs/H3Foundation/chapter-video-anchors.json`、`chapter-videos-localization-review.json`、`chapter-videos-scene-review.json`、`chapter-videos-protected-review.json` |
| 更新已有待提交文件 | `Assets/Scripts/PostOffice/H3/PostOfficeS02Controller.cs`：让V03／V04控制器接管视频边界，并提供遮挡内恢复白天环境的接口 |
| 更新已有待提交文件 | `Assets/Scenes/PostOffice.unity`、`Assets/Resources/Localization/en.json`、`zh.json` |
| 更新已有待提交文件 | `Docs/H3PostOfficeChapterOne.md`、`openspec/changes/archive/2026-10-29-implement-h3-postoffice-chapter-one/tasks.md` |

## 第三批历史交付：4.1–4.5（2026-10-02）

H3 总进度 **13/33**。PostOffice 已挂好并保存本批组件、V02 资源和 UI，**不需要手动挂脚本或再执行创建菜单**。以下勾选记录实现交付；本轮没有主动编译项目、进入 Play 或运行自动测试。Editor 自行导入了新组件；动态手感和实际演出验收仍由后续 9.1–9.5 记录。

| 任务 | 本次实现 | GameDesign 对应 |
| --- | --- | --- |
| 4.1 | S01 真实结束自动接 S02：在短遮罩下切傍晚灯光和演出信，约10秒共用盖章／换贴图／落篮，显示5:47；禁用手动分信、走动和门椅选择，保留右键环顾 | S02.1 傍晚工作 |
| 4.2 | H1 全屏 V02 占位25秒；H3 独立绝对时间字幕轨，DLG_S02_01–10 顺序；6–12秒纸色信封叠层显示“无已知地址”；BeforeReveal 打开原门扇和门把，关闭门板碰撞，返回 DoorView | S02.2 Emilia 提到东三街临时安置住所，只在未来视频中出现 |
| 4.3 | 实际站立玩家进入门前约2米提交 Follow；同局有效 Choice ticket、真实身体位置、输入 gate 和无外部持信段共同过滤；统一 TryCommitBranch 排除重复和同帧竞争，立即以遮罩切入 V03 边界 | S02.3 身体选择 → S02.4a 跟随 |
| 4.4 | 起身后瞄准玩家椅子，约3米内、中心±5°、目标射线无遮挡，左键直接坐回座位并锁定 Stay；路过不触发，无选择按钮／E提示／特写UI | S02.3 身体选择 → S02.4b 留下 |
| 4.5 | 留下后约15秒自动工作，第5–10秒角落显示一次 OST_S02_MSG，不用点手机；仍可环顾，不能起身或改选；完成只进入一次 V04 边界，不播放 V03 | S02.4b“找到了。那里有人。” → S03 晚餐入口 |

**本批范围终点：** 跟随后显示 `V03 / VIDEO PLACEHOLDER`，留下约15秒后显示 `V04 / VIDEO PLACEHOLDER`。这两个边界遮罩会保持，输入被占用；不是已经完成 V03 的20秒播放或 V04 的55秒晚餐。二者及其自动合流／后续返回属于下一批5.1–5.2。现在不应使用旧的“Complete current phase”开发菜单继续穿过未实现阶段。

### 本批最短验证步骤

1. 打开 `Assets/Scenes/PostOffice.unity`，`H3 Chapter Flow` / Chapter Controller / Config / Entry Mode 保持 `Continuous Chapter One`。点 Play 正常完成 S01。原12:03结束后应无需点继续、不出现S01结束页，纸鹤保留，灯光变傍晚，5:47显示、三封演出信自动盖正确章并落入正确篮。
2. 傍晚约10秒期间左键点信／章或按WASD不应进入手动操作或起身；按住右键可环顾。随后自动显示V02占位25秒。6–12秒可读地址叠层；各对白自动推进，没有逐句点击。结束第一帧朝打开的门，随后环顾不再被强制转回门。
3. **未选／跟随：** 先在Choice等待超过90秒，仍应等待。WASD起身；可沿桌后向左绕到约(-4.75,3.8)，再向门走到约(-5.25,-3.3)（世界X/Z）。进入门区约2米即显示V03遮罩，Controller Branch=`Follow`、Phase=`V03Follow`。不会走出地图，不出现留下消息，也不能再点椅子改成Stay。
4. **留下：** 退出Play再Play，重跑至Choice。WASD起身后回头向下看原玩家椅子，把椅子中心放在画面中心，近处左键一次。应直接坐回桌前，不弹特写或按钮；Branch=`Stay`、Phase=`S02Stay`。可以先仅路过椅子，确认不点击不会自动坐下。
5. 坐回后继续观察15秒：第5秒出现“Emilia: Found it. Someone's there.”，第10秒收起，第15秒进入V04遮罩；其间右键环顾可用，WASD和点门不能改选；三封信贴图／盖章／篮类别相符。V03始终不出现。此处PhaseElapsed可在S02Controller Inspector查看，不是玩家HUD。
6. 遮挡／距离负例：站在超过3米位置、准星偏离椅子，或隔着大件家具瞄准它，点左键不应坐下。两条路线的遮罩终点都是本批预期，验证后退出Play即可；不要把停住当成整章卡住。

### 实际场景与脚本引用

- `H3 Chapter Flow` 新增 `PostOfficeS02Controller`（阶段钟、灯光、V02字幕和消息）、`PostOfficeS02Choice`（门／椅目标）、`PostOfficeDoorPresentation`（原门扇／门把沿世界Y轴绕铰链开启）。既有 Chapter Controller、Player Mode Adapter、Shared Sequence Presenter 继续共用同一gate和Camera。
- `H3 Chapter Flow/Anchors/Door Hinge` 位于(-5.8,0.056,-4.975)，Open Degrees=90。仅运行时转原 `Wooden_Door` 和 `Door_Knob`；框架、模型父级及美术资产不重写，重开恢复原局部变换和门板碰撞。
- `H3 Chapter Flow/S02 Targets/TRG_S02_DOOR`：SphereCollider半径2，isTrigger=true，初始禁用；Rigidbody isKinematic=true/useGravity=false；InteractionZone playerRoot指实际Standing Player，triggerId=`TRG_S02_DOOR`，oneShot=true/dwellSeconds=0。脚本另以实际玩家X/Z中心距2米提交，避免身体边缘提前碰触就提交。
- `TRG_S02_CHAIR` 是椅子中心的逻辑目标，直接引用既有 `Walk Collisions/Office_Chair` 的实心碰撞体；没有自动坐下trigger或第二个覆盖点击的模型碰撞体。Choice参数：Chair Metres=3，Chair Half Angle=5。
- Presentation Canvas sortingOrder=80，1920×1080缩放并matchWidthOrHeight=.5；独立 `S02 Absolute Subtitle`、纸色 `S02 Envelope Overlay`、`S02 Time`、`S02 Message`、`S02 Transition Cover`。H1的原字幕对象保持独立，不争写同一个TMP；本批没有常驻HUD／分信计数／选择倒计时。
- 资源：`Assets/PostOffice/H3/V02.asset`（duration=25、fadeOutSeconds=0、正式replacementClip为空）；`V02Captions.asset`（可替换绝对时间数据）。新增资产由Editor创建，未手写场景／asset YAML。
- 创建工具：`Assets/Editor/PostOffice/H3S02SceneSetup.cs`，菜单 `ImPossible/PostOffice/H3/Configure S02 evening and physical choice`，仅供**尚未挂S02的新副本**使用；必须先p4 edit场景、退出Play并打开PostOffice。已配置时菜单拒绝重复创建／覆盖资源，正式场景不要再运行。

### 字幕时点与文字来源

使用主GameDesign的S02语义和`undelivered-design-bible/06_dialogue_and_text.zh-CN.md`既有ID；主设计校正“东三街临时安置住所／无已知地址／明天再去／找到了。那里有人。”。EN为中文稿的翻译；ZH沿用原对白，主设计已明确的地点、地址、分句及消息采用主设计内容。不追加新剧情或改信件内容，DLG_S02_07仍独立供未来V09复用。个别对白在镜头组内的分配如下，不改变`07_video_shotlist`分组边界：

| 绝对秒数 | key／叠层 |
| --- | --- |
| 2–3.3 / 3.3–4.1 / 4.1–6 | DLG_S02_01 / 02 / 03 |
| 6–8.8 / 8.8–9.8 / 9.8–10.5 / 10.5–12 | DLG_S02_04 / 05 / 06 / 07 |
| 6–12 | OST_S02_ENVELOPE（纸色叠层） |
| 12–13.8 / 13.8–15 | DLG_S02_08 / 09 |
| 15–23 | DLG_S02_10 |
| 23–25 | 无对白；结束遮挡内开门并准备DoorView |
| Stay第5–10秒 | OST_S02_MSG（角落消息） |

语言变化只刷新当前elapsed对应文字，不启动新协程或重计时。EN／ZH JSON各追加12个S02 key；EN原30、ZH原29条值均保留（H1／Kx内容无覆写）。本批仅提供S02子集，8.1完整S02–S04本地化任务仍未勾。

### 本轮核对与未验收项

- `Docs/H3Foundation/s02-scene-review.json`：场景保存且非Play；30项新组件Object引用有效；唯一Camera／AudioListener，10／25／15秒配置及5–10秒消息、所有字幕时点已核对；门区不含座位。站立点至椅子无遮挡射线命中正确家具代理，距其表面约0.714米、需要俯视约56.3°（在Kx±80°以内）。门扇数学开启位置在办公室外侧，不改动当前Editor中原门姿态。
- `s02-localization-review.json`：既有所有EN／ZH key值逐项比较保留，新增key无重名。
- `s02-protected-review.json`：32份Kx／Shared／原S01数据与实施开始基线相同；PostOffice为预期场景编辑。原信、章、篮和现有美术布置不整体挪动。
- 这不是Play验收报告；本轮没有主动recompile、EditMode／PlayMode测试或Player构建。用户按上文验证后，可反馈具体手感；完整门→V03→V04及后续周流程仍待第5–7部分和9.x。全程静音、无正式片源、无Unity Emilia。

## 第二批历史交付：3.1–3.3（2026-10-02）

H3 总进度 **8/33**。PostOffice 已挂好本批组件并保存，无需再手动创建正式 H3 根。本文后面的“第一批”部分保留原交付记录；它的临时创建 Chapter Controller 步骤只用于旧基础预览，当前正式场景不要重复挂第二个章节控制器。

| 任务 | 本次实现 | 对应故事流程 |
| --- | --- | --- |
| 3.1 | S01 新增可配置连续出口；H3 在起局前配置结束页模式，监听真实 OpeningCompleted；同一 Generation 只接一次，连续接续不 NewGame，不清教程／纸鹤值 | S01 最后三封、12:03／淡出结束 → S02.1 入口 |
| 3.2 | PostOfficePlayerModeAdapter 交接原 Camera：坐姿用原 S01 右键环顾，Choice 首次 WASD 切 Kx Player；坐姿约±90°／±40°，站姿 Kx 原±80°；序列占用时关闭站姿更新，光标由模式与 gate 协调 | S01 坐桌；S02.3 身体选择的起身／步行，以及后续坐回工作所需接口 |
| 3.3 | H3 Chapter Flow、6 个锚点、一个无可见身体的 Standing Player、34 个地板／边界／大件家具盒碰撞、H1 SharedSequencePresenter 引用 | 同一 PostOffice 的办公室可达性；V02／V05 后续镜头出口准备 |

本轮只把 S01 结束接到 **S02Evening 阶段**。5:47／约10秒工作／V02 的正式串联仍属于4.1–4.2，所以现在 S01 后静止在安静桌面、仍可右键环顾是预期。门触发、点椅子提交分支尚属4.3–4.4；下面的临时 Choice 控制预览不应被当作已经完成该剧情。

### 3.1 验证：真实出口与独立回归

1. 退出其他场景的 Play，打开 `Assets/Scenes/PostOffice.unity`。选 `H3 Chapter Flow`，Chapter Controller 的 Config / Entry Mode 应为 `Continuous Chapter One`。
2. 点 Play，从原 V00 正常完成 S01。12:03 和原淡出结束后，**没有 SCENE 1 COMPLETE／Restart 页，也不用点击继续**；Chapter Controller 的 Phase 为 `S02Evening`，Branch 为 `Unselected`。纸鹤仍在桌面；WASD 此时不应走动，右键环顾可用。
3. 同局阶段切换不增加 Generation。只继续等待／点击不能再次接入 S02；后续段落尚未播放，不以此验视频计时。
4. 验独立模式：退出 Play，将 Config / Entry Mode 临时设 `Standalone S01` 再 Play；完成后原结束页和 `Restart S1` 应出现。点 Restart 回 V00，新局清检查记忆，仍不能步行。验证后退出 Play，把配置恢复 `Continuous Chapter One`，保存。

### 3.2 验证：只检查坐站（无需等下一批剧情）

1. 在上述连续模式的同一局到 `S02Evening` 后，**仅在 Play Mode 内**建空物件 `H3 Control Preview`，挂 `PostOfficeFoundationPreview`。Opening 拖 `S1 Opening`，Chapter 拖 `H3 Chapter Flow` 上已存在的 Chapter Controller；不要再挂第二个 Chapter Controller。
2. Preview 组件右上角 ⋮／右键组件标题，点 `Control/Preview Choice after real S01 (skip unimplemented story)`。此开发菜单用当前合法 phase ticket 经过 S02Evening→V02→Choice，跳过本批未实现的演出；不创建新局、不绕过真实 S01 教程。
3. Phase=`Choice`，画面从原座位朝门。先不移动仍坐着，右键环顾；第一次按 W/A/S/D 才移到椅子左侧安全落脚点。起身后鼠标直接环顾、WASD 走动，光标锁定。站立视角上下约±80°，左右转动不出现歪斜；Esc 释放鼠标，左键重新锁定，是 Kx 原有行为。
4. 绕桌路线：先沿桌后方向向左到约(-4.75,3.8)，再向门方向走至约(-5.25,-3.3)（这里坐标为世界 X/Z）。应站在地面，桌／椅／柜／墙阻挡穿透，能走到门前约2米范围。门目前仍关闭，走近不会播放 V03；分支触发属于下一批。
5. Preview 点 `Control/Return to seat within Choice preview`，应回原桌前、恢复自由指针和右键环顾，站立组件与 CharacterController 禁用；可再次 WASD 起身。正式点击椅子坐下还未实现，此菜单只验控制接口。
6. Preview 点 `Control/Restart actual S01 (new run)`，应回原 Camera 父级／SeatPose、V00 新局、Choice Movement=false，不残留锁鼠标／站立状态。退出 Play 临时 Preview 自动消失，无需保存它。

### 3.3 实际挂载与静态核对

已通过当前 Unity Editor 配置并保存，不需要手动挂脚本。`H3 Chapter Flow` 上有 Chapter Controller、Player Mode Adapter、Shared Sequence Presenter；原 `S1 Opening` 上新增同一个 PlayerControlGate 引用，原 S01 的运行时 bridge／UI 继续使用该 gate。

| 场景引用／物件 | 本次配置 |
| --- | --- |
| Anchors/SeatPose | 原 Main Camera 位置(-1.37,1.854,4.106)，旋转(20,180,0)；原相机本身在编辑状态仍保持原父级和姿态 |
| Anchors/StandPose | (-2.25,.045,3.8)，Yaw180；位于椅子左侧，不在桌椅内部 |
| Anchors/DoorView | 位置与座位一致，水平朝 Staff_Only_Door；只在 Choice 入口一次设置，不持续强制转头 |
| Anchors/FinalStampView | 当前与原 SeatPose 一致，供后续 V05 返回使用 |
| Anchors/DoorApproach／ChairTarget | 门前标记(-5.07,.045,-4.65)／原 Office_Chair 可见模型中心；门标记距座位约9.68m，不覆盖座位。当前仅锚点，不是已实施的分支触发器 |
| Standing Player | Kx CompactDistrictTestPlayer，view 指 Standing View；原 Main Camera 只在起身时成为该 View 子对象，没有新增相机、身体模型或 AudioListener |
| CharacterController | Height1.8，Radius.28，Center(0,.9,0)，Step Offset.25，Skin Width.04；坐姿初始禁用，Stand API 才启用 |
| Walk Collisions | 地板＋四边界＋原模型世界 AABB 盒代理共34个；都无 Renderer，不移动美术或信章篮根；封闭门暂有 Closed Door 代理，4.2开门时需同步处理它 |
| Presentation/Video Cover | H1 Presenter 的全屏 Image／TMP title／subtitle 引用齐全，初始隐藏；Canvas排序50，无进度条／额外 EventSystem；Entry/Exit Camera Pose 当前指SeatPose，后续演出按各视频配置出口 |

重建工具为 `ImPossible > PostOffice > H3 > Configure entry and seated-standing controls`（`Assets/Editor/PostOffice/H3SceneSetup.cs`）。**当前场景已配置，不要再运行菜单**；它发现已有 H3 根会拒绝重复创建。仅用于新的未配置 PostOffice 副本，必须在非 Play 下先确认 `p4 edit`；工具保留当前内存中的本地美术修改，仅保存 PostOffice，不更改其他场景或 Build Settings。

`control-scene-review.json` 记录保存文件的静态核对：25项必要引用有效、34个新碰撞、1个Camera／1个AudioListener，起身点和上述路线的胶囊／盒几何采样无重叠。这不是运行中的 CharacterController 测试，实际手感仍以你按上面步骤验证为准。配置前的两份场景位置清单记录了期间既有窗户／海报更新；这些本地调整保留。

与第一批 `protected-baseline.json` 对比：仅 PostOffice 场景按计划改变，其余32份 Kx／Shared／S1RunState／S1PrototypeContent 文件 SHA256 一致。新文件已按本轮授权 Add，原 Scene／S1 Controller 已 checkout；提交由你审核执行。本批没有主动编译、进入 Play、运行 Unity 自动测试或构建，9.1–9.5仍未标验收通过。

## 第一批历史记录：1.1–2.3

## 本批范围（2026-10-02）

只实施 `implement-h3-postoffice-chapter-one` 的 1.1、1.2、2.1、2.2、2.3。场景接续、站立控制、门椅选择、V02–V05、星期演出和章节出口留在后续任务。Unity 版本为 6000.3.23f1；本批没有主动编译或运行 Editor 测试。

## 1.1 当前盘点

以下来自工作区 `PostOffice.unity` 的序列化内容，位置是 prefab 根的本地坐标，不能当作已校验的世界坐标或可走动区域。

| 当前对象／资源 | 已有引用或位置 | 故事用途及后续缺口 |
| --- | --- | --- |
| `S1 Opening` | S1OpeningController，Camera fileID 330585545，Letter Pile Transform 760998826，Crane GameObject 1260343839 | S01 原完成事件；当前仍是原终点页 |
| `Letter Pile` | 八封作者信、Visual 子模型、L1–L8／L1S–L8S；运行时三封自动信 | S01 原判定；H3 复用动作，原文字不变 |
| 四个 Stamp、四个 Basket Hotspot | S1WorldTarget，原类别绑定 | S02 自动工作、S04 手动工作、末次落印 |
| `Office_Chair` | instance 854611116，约 (-1.456, 0, 3.933)，Yaw 171.935° | 优先玩家座位；尚无 SeatPose／StandPose 和选择绑定 |
| `Office_Chair.001` | instance 554937254，约 (3.955, 0, 1.716)，Yaw 73.626° | 背景椅 |
| `Staff_Only_Door` | instance 482450548，约 (-5.07, .056, -4.94) | S02 门分支；尚无 DoorView／2m 触发区／可达性验证 |
| `Printed_Face_Wall_Clock` | instance 705889429，约 (-5.02, 4.55, -4.952) | V05 镜头素材；尚无 H3 摄影锚点 |
| `Window_1`／`Window_2` | instance 423100452／247156358，约 (5.629, .12, 1.72)／(5.632, .159, -2.29) | S04 周三雨；尚无注视／URP 雨验收 |
| `Coat_Rack` | instance 1490401623，约 (-3.87, 0, -4.26) | 连续性道具 |
| H1 SharedGameSession | RunGeneration／EnterSegment／RunResetting／RunReset | 正常换段同局，显式新局由 S01 bridge 开始 |
| H1 PlayerControlGate | Acquire／lease／ConsumeInput／Allows | 后续控制切换；只释放自己的占用 |
| H1 SharedSequencePresenter | Play／Elapsed／BeforeReveal／取消结果 | 后续视频遮挡与返回准备 |
| Kx Player／检查／对白／会话／截图 | 现有公开接口 | 保留实现，后续只消费公开接口 |

缺少手机、两名背景同事、Seat／Stand／DoorView／FinalStampView 锚点和周事件绑定。后续缺模型可用 Visual 子对象下扁 cube／capsule，本批不建这些物件。已有雨 prefab 的 URP 兼容性尚未在 Editor 验证。

本批只改 S1OpeningController 的状态适配与公开桌面接口，新增 Common／H3 脚本及说明。PostOffice 场景已有用户 pending edit，本批不写场景。其他 active change 和旧空目录不在实施范围。

`Docs/H3Foundation/protected-baseline.json` 记录开始时 33 份文件 SHA256：当前所有 Shared／CompactDistrict 源码、正式街区、PostOffice 场景、S1RunState／S1PrototypeContent。收尾比较本批基线，保留用户已有修改。

### 1.1 验证

打开 Hierarchy 对照上表查门、椅、时钟与窗，原信／章／篮根仍在原位。本项只盘点，不新增玩家可见剧情。

## 本批实际代码

| 任务 | 实现 | 对应 GameDesign 流程 |
| --- | --- | --- |
| 1.2 | `PostOfficeChapterOneConfig`／`PostOfficeChapterOneController`，明确的未选／跟随／留下状态、Generation＋PhaseTicket，阶段完成／取消一次；独立／连续入口配置 | 第一章 S01→S02 两分支→S03→S04 的状态骨架 |
| 2.1 | `IPostOfficeDesk`／`IPostOfficeMailSession`、S1DeskMailSession；原 S1OpeningController 同一组检查、翻面、归位、选章、落印换贴图、落篮动作 | S01 原桌面，供 S02／S04 复用 |
| 2.2 | `PostOfficeMailDeck.CreateWeek`，Fisher–Yates 排列八封；ID／文字／类别一并复制、原 author index 绑定 Visual 和贴图；PostOfficeMailReadMemory 保留本局背面／Archive 记录 | S04 星期工作；八封耗尽等待后续周时钟，不补重复信 |
| 2.3 | Config 的 CreateEveningWork／CreateStayWork／CreateFinalStampWork，统一盖章／入篮动作；自动段触纸才换 LxS | S02.1 约 10 秒、S02.4b 约 15 秒、S04.3 约 3 秒末次落印 |

正常阶段只调用 SharedGameSession.EnterSegment；RestartFromS01 使用已有 S01 NewGame bridge 开新局。消费者应在启动演出时捕获 `CurrentTicket`，完成时把**同一张 ticket**交给 TryCompletePhase；旧 ticket、重复完成、取消后的完成无效。Choice 只能用 TryCommitBranch 接受首次 Follow 或 Stay。false 的 FOLLOWED 值不代表已经选了 Stay。

独立 S01 仍由 S1RunState 判定，五封／三封或 20 秒、8:43／V01 接缝不改。S04 deck 有自己的 CompletedCount；原 S01 完成数不会因预览而变化。S1RunState 和 S1PrototypeContent 源文件不改。

检查参数仍为镜头距离 0.36m、420px 一次翻面、吸附基准 0.36 秒、最大 240°/秒；翻面仍是拖动方向同侧后退。背面实际完成翻转时才记录 Archive。章与信模型仍是原 Visual 子模型，材质操作针对实例，不改美术共享材质。

自动演出模板固定使用 L01／L02／L03：CLOSE→DELIVER→RETURN。每封盖章和篮类别读同一作者定义；贴图按原 author index 用 Lx／LxS。所有演出共用原 AnimateStamp／FlyLetterIntoBasket。最终配置只有 L01，一次 CLOSE 盖章，保留信在桌面，不消费下一封、不开检查和拖拽。

取消桌面会停止本次章／信／自动演出协程，恢复进入前的信章位置并恢复原 S01 终点；不把半途动作计作已入篮。显式 NewGame 和 Shared session 新局会取消旧桌面并清已读记忆。最终第一章连续出口的结束页抑制属于 3.1，后续再接。

## Unity 手动验证（可分开做）

本批交付是底层代码和临时预览入口，完整剧情尚未接入 PostOffice。按 Play 仍走原 S01 到终点。以下操作由你在 Editor 执行，**不需要保存场景或添加新模型**。

### 准备一次

1. 让 Unity 导入脚本，确认 Console 没有红色编译错误，打开 PostOffice，点 Play，按原玩法完成 S01 至 SCENE 1 COMPLETE。
2. **在 Play Mode 内**新建空 GameObject `H3 Foundation Preview`，Add Component 搜索 `PostOffice Foundation Preview`，挂 `PostOfficeFoundationPreview`；将 Hierarchy 的 `S1 Opening` 拖入它的 Opening。
3. 如需验证阶段状态，再在同一个临时根挂 `PostOfficeChapterOneController`。将其 Opening 也设为 S1 Opening，再把此组件拖入 Preview 的 Chapter。展开 Config，Entry Mode 设 `Continuous Chapter One`。无需给 Camera、音频、视频或其他模型加新引用。
4. 以下菜单在 **Preview 组件右上角 ⋮／右键组件标题**，选择 `Desk/...` 或 `Phase/...`。不是 GameObject 右键菜单。组件只能在 Editor 使用，不会自动启动。
5. 退出 Play 后临时根消失；不要把它保存进正式场景。检查期间可分别操作以下小组，不要求一次做完整 H3。

### 1.2：阶段与一次处理

- `Phase/Begin existing run (no reset)`：Chapter Inspector 的 Phase 应为 S01Opening，Branch 为 Unselected。再次点 Begin 返回 false，Generation 不变。
- 点 `Phase/Complete current phase and reject duplicate` 三次，依次到 S02Evening→V02→Choice。Console 每次应为 accepted=True、duplicate accepted=False。这里只检查状态，**不会播放 V02 或改变场景光照**。
- 在 Choice 点 `Commit follow and reject stay...`：Branch=Follow、Phase=V03Follow，竞争 Stay=False。继续逐步 Complete 应经过 V04Dinner→S04Week→V05→FinalStamp→Blackout→Completed，Chapter Completions=1，再 Complete 不增加。
- 新的 Play 局可检查 Stay：Choice 接受 Stay 后直接是 S02Stay，然后 V04Dinner，不经过 V03Follow。测试 `Cancel twice` 时 Chapter Cancellations 只增 1，旧完成返回 false。Preview 的通知计数是此临时组件生命周期累计值，不是正式游戏统计。
- Config 中默认 weekday=7、留言窗口30–38、WeekSeconds=38；本批只配置这些时长，周演出属于任务6。

### 2.1：原 S01 回归与动作取消

- 在进入预览前，原 S01 拿一封信：左右翻面、已读后 E／Esc 归位，错章轻反馈、正确章浮起，点信触纸换盖章材质，再拖到匹配篮。错篮释放应归位。
- 原已读信放下再拿起，直接 E 可关闭；未读信不能关闭。检查距离／翻面方向／最大速率与前一版相同。
- 后面的 S04 预览中，分别在检查、选章浮起、拖拽或落印途中点 `Desk/Cancel preview and restore original S01 endpoint`。应无信章悬在镜头前，回到原终点页，Restart S1 仍回 V00。

### 2.2：S04 八封队列

- 原 S01 终点后点 `Desk/Preview S04 eight-letter deck`。顺序随机，保留信堆，只有当前顶封可点击。
- Preview Inspector 的 Current Letter 应与贴图信内容对应；原 L01–L08 四类各两封。已在 S01 完成背面检查的信，其 Back Read／Archive Read=true，拿起后直接 E 可放下；没读过的先翻面。
- 按原交互逐封处理；每封入篮才增加 Completed。一次队列至多看到各 ID 一次；8/8 后桌面不补信、点击不开始新信。此预览没有星期时钟或 V05，耗尽后停在桌面是本批预期。
- Cancel 后可再点 Preview 创建新的临时测试队列，已读记忆保留；这是开发者手动开启另一份测试队列，不是正式 S04 自动补信。Restart S1／重新 Play 才清本局检查记忆。

### 2.3：三个自动配置

- 分别点 `Preview S02 evening (10 seconds)` 与 `Preview S02 stay (15 seconds)`。默认约对应时长，期间只能环顾；三封依次 CLOSE／DELIVER／RETURN，章落到纸上才从 L1／L2／L3 变 L1S／L2S／L3S，随后飞到对应篮并落下。结束 Console 显示一次 desk preview completed。
- 点 `Preview final stamp (3 seconds, no basket)`。约3秒内只演一次 CLOSE 盖章，L1→L1S；信留在桌面，之后点击不能再盖章、拖拽或检查，没有入篮／下一封循环。此处只验桌面动作，不是任务7.2的黑屏和章节出口。
- 可在自动盖章／入篮途中 Cancel，然后重启此预览，确认信章恢复且从未盖章材质开始。

## 本批结果与限制

- 1.1、1.2、2.1、2.2、2.3 实现交付，5/33；其余任务未勾选。
- 已做源文件／数据绑定核对、原运动方法与参数比较、33份受保护文件 SHA256 比较和 OpenSpec strict validation。
- 未主动运行 Unity 编译、EditMode／Play Mode 自动测试或 Player 构建。上面的玩家画面结果仍待你的 Editor 验证，不能用本批任务勾选替代9.1–9.5的集成验收。
- Scene、Kx／Shared 源码、信原稿／纹理／材质资产、本地化和上级 DevPlan 本批不修改；H3 尚未整体完成，因此没有勾完成 DevPlan H3。
- 新增临时 Preview 只验证所选基础任务；后续8.3的正式跳段／时钟工具仍未实施。
