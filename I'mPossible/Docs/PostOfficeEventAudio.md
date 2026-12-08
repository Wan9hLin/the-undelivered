# PostOffice事件声音

2026-11-16收尾状态：本change已19/19完成。最终素材表、联合验收、试听及文件清单见文末；此前批次结果保留历史。

当前change：`1113-henry-refine-postoffice-event-audio`。2026-11-13已依次接入S04周二、S06主管／包／收信开门、S10同事／秒针，并按反馈复调响度。2026-11-16补齐周二首亮连续交谈；下面各批结果保留历史，新交谈起点和本次验收见文末。

## 已接入的S04声音

| 用途 | 实际资源 | 位置与时点 |
| --- | --- | --- |
| 远处交谈 | `Assets/PostOffice/Sound/S04_CoworkerMurmur.wav` | 两人中间，AMBIENT；第8秒黑幕内起播、首亮已有声音，循环至原14.7秒离场；保留短淡入／淡出 |
| 同事A／B脚步 | `S04_NPC_Footstep_A.wav`／`S04_NPC_Footstep_B.wav` | 两个独立SFX源跟随各自角色，按原步态距离交替单步；不按镜头方向停声 |
| 开门 | 原`SFX_DOOR_OPEN.wav` | 门把手位置的SFX，只随实际打开一次 |
| 关门 | 原`CloseDoor.wav` | 同一门SFX；按录音主接触约0.35秒提前量对齐合拢 |

脚步A／B来自原`SFX_S01_DISTANT_FOOTSTEPS.wav`的0.135–0.460秒和0.535–0.875秒，分别0.325／0.340秒，混为单声道并仅加边缘淡化。原录音和meta不改。该WAV仅作可见角色实际行走的素材，旧随机环境脚步源仍禁用且无Clip；玩家WASD脚步、房间声和周三无缝雨雷保持原用途。

交谈来自o_ciz的[Hallway_1(people chatting in another room, voices).wav](https://freesound.org/people/o_ciz/sounds/475647/)；页面于2026-11-13标注[CC0](https://creativecommons.org/publicdomain/zero/1.0/)。使用公开HQ预览的4–8秒片段，混为单声道、180Hz高通和两级850Hz低通、限制增益及边缘淡化，以形成低声不清晰的远处人声，没有制作或添加剧情台词。公开预览来源为`https://cdn.freesound.org/previews/475/475647_7009965-hq.mp3`，SHA256为`fa9eead6e8fca1946ea0620ded5e604c817efef75689973cb9b1dbca4a3688ff`。下载原样、解码中间文件与加工记录保存在实际`Library/CodexS04EventAudio_20261113`，未放入Assets/Library。

## 配置与替换

在Edit Mode打开已checkout的PostOffice，菜单选择：

`ImPossible → PostOffice → H3 → Configure S04 Tuesday event sounds`

工具只创建一份`S04 Tuesday Event Audio`与四个专用源，保留原角色、门、路线、骨骼动画、镜头、原音源、Mixer和其他场景。再次执行保持现有自定义声音引用，明确清空的Conversation也不会被工具强制填回。

`PostOfficeS04EventAudio`上可调整：

- `Conversation Volume`默认0.60；`Step Volume`默认1.00；`Door Volume`默认0.95。
- `Conversation Fade Seconds`默认0.18；`Close Contact Lead Seconds`默认0.35，这是录音接触峰的提前量，不是延长门动作。
- 四个源均为3D定位，当前最小距离6米、最大30米、Linear衰减、Doppler为0。交谈走原AMBIENT，其他走原SFX。原2／15米配置在玩家约8米外衰减过强，本轮已校准现有四源；配置工具为新源采用6／30米，重复配置保留已有个人调音。
- 不喜欢当前人声时，可清空`Conversation`留空；有新素材时只替换该引用。空人声不阻断演出，不添加提示音或替代字幕。

原`PostOfficeWeekCoworkers`仅新增非序列化的演出采样信息，行走距离、交谈窗口及门开启比例来自它实际完成的采样。声音没有独立剧情计时器；两人按原先后顺序离开，到位即停，角色／门复位不发声，中途预览不补播已过的门或脚步。

## 手动复核

1. 保留个人Editor起点，选择现有S04开发入口进入Play；周一只有原办公室／工作声。
2. 周二先看桌面时首亮即有持续交谈动作和人声，再看两人交谈不重新起播。低声人声只覆盖实际交谈；开门约14.7秒一次，A开始走，B稍后跟上。镜头回桌后仍能听见尚在行走的角色，离场后停声；门随后只关一次。
3. 在交谈、走路／开门、关门中分别Esc暂停，等一会再恢复。声音与周时间应冻结，恢复继续，不把开门／关门／交谈从头重播。
4. 继续自然经过周三至周六／V05，确认周三原雨雷和房间声正常，没有本批周二声残留；整个周时钟仍约49秒，后接原周六桥接。
5. 定向检查Restart、取消、禁用和中途预览：不补播旧门声，不恢复随机背景脚步。退出Play后恢复个人起点。

## 首批验证记录（2026-11-13，历史）

编译无错误，新脚本没有编译诊断。工程原有空测试程序集、PauseMenu.audio和StreetWorldInteractionTags.tag的编译警告未在本批修改。

最终版本自然周流程逐帧观察3195帧，11.206秒开始人声一次；两名角色分别8个步点；开门14.725秒一次，关门录音17.765秒开始，约18.115秒的主接触贴合原门合拢。四个源分别有209／124／123／101帧真实采样输出。其他日期无本批声，原房间循环未被中断，周时钟仍在49秒完成；进入V05阶段时四源均停止。首次自然观察的9441帧另存为早期记录。

录下约8.98秒的实际AudioListener立体声混音，见`Library/CodexS04EventAudio_20261113/tuesday-game-mix.wav`，采样未丢块。它包含当前场景房间声、交谈、脚步、开关门，用于人工试听；程序输出正常不等于已由用户确认最终响度／音色。

自然观察器完成后未及时退出Play，后续V05／V06在后台出现现有“解码不推进”的回退警告；本批不改视频实现，也不把该段称为正式视频完整播放验收。首个周流程及事件音清理记录在这些回退之前已完成。

34项暂停／重开检查及15项空人声、采样跳变／中途预览、禁用与暂停中取消探针通过。清理时对自己的源执行Stop，即使源已暂停也彻底丢弃其悬置播放，不在恢复后复活。最终自然复跑没有新增运行时错误或警告，观察器在V05交接后自动退出Play，不继续后台播放后续视频。

原3335个Transform、11个音源和252份非目标文件保持；新配置之外的作者摆放、原录音／meta、字体缓存、主规格和项目设置不变。已恢复原S04起点、选择、后台运行false、目标帧率-1及autotickfalse／16ms，退出Play且场景不脏。详细清单与数据见`Library/CodexS04EventAudio_20261113/verification.md`。未构建Player、未提交Perforce；当前change为3/15，S06／S10及素材准备总任务不因此勾选。

## S04响度复调（2026-11-13）

用户反馈原事件声音被盖章及房间声掩盖。本次在原2.1–2.3范围内，仅提高本批音源，不改变旧工作／环境声、原录音、路由或演出逻辑。原交谈／脚步／门声0.30／0.55／0.70改为0.60／1.00／0.95；四源Linear距离由2–15米改为6–30米，保留纯3D定位。玩家与同事／门约8–10米，因此这组声在座位处原本过度衰减；新配置的有效事件声增益约8–11dB（按当前距离模型估算）。脚本和新建源的默认值同步，已有自定义配置仍由配置工具保留。

调整前后分别录制约9秒实际AudioListener混音，保存在`Library/CodexS04AudioReadability/tuesday-before.wav`和`tuesday-game-mix.wav`。其中交谈时段的混音RMS提高约8.35dB；脚步／门的混音同时包含强盖章瞬态，不能把整个混音窗口RMS当作该事件声自身的增益。新版整段峰值约0.7004，没有数字削波；最终响度与音色仍由用户复听决定。

调整后的周流程观察覆盖所有周二声与49秒出口，交谈1次、两人各8步、开关门各1次，其他日期／视频接管无残留；另复跑34项暂停／重开检查，无失败。重复执行配置场景字节相同；本轮全部3340个Transform（包含本批5个声音对象）及11个非目标音源配置与开工快照一致。已退出Play、恢复原S04开发起点／选择及运行设置，场景已保存且无未保存标记。原三条编译警告和原阴影图集提示保持，没有新的事件音运行时异常。

本轮改动文件：`Assets/Scenes/PostOffice.unity`、`Assets/Scripts/PostOffice/H3/PostOfficeS04EventAudio.cs`、`Assets/Editor/PostOffice/S04EventAudioSetup.cs`、本说明及change的`tasks.md`。均沿用既有Edit／Add，无新增／删除资源，无Player构建或Perforce提交。手动复听：从现有S04入口进入周二，在看同事及镜头回桌后分别核对交谈、两人行走方向、开门和关门；盖章、房间声及周三雨声应保持原响度。

## S06主管和开包（2026-11-13）

| 用途 | 实际资源 | 同步与路由 |
| --- | --- | --- |
| 主管走近 | `S06_Supervisor_Footstep_A.wav`／`S06_Supervisor_Footstep_B.wav` | 原`SFX_PLAYER-WALK.wav`的0.315–0.590秒／0.735–1.010秒，按实际行走距离每半步态周期交替；角色脚边独立SFX，走到桌前立即停 |
| Emilia包盖 | `S06_Bag_Open.wav` | 实际有效点击进入OpeningBag时发声，包盖位置独立SFX；0.6秒短动作，不阻塞原0.75秒开盖和三信开放 |

开包来源是spidervis的[bag_open.wav](https://freesound.org/people/spidervis/sounds/406130/)，2026-11-13核对页面许可为[CC0](https://creativecommons.org/publicdomain/zero/1.0/)。使用页面公开的LQ预览`https://cdn.freesound.org/previews/406/406130_5338846-lq.mp3`，SHA256为`db42729ad9dc50c13333998f7b95e8b74505bb135f17dfb99ea67412ec21e18a`；只选0.9–1.5秒的前段短开合／衣料动作，舍弃后续取物声。源页面描述包含从包里取照片，本次没有把整段作为开包声。原预览及Unity解码文件只存实际Library，不作为Assets导入。

三个派生WAV均为48kHz／PCM16／单声道；只做混声道、必要采样率转换、有限增益和5ms／35ms边缘淡化，不变速。两份步点各0.275秒，处理后RMS约0.025，开包RMS约0.035；原玩家脚步及Importer保持。详细来源、增益和校验值见`Library/CodexS06EventAudio_20261113/audio-provenance.json`。

### 配置与可调参数

在已checkout的PostOffice、Edit Mode中执行：`ImPossible → PostOffice → H4 → Configure S06 event sounds`。只新增`S06 Event Audio`及两个子音源，不调用会重新摆放主管／包的原整场配置工具。已有自定义Clip、音量和距离保留。

`PostOfficeS06EventAudio`当前默认`Step Volume=0.70`、`Bag Volume=0.90`、`Door Volume=0.90`；三源均为SFX、纯3D、Linear距离3.5–18米、Doppler 0。主管脚步原值1.00按反馈降低约3.1dB。脚步来自当前主管采样的实际路线距离；开包通知只在控制器确认有效点击后发出；独立门声使用原`SFX_DOOR_OPEN.wav`，只在第三封信实际收起、原门真正打开时通知一次。无效点击、打开后的点击、拿信及收信不重播开包声，前两封和复位不播放门声。暂停采用现有控制锁／Time协议，取消与禁用立即停止自有源，包括已经暂停的声音；不会接管玩家WASD音源。

### 手动复核

1. 从现有S04开发起点继续，经V05、最后盖章及V06到S06；开发Skip可用于抵达，不需要新入口。主管走近应有清楚方向和独立步点，坐着的两位同事、门关闭及原路线保持。
2. 在任一句Next等待超过10秒：主管静止后不再有脚步；点击两次Next才进入原黑幕起身，先前步点不复活。
3. 从原站位走到包前。超距／遮挡点击应无声，瞄准有效开包时声音随盖子起动；连续点击不叠声，三封信照原时点开放，拿信／翻面／信外收取不再响开包声。
4. 在脚步、开包声中分别Esc暂停／恢复，再定向检查Restart、禁用及暂停时取消。声音游标应冻结、恢复续播，旧声音不进入新一轮或Loading。
5. 收齐三信，确认自动开门及原Ch2_Dev入口保持；退出Play后恢复个人开发设置。实际试听记录为`Library/CodexS06EventAudio_20261113/supervisor-game-mix.wav`与`bag-game-mix.wav`。

### 本批验证与审核清单

Unity编译完成，无错误；45项S06主检查及15项S04回归／生命周期／实际加载检查通过，两个新源均有真实采样输出。主验证通过既有最后盖章／V06接缝抵达S06，以临时输入设备执行真实Next、准星点击、连点、超距／遮挡和三信收取；另一验证自然看完S04周二后使用原阶段边界／V05与V06开发跳过，再从S06门口实际加载Ch2_Dev。这是专项验收，不是全章视频自然播放或新版Kx联合验收。

主管混音2.795秒，峰值约0.3433；开包混音1.109秒，峰值约0.3819；无丢块、无数字削波。最终音色和主观响度留给用户复听。暂停检查使用现有暂停菜单接口，未声称硬件Esc测试。临时验证脚本先后修正字段名、取消已完成章的错误入口、禁用音源期间的位置断言和输入设置备份；最终套件45／45、15／15，无运行时错误，未为这些检查修改生产玩法。

| Perforce状态 | 本批文件 |
| --- | --- |
| Edit | `Assets/Scripts/PostOffice/H4/PostOfficeS06Controller.cs`、`Assets/Scenes/PostOffice.unity` |
| Add | `Assets/Scripts/PostOffice/H4/PostOfficeS06EventAudio.cs`及meta、`Assets/Editor/PostOffice/S06EventAudioSetup.cs`及meta |
| Add | `Assets/PostOffice/Sound/S06_Supervisor_Footstep_A.wav`、`S06_Supervisor_Footstep_B.wav`、`S06_Bag_Open.wav`及各自meta |
| 原有Add继续编辑 | 本说明、`openspec/changes/1113-henry-refine-postoffice-event-audio/tasks.md` |

原15个AudioSource配置、254份非目标文件（含S04脚本／工具、原录音／meta、共享字体缓存、主规格和项目设置）保持。原3340个Transform中，除用户确认本轮另行调整的S10信堆（新增4个letternew并关闭8个旧Paper）之外，无其他变化；本批只新增声音根与两个源。S06配置已保存，首次导入后的配置重复检查通过，测试期间场景文件哈希不变。用户额外S10调整保留在当前未保存场景，不再整体保存覆盖。场景meta被Unity自动开为Edit，内容无差异，未自动revert。

已退出Play、从实际加载的街区返回PostOffice，恢复S04开发起点、后台运行false、目标帧率-1、autotickfalse及原输入设置。详细证据在`Library/CodexS06EventAudio_20261113`。当前change为5/15；S10同事／秒针和全change共同验收留待后续。未构建Player、未提交Perforce。

## S06补音与S10声音（2026-11-13）

S06收齐第三封信的实际开门使用原`SFX_DOOR_OPEN.wav`，专用`SFX S06 Exit Door`放在门把手位置，只随有效收齐通知一次；前两封、主管来访和复位不响。主管脚步从1.00降至0.70，素材／步态不变，约降低3.1dB。两项由现有S06工具配置，门源沿用SFX／3D、距离3.5–18米、音量0.90；原开包音量仍为0.90。

### S10所选素材和参数

- 秒针：由原`Assets/PostOffice/Sound/S10Clock.wav`裁出`S10_Clock_Loop.wav`。原片约170.754秒，前1.721秒未出现有效滴答；加工选段1.708979–9.729833秒，共8.020854秒，保留八次原始滴答及其原速间隔，转换为48kHz／PCM16／单声道、有限6倍增益和3ms边缘淡化，没有变速。首个有效滴答在加工版约0.012秒；循环边界采用下一次原滴答前相同位置，避免额外静音。原WAV及meta不改，精确校验值及脉冲表见`Library/CodexS10EventAudio_20261113/clock-provenance.json`。
- 沿用原`PostOfficeS10Coworker.tickSource`、SFX、2D、音量0.45、原第二针模型与轴；同事首句才Play，后续不因对白／回应切换重启，原Ending继续只豁免该源。完全渐黑完成时停止，感谢页／菜单保持安静。四句VO仍为空，不用转针音替代。
- 同事走近复用S06已加工的两份`SFX_PLAYER-WALK.wav`单步，各0.275秒；专用`SFX S10 Coworker Feet`随角色脚边定位，SFX／3D、Linear距离3.5–18米、音量0.70，按原路线距离每半步态交替。只覆盖Approach，坐着、站起插值、到位、对白、退后／回应及回拉不循环。

### 配置与手动验收

菜单：`ImPossible → PostOffice → H5 → Configure S10 event sounds`。仅绑定现有钟源与新增脚步源，不调用会配置篮子／信模型的整场工具。未来执行旧`Configure S10 Coworker and Clock`时也会在空引用下默认选用已交付循环，不再回到“秒针未交付”；自定义clip仍保留。

1. Editor Play Start选S10，分别用Later、WorthDeliver正常播放。自动分信时无秒针；同事实际靠近才有方向和步点，到位即停。首句出现时应及时听到第一次滴答。
2. 同事对白、回应、12秒回拉及3秒渐黑中滴答不断、不重头，结尾只听见秒针；Thank you for playing.、返回开始页及再次Play不留残声。
3. 在走近和滴答中分别Esc暂停／恢复，核对游标冻结、原位置续播；再检查暂停时Cancel／Restart及禁用，旧声音不复活。
4. S06听主管较轻的脚步，收齐三信后听开门声；该声中暂停、重复点击、禁用和进入Loading均不重播或带入街区。

本批实际秒针接入后发现原暂停逻辑会在全局Listener已经暂停时再次Pause源、却未记录恢复资格，造成恢复后失声。现改为只有自行暂停了正在播放的源才记录并执行UnPause，全局暂停由原菜单恢复；不改原剧情时钟或结束边界。修复前失败记录保留，修复后的Later自然流程含脚步／秒针暂停，WorthDeliver自然流程复验原时长。实际Ending录音包括循环衔接，可人工复听；程序起停及采样输出通过不代替最终主观响度确认。

本批新增受控文件为`PostOfficeS10EventAudio.cs`、`S10EventAudioSetup.cs`、`S10_Clock_Loop.wav`及各自meta（6份Add）。既有S06控制器／组件／工具、S10同事／旧配置工具、PostOffice场景、声音说明／H5说明及本change四份规划更新；P4提交由用户执行。信模型正在由用户替换，本批不修改、复原、检查模型外观或绑定其最终状态；声音保存保留当前场景摆放。

### 本批验证结果

本批58项S06主检查、19项S04／S06回归与街区加载、26项Later自然声音流程、13项WorthDeliver自然声音流程及9项S10禁用／暂停中取消／Restart检查通过，共125项。两种S10均按原速完整走到感谢页、开始页并再次Play；首次有效滴答实测约0.056秒，TickStartCount为1，脚步只在实际Approach期间发声。两段原12秒回拉／3秒渐黑分别约12.017／3.000秒，结束后的旧声清理通过。检查仅判断音频／状态，不验收用户正在换的模型，也不记为新版Kx联验。

实际录音：`Library/CodexS10EventAudio_20261113/supervisor-game-mix.wav`约2.75秒，峰值0.2396（此前1.00版本约0.3433）；`door-game-mix.wav`约1.17秒，峰值0.6502。`Later-ending-mix.wav`约14.98秒、`WorthDeliver-ending-mix.wav`约15.00秒，各测得15次滴答，间隔约0.996–1.020秒，跨循环没有额外空档。四段录音均无丢块或数字削波；最终主观响度仍供用户复听。

已退出Play并从实际加载的Ch2_Dev返回PostOffice，恢复原S04／Later预览、后台运行false、目标帧率-1、输入与暂停／autotick设置；场景声音引用与当前作者摆放已按本轮授权一并保存。15份非目标音源配置、254份保护文件保持，含原录音／meta、共享字体缓存、主规格和项目设置；两份原源的预期变化仅为S06主管音量及S10钟源绑定，另新增门和同事脚步两个源，共19源。模型不做对比或回退。

编译完成无错误。实际加载街区时Console有负缩放BoxCollider警告，本批未处理碰撞或修改街区；最终Console没有运行时错误。`PostOfficeS10Coworker.cs`也被队友kshuai开单，本轮只修改声音数据、绑定和暂停接缝，没有sync／resolve或提交。当前change为9/17，本批4.1–4.2及补充10.1–10.2已完成，共用素材／配置与联合收尾项仍独立待办。未构建Player、未归档。

## 周二首亮连续交谈声（2026-11-16）

本次完成本change的12.1–12.2，进度11/19；原1.1–1.3和5.1–5.5八项整体待办保持。动画起点由gameplay change的5.1–5.2单独负责，不把本次局部验收记为S06／S10联合验收。

现有S04_CoworkerMurmur.wav、loop配置、0.60音量、距离／路由均保持。声音改为消费PostOfficeWeekCoworkers.TuesdayConversationStartAt，从周二第8秒黑幕内起播并完成原0.18秒淡入，首亮已有声音；录音到尾连续回绕，镜头变化和分信暂停不重播。原14.7秒离场前淡出、每人脚步、门声及其他日期保持，未重挂或保存场景。

### 程序与实际输出

- Unity编译通过；完整自然S04观察3158帧，无专项失败。交谈约8.005秒起播一次，首个实际输出约8.067秒；首个渐亮帧约8.614秒、镜头仍朝桌面，此时源音量0.60且真实RMS约0.00826。8.6–10秒内有62帧实际交谈输出，录音跨一次循环且没有重复起播；离场前按原规则收声。
- 两名同事各8个步点、开门／关门各一次；房间声与其他日期保持，V05接管后四个周二源停止。提前动画对应结果见H3S04AutomaticMontage.md。
- 29项生命周期检查通过：早期亮场和跨循环后的暂停均冻结游标，恢复不重头；声音组件在暂停中禁用不复活旧音，重新启用只存在一份有效声；取消／Restart清理角色、遮罩与声音。
- 最终独立录制约10.389秒实际混音与交谈源输出，0采样丢块；有效交谈稳定区间没有低于0.001 RMS的100ms静音窗，跨一次回绕，源峰值约0.10739。程序起停／输出已验；最终音色和主观响度由用户复听，不把数值验证写成用户听感批准。

### 试听与工具边界

最终试听只用Library/CodexS04TuesdayReveal_20261116/tuesday-game-mix-clean.wav（场景实际混音，包含原工作／环境和随后脚步／门声），以及tuesday-voice-loop-clean.wav（交谈专用源）。后者离场后转为静音是正常收声，不是循环故障。

带截图的早期录制发生2次取样丢块；一次录音工具缓冲区超过本Editor的16384上限，产生PipelineEvaluation的GetOutputData错误并录出空白。已改为已验证的8192窗口，重新录制通过；这些旧工具日志保留，前两份录制不作声音验收证据。生产代码不使用该取样接口，本批未因此更换音源或素材。

手动复核：从现有S04入口进入，周二首亮时镜头仍在桌面就应有持续人声；转到同事处不重新起音，至离场收声，Esc恢复继续同一录音。核对原开关门及49秒出口。证据与方法见同目录natural-result.json、edge-result.json、recording-result.json、recording-analysis.json、preservation.json和editor-before／after.json。

### 文件与现场保护

运行修改仅Assets/Scripts/PostOffice/H3/PostOfficeS04EventAudio.cs，依赖gameplay的PostOfficeWeekCoworkers.cs只读起点；本说明及gameplay说明、两个change各四份规划／任务同步。无新增Assets或Add／Delete，不修改场景、配置工具、原录音或Importer。

已退出Play，原S04起点、作者未保存场景、选择与运行设置恢复。3364个Transform、19个AudioSource和144份保护文件保持；字体缓存未改。未构建Player、未提交或归档，原8项待办保持。

## 剩余素材与配置项收尾（2026-11-16）

本轮恢复原1.1–1.3、5.1–5.5八项整体工作；前节“原8项不在本批推进”保留为前一批的范围记录。本轮用户已另外授权联合Play、配置保存及必要编译，不修改已归档H5或新版Kx主线。

### 最终素材用途与选段

| 用途 | 原素材／区间 | 当前游戏资源与规则 |
| --- | --- | --- |
| 周二人声 | o_ciz的Hallway_1公开预览4–8秒 | S04_CoworkerMurmur.wav，4秒单声道滤波版；AMBIENT，0.60，周二8秒黑幕内起播，14.7秒离场前收声 |
| 周二两人脚步 | SFX_S01_DISTANT_FOOTSTEPS.wav，0.135–0.460／0.535–0.875秒 | S04_NPC_Footstep_A／B，0.325／0.340秒单步；各自定位SFX，1.00，随实际步态而非整段多步循环 |
| 主管／S10同事脚步 | SFX_PLAYER-WALK.wav，0.315–0.590／0.735–1.010秒 | S06_Supervisor_Footstep_A／B，各0.275秒；独立定位SFX，0.70；到位即停，不占用玩家步行源 |
| 开门 | SFX_DOOR_OPEN.wav，原完整0.958333秒 | S04门0.95、S06门0.90，实际打开才单次播放，复位不响 |
| 关门 | CloseDoor.wav，原完整0.792458秒 | 周二门0.95；主接触提前量0.35秒，原动画不等录音 |
| 包盖 | spidervis的bag_open公开预览0.9–1.5秒 | S06_Bag_Open.wav，0.6秒，只取短开合／衣料动作，舍弃后续取照片声；SFX，0.90，有效开盖一次 |
| S10秒针 | S10Clock.wav的1.708979–9.729833秒 | S10_Clock_Loop.wav，8.020854秒、8个原速滴答，单声道／有限增益／3ms边缘淡化；首句才起播，全黑后停止 |

以上12份原始／派生WAV均为48kHz、PCM16；五份用户原始录音为双声道，选用的七份派生版为单声道，均有非零且未数字削波的样本。原玩家脚步和S10Clock及派生版校验值与原制作记录一致；本轮不加工、覆盖或改Importer。有效起音的数值阈值见material-audit.json，阈值测量不等于人耳听感。

2026-11-16重新核对两位作者的Freesound来源页，均标注CC0：[o_ciz／交谈](https://freesound.org/people/o_ciz/sounds/475647/)、[spidervis／开包](https://freesound.org/people/spidervis/sounds/406130/)。沿用原已交付选段，无新对白、提示音、音乐、长拉链或无关取物声；各原预览SHA256、处理和许可链接保留在前文及Library原制作记录中。

### 可重复配置

S04EventAudioSetup、S06EventAudioSetup、S10EventAudioSetup各执行两次；7项检查通过。执行前后场景字节一致，所有3364个Transform和19个AudioSource保持，现有Clip、个人音量／距离／路由不被覆盖，没有重复音源。引用已保存；原H5S10CoworkerSetup默认指向S10_Clock_Loop，未运行会重新摆人物的整场配置工具。

核对文件：本说明、event-audio的tasks.md及已checkout的PostOffice场景；配置验证没有产生场景内容差异。不新增Assets、Add／Delete或新系统。

### 两种S10自然结尾

Later及WorthDeliver均从独立Editor入口自然完成分信／同事／回应／12秒回拉／3秒渐黑／感谢及菜单返回，并再次Play确认无旧滴答。Later 28项、WorthDeliver 15项检查通过，包含实际脚步／秒针输出、互斥便条／信堆、两次投新篮和七封预摆；Later另覆盖脚步与秒针暂停续播。首个有效滴答分别约0.069／0.053秒，时钟各只启动一次，两个约15秒结尾混音均0丢块。

本轮完整S04→S06、街区卸载和其他中断结果已补齐，详见下方共同验收收尾。所有旧批次证据保留，不以独立S10替代新版Kx主线联验。

### 共用声音边界与共同验收结果

本轮剩余八项已全部完成，当前19/19。专用逻辑采用已有PostOfficeS04EventAudio、PostOfficeS06EventAudio、PostOfficeS10EventAudio三个组件，加上原S10Coworker秒针源，不新建一个全局声音时钟。各自读取真实周采样、角色行走距离／步态和有效开包／开门／首句事件；按局／动作去重、暂停续播、失效清理，不复活随机背景脚步或占用原玩家行走源。

本轮185项Play检查全部通过，另有7项配置和7项素材校验：

| 验收 | 本轮结果 |
| --- | --- |
| Later独立S10 | 28项；真实脚步／首句秒针、互斥道具、两封入新篮和七封预摆、脚步／秒针暂停、12＋3秒结尾、感谢／菜单／再次Play清理 |
| WorthDeliver独立S10 | 15项；同一音频及结尾规则，独立物件配置保持 |
| 完整S04→S06 | 63项；自然完整49秒及原周六桥接，周二交谈／脚步／门声、周三循环雨雷和房间声，V05／V06开发跳过进入S06，真实Next等待10.5秒、开包与三信、门声去重，暂停／Restart |
| S06声音禁用与实际出街区 | 19项；暂停／开包／门声中的禁用不重播旧事件，原门口触发Loading并实际加载Ch2_Dev，邮局事件源卸载前停止且不带入街区 |
| S10清理及S01／S02短查 | 26项；脚步禁用、暂停中取消秒针及Restart；S01保留坐姿房间声和原拾信Cue，S02有效预摆桌面后用真实QA键盘WASD起身／行走及Esc暂停恢复，玩家脚步有真实输出且停止即收声 |
| S04暂停／重开 | 34项；交谈、行走／开门和关门暂停游标／时钟冻结，恢复续播，Restart不带旧声进入S01 |

两版结尾各约15秒实际混音均有15次滴答，间隔约0.99–1.03秒，无额外断档／数字削波。S04周二／周三、主管、开包和门声的本轮混音也均有非零输出且无削波、无取样丢块。维持现有个人音量和距离参数；程序、动作定位和实际输出通过，最终主观音色与整体平衡仍可按下方录音复听反馈，不把数值验证写成用户已批准听感。

### 试听、复查与方法边界

本轮实际录音位于Library/CodexPostOfficeEventAudioCloseout_20261116：

- tuesday-joint-game-mix.wav：约10.389秒，含周二人声、工作、脚步与门。
- wednesday-joint-game-mix.wav：约8.576秒，周三雨雷及原办公室／工作声。
- supervisor-game-mix.wav／bag-game-mix.wav／door-game-mix.wav：约2.752／1.088／1.195秒，S06三个动作。
- Later-ending-mix.wav／WorthDeliver-ending-mix.wav：两种S10完整约15秒收束，仅保留秒针。

手动复查：S04起点自然到周二／三；经原开发Skip继续S06，等待Next、开包收三信后出门；S10起点分别选Later／WorthDeliver，核对首句秒针和菜单静音；声音中按Esc后恢复。配置入口仍为前文三套菜单，重复执行不新增音源，原随机背景脚步保持关闭。

方法边界：完整自然S04已执行；V05／V06使用现有开发Skip检验接缝，不重验电影内容。S06与S02的个别中断探针使用既有阶段／桌面准备接口建立前置，测试体曾临时重置到通道或门口，实际点击／WASD／Esc与原加载器正常运行；没有将这些夹具记为从V00完整人工游玩，也不对正在替换的信模型作美术验收。S01原本是坐姿，仅核对其房间／原交互声，实际行走验证在S02完成。

初次配置比较工具把Vector3直接交给通用JSON导致递归，发生在配置执行前；另一次输入工具没有重新准备S02结束桌面，且原InputSettings引用在重置期间失效，产生前置／清理日志。已用基础数值数组、正确的桌面前置和独立输入设置备份纠正，最终上述检查通过。早期记录及日志保留，不计为通过证据；未因工具错误修改游戏脚本。

### 最终文件清单与保护

- 内容改动：Docs/PostOfficeEventAudio.md、openspec/changes/1113-henry-refine-postoffice-event-audio/tasks.md。
- 已按授权重复配置／保存PostOffice并恢复原预览。场景和.meta最终字节与开工一致，目前均处于Edit，未擅自revert；交由用户审核开单。
- 原3364个Transform、19个AudioSource、511份保护文件保持，含全部邮局运行代码／配置工具、原声音及Importer、字体缓存、主规格、Packages和ProjectSettings。没有新增Assets、音频、脚本或Add／Delete。
- 已退出Play，原S04入口、结局预览、选择、输入设置、后台运行false、帧率-1、AutoTick关闭／0ms等均恢复；场景保存且无未保存标记。
- 无Player构建、Perforce提交、归档、主规格同步、DevPlan回写或新版Kx主线联验。

原始证据：configure-result.json、material-audit.json、play-summary.json、各checks.json、pause-restart-result.json、joint-mix-analysis.json、ending-mix-analysis.json、editor-before／after.json、preservation.json及录音；均只在实际Library下，不加入Assets或待提交文件。

补充开单说明：Perforce仍显示PostOffice场景相对depot有差异，但当前文件与本轮开工备份逐字节一致，原有本地内容已完整保留；场景.meta没有内容差异且当前处于Edit。未自动revert。未交付的S10对白VO等剧情语音不属于本change的事件音范围，仍保留缺口；Player构建及新版Kx主线联验未执行。
