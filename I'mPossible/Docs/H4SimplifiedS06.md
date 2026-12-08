# H4：简化 S06 挂载与验收

> **2026-11-24 交互调整。** 主管面板沿用正式 Ch2 的 `>>>` 样式。全画面左键短按逐句推进，两句均等待点击。查看 Emilia 的信时，点击信件外侧会让信滑出画面右下方，并在收起时播放纸声。包内由三封逐封减到零，第三封收完后自动开门。涉及 Next 的旧测试和配置说明保留为历史记录。

> **2026-11-10第23批。** 当前街区已更名为`Ch2_Dev`。邮局侧运行时默认值、保存的`streetScene`及主管UI配置来源路径统一同步；三信／门口／Loading规则和街区自身入口保持。旧CompactDistrict_dev验收名仅代表历史版本。

> **2026-11-10入口更新。** Henry在`refine-postoffice-chapter-one-experience`第22批移除V07空房占位。当前V06自然结束／DEV跳过／失败回退后直接经已有遮罩接入S06，不显示空房图或等待5＋1秒。下方历史验收中V06／V07连播属于此前版本；主管Next对白、短路线、起身站位、开包收信和街区入口保持。

第22批已完成，当前61/61。编译及49条专项Play通过：V06实际播完到349／350帧，片尾与S06就绪同帧、遮罩alpha1，原主管首句／Next入口可见；跳过、失败回退、暂停、下游禁用安全黑场、取消／Restart和重复通知通过。旧Editor原生视频起播异常在有序重开同版本后恢复，失败记录保留；本轮不将隔离探针当自然播放或重跑整章。场景仅清除旧V07对象／引用／参数，其他美术、音源、S10起点及NewLetter选择保持。详情与文件清单见[当前S05接续验收](H4V06StreetBridge.md#第22批验收2026-11-10完成)，本地证据Library/CodexV06DirectS06_20261110；未构建或提交。

> **2026-11-04 主管对话框更新。** Henry在`refine-postoffice-chapter-one-experience`第20批追加本项，原H4归档不重新开启。主管到桌前后改用街区当前NPCSubtitlePanel的独立副本，保留黑色半透明背景、AlegreyaSans-BoldItalic字体及说话人／正文／Next布局。先显示`I've brought Emilia's things over for you.`，点击Next才显示`Take your time.`，再次Next后才黑幕起身；两句不再按旧3＋2秒或街区8秒自动推进。

本批已完成，change57/57；编译及main17＋edges22共39条专项Play检查通过。两句各等待8.5秒、实际Next输入、末句黑幕起身／FindBag、暂停／重开／禁用／重复进入、1280×720与960×720中英显示已验；额外两句四条排版与源UI样式对比通过。原3211个Transform及285份保护文件保持，新增六个UI物件，重复配置与Play前后保存场景字节保持。详细方法与截图在Library/CodexS06SupervisorPanel_20261104/verification.md；本批未重跑街区或完整开包／收信流程，原逻辑不改。Editor已恢复S04起点、非Play／非暂停，未构建或提交。

当前工作区没有NPC版独立prefab；Henry确认直接复制街区NPCSubtitlePanel；当前来源为Ch2_Dev（原CompactDistrict_dev），导览用UI_IntroSubtitlePanel.prefab及街区任务逻辑保持。复制时临时只读打开街区后关闭，不保存街区。S06 Canvas已添加GraphicRaycaster，以便操作Next；原查包提示、路线、站位和美术姿态保持。

仅需重接这一个UI时使用`ImPossible → PostOffice → H4 → Configure S06 Supervisor Dialogue Only`。这个专用菜单不会重新设置主管路线、站位、包与信碰撞；通常已挂好，无需重跑。旧`Configure Simplified S06`仍是全量重建工具，继续遵守下文勿覆盖手调锚点的限制。源UI复制后独立维护，Kx之后修改源场景不会自动覆盖本副本。

> **2026-11-03已归档，41/41。** [归档记录](../openspec/changes/archive/2026-11-03-implement-h4-postoffice-chapter-two-entry/tasks.md)保留取消原9.1–9.4的决定；新S05／S06主规格已同步，街区主规格和游戏逻辑保持。后续正式视频／声音等素材另起change，P4归档开单待Henry审核提交。此前41/45及“剩余9.1–9.4”文字属于本次范围撤回前记录。

2026-11-02，Henry 确认在 `implement-h4-postoffice-chapter-two-entry` 实施。本段替代旧钥匙／储物柜／装备操作；原 GameDesign S06 的“接手 Emilia 留下的路”仍保留，改为主管到桌前谈话、推车开包、收起三信后出门。

## 当前玩家流程

`第一章最后盖章／黑屏 → V06 → 遮挡下直接接S06 → 坐姿主管来访 → 两句背景框对白／>>> → 黑幕 → 桌边站姿 → 开包 → 收起三信 → 自动开门 → 走到门前 → Loading... → 街区入口`

- 主管是场景现有 `Character_BusinessMan_Suit_01`。按主管骨架路径适配已有同事的简短步行／交谈循环，不替换模型、不新增配音。
- 推车和包是原 `S06EmiliaObj`，只在 S06 起身后显示。准星瞄准包、近距无遮挡左键开盖，盖打开后才能拿信。
- 从最上层起逐封点信，模型浮到镜头前；三封信初始以地址面正立朝向镜头（2026-11-03按Henry要求改为原展示面的另一面）。鼠标左右拖翻，点击信外即可收起并消失；没有翻面门槛、E 或关闭按钮。
- 三封全部收取才自动开门。没有倒计时催促玩家，没有装备包按钮；蓝屋信不变成街区第三投递任务。
- 当前批次沿用 Kx 独立入口／导览和开发初始化。正式同局旁路、包带及未读补特写仍是 H4 后续待办，不能将“场景加载成功”当作这些功能已完成。

## 已保存的场景配置

场景为 `Assets/Scenes/PostOffice.unity`，新增逻辑根 `H4 S06 Emilia Bag`，原美术根与位置保持。

`PostOfficeS06Controller` 绑定 S05、既有玩家模式、ControlGate、门、主管、路线、站位、推车、包盖、三封信与独立 S06 Canvas。S05 在V06完成后通过`IsReadyForS06`直接交接；S06先接黑场和锁再释放旧面板，下游未配置／禁用时仍保留安全黑场。

仅当需要重新接线时，在非 Play 的 PostOffice 中选择：

`ImPossible → PostOffice → H4 → Configure Simplified S06`

该菜单要求场景已 checkout，配置并保存场景；会更新 H4 自己的默认路线／锚点，不要用它覆盖你之后手调的 H4 路线。通常无需再执行，已挂好。

可在 `Supervisor Route` 修改路径点；站位是 `S06 Standing Pose`，出口接近点是 `S06 Door Approach`。主管只在其来访阶段运行原根移动／骨骼采样，谈话后黑场收回。没有根运动、NavMesh 或对其他 NPC 的逻辑改动。

包盖绕现有后边轴旋开。三封信保持包内原位叠放，闭包时已经渲染但不可点击，由包盖自然揭开；开完才启用点击。已移除原6.5cm上抬，开盖时不再弹出信叠。信模型是 XY 平面，检查时有独立的模型朝向适配，不改变已有 S01 模型方向。

## 资源对应

| 用途 | 当前资源 | 状态 |
| --- | --- | --- |
| V06 | `Assets/PostOffice/Video/V06.mp4` | 正式片源，保持完整播放 |
| 原V07图片 | `Assets/Resources/PreviewPics/ch2-p5.png` | 当前流程不再使用，保留共享文件与Importer |
| 主管 | 场景 `Character_BusinessMan_Suit_01` | Henry 已摆放；无主管 VO |
| 步行／交谈 | `Assets/PostOffice/Animations/H4Supervisor/PostOffice_Supervisor_Walk.anim`、`PostOffice_Supervisor_Conversation.anim` | 从WeekCoworkers原循环适配路径，不改源资源 |
| 包／包盖 | `Assets/PostalOfficeART/Models/bag.fbx` | 原位模型 |
| 信模型 | `Assets/PostalOfficeART/Textures/letternew.fbx` | 三封复用外形，原内容不改 |
| Q1Letter | `Assets/PostalOfficeART/Textures/new letters/Materials/CinemaS.mat` | 电影院／Q1 |
| Q2Letter | `Assets/PostalOfficeART/Textures/new letters/Materials/HotelS.mat` | 当前 RoseBadge；场景名 Q2 不代表旧 Q2 身份 |
| BlueHouseLetter | `Assets/PostalOfficeART/Textures/Blue.mat` | 蓝屋物件 |

收取与实际便条可见分开记录。仅打开后直接关闭不记背面已读；背面稳定展示后记录本段可见结果。本批不向街区伪造阅读或投递完成。

## Henry 的复查步骤

1. Play，正常经过V06，片尾直接接S06；快测可使用原开发起点及已启用的DEV视频跳过，V06跳过同样直接接S06，不再有V07。它只缩短测试准备，不是从V00自然全流程的证据；本批测试后保留用户原开发起点。
2. V06结束后保持坐姿，看主管从近处走约1.7秒到桌前，门关闭、两位同事工作。对白先显示`I've brought Emilia's things over for you.`，带`>>>`提示，等超过8秒也不跳句。左键短按画面任意位置，下一句为`Take your time.`，再短按才隐藏面板并黑幕起身。黑幕后站在原桌后较远处，显示查包提示和准星，需要自己走近。
3. WASD 靠近包，瞄准时提示 `Click to open Emilia's bag.`；左键应平滑开盖，不能隔盖拿信。
4. 逐封点击：CinemaS／HotelS／Blue初始地址面正立，另一面可拖翻查看。点击信件外侧，当前信封约0.3秒滑向画面右下方，收起时响一次纸声，包内逐封减少。任意一面朝前均可收起。便条一面稳定可见约0.25秒后记录阅读。
5. 未收齐先去门口不能离开；收齐三封包空、门自动打开、提示 `Go outside.`。走到门前出现黑底 `Loading...`，自动进入原街区导览／玩法。
6. 在对白期间，分别短按箭头和面板外侧，两处应各推进一句。尝试拖动、按住以及暂停内点击，验证符合短按才推进。收信时暂停应停在当前姿态，恢复后继续滑出。Restart 后重新进入 S06，面板、包内信件及门恢复初始状态。

新增文本 key 为 `DLG_S06_SUPERVISOR`、`OST_S06_FIND_BAG`、`OST_S06_OPEN_BAG`、`OST_S06_INSPECT_LETTERS`、`OST_S06_EXIT`。沿用章一 BoldItalic、冷白描边与布局风格，不动时间／星期和材质文字。

## 验证记录

本轮编译通过；五组专项Play共108项、额外准星阶段2项，合计110项通过，最终成功组没有新增游戏运行错误。另有EN／ZH两种布局宽度20项文本preferred-layout测量通过。模型朝向和包沿遮挡已通过截图复查。

主管路线自然执行；S05接缝测试从FinalStamp准备局开始，DEV明确跳过V06，V07按当前5＋1秒自然完成。没有把此结果当作从V00重跑两路整章或正式V07验收。恢复矩阵的快速阶段准备与正常路线证据分开记录。

实际WASD绕过家具行走约6.26m后一次加载街区，原导览仍播放，一个有效AudioListener；当前Street开发初始化将generation从12变13，这是已确认沿用的行为。另测请求已发出时Restart，旧Street根在Start前被禁用，遮挡下返回PostOffice／V00，没有旧S06状态。

原3191个Transform的父级／姿态／缩放／active保持，新增14个逻辑／UI对象；120份保护文件一致，重复配置场景逐字节相同。最后Editor保留原S04起点，非Play／非暂停，场景干净，正常演出参数与原后台／FPS设置已恢复。

当前change **36/43**；余2.3、3.1–3.2为完整两路／媒体验收，9.1–9.4为后续正式同局Street／真实阅读／包带／补特写，不能补勾。正式V07、公寓环境声、主管VO仍待交付。

本地详细证据：Library/CodexH4S06_20261102/verification.md与各json、截图，不Add到Perforce。本轮无Player构建、提交或归档。

## 本轮改动文件

- 运行脚本：Assets/Scripts/PostOffice/H4/PostOfficeS06Controller.cs、PostOfficeS06Target.cs（新增及.meta）；PostOfficeS05V06Bridge.cs（V07交接）；PostOfficeH4SceneLoad.cs（入口边界注释）；Assets/Scripts/PostOffice/H3/PostOfficePlayerModeAdapter.cs（遮挡下指定站位，原S02条件保留）。
- 场景／配置：Assets/Scenes/PostOffice.unity；Assets/Editor/PostOffice/H4S06Setup.cs及.meta；Assets/PostOffice/Animations/H4Supervisor/的步行／交谈.anim、各.meta及文件夹.meta。已有H4V06BridgeSetup开单为前批保留，本批不改其实现。
- 文本：Assets/Resources/Localization/en.json、zh.json各增5个key，原条目保持。
- 规划／说明：本说明、Docs/H4V06StreetBridge.md、H4的proposal／design／两份spec／tasks，以及上级docs/ImPossible_TheUndelivered_DevPlan_Simple.md。
- 所有QA脚本／截图仅在真实Library/CodexH4S06_20261102/，未P4 Add；Kx、Shared、Build Settings和版本文件120份哈希保持。

## 2026-11-02 本批S06呈现优化

主管改为前方侧面近距离1.73秒走近、闭门入场，两句英文依次停留3秒和2秒；整个S06两位同事在原座位循环工作。站位改为(-0.55,0.045,4.0)，镜头朝包约12.65°下俯／211.54°水平角；这是可编辑的H4锚点，不移动玩家桌或推车。包在视野中但超出2.8m点击范围，需要走近。

本批60项Play通过（三组34／12／14）；逐帧采样与截图确认信在开盖前已有、不移动、不延迟弹出，仍须全开后才可点。三封正常收起、开门、Loading到原Street，暂停／Restart／禁用、S01和S04原NPC规则保持。原位信叠与材质不改。只有三个H4锚点变动，119份保护文件一致，无新增资源Add。详细证据Library/CodexH4S06Polish_20261102/verification.md。当前36/43，余7项与素材缺口不变；未构建／提交。

新增来访文字key：DLG_S06_BELONGINGS，EN为I've brought Emilia's things over for you.。原提示／字体不改。PostOfficeAmbientWorkers新增独立S06呈现入口，原S01与S04规则继续由原所有者控制。


## 2026-11-03 三封信初始展示面

仅S06检查目标旋转增加180°偏置。CinemaS、HotelS、Blue现均先显示From／To地址面且文字正立，原封口／章面需拖翻查看；位置、大小、包内原姿态及材质保持。新初始面贴有Emilia便条，拿起后稳定可见约0.25秒才记录已读，翻面后跟随真实可见面，不将收取自动当已读。

本轮编译与67项短时Play检查通过，已复核三封正面和两封反面截图；两个方向在两面均正确、最高240°/s、信外收取和Restart保持。可在S06开包后逐封点击检查：先见正立地址面，拖动翻面，再点外侧收取。无需重新挂载或配置场景。隔离准备／DEV跳过上游视频不计完整主线回归，详细证据Library/CodexH4S06LetterFace_20261103/verification.md。本change当前38/45，原7项待办不变，未构建／提交。


## 2026-11-03 H4剩余测试完成

2.3、3.1、3.2本轮通过，当前41/45。四组162项Play检查（媒体11／中断49／两路38／入口64）；Follow与Stay均通过实际选择后自然汇入晚餐、周循环、V05／最后落印／黑屏，再完整V06／V07到S06一次。独立S01与连续入口分别完成五封桌面操作及自然自动尾段；仅V00／V01使用显式DEV跳过，不能称本轮自然V00整章重验。

V06片源缺少正式稿7:12提醒／来电／医院段，Henry确认本轮只完成播放、音轨、失败回退技术验收，正式剧情素材／最终音频留后续。正式V07成片、公寓声和主管VO亦未以占位冒充完成。99份保护文件保持，Editor已退出Play并恢复原设置，没有运行代码或场景改动；证据Library/CodexH4Acceptance_20261103/verification.md。

剩余9.1–9.4：正式同局Street来源与导览旁路、阅读／蓝屋／包带跨场景状态、一次未读补特写及对应Street／Hub／双任务／独立重开联合验收；它们需要实际接线开发，保持未勾选，本次不改Kx、不提交或归档。


## 2026-11-03 Henry取消原Street扩展并完成归档

原9.1–9.4已明确撤回：同局来源／七图旁路、跨场景阅读／蓝屋／包带、任务节点未读补特写及相应联合验收均不再属于H4。保留取消记录，不标成已实现、不默认迁移后续。现有Street入口／导览与游戏逻辑保持；本change修订为41/41，已归档到openspec/changes/archive/2026-11-03-implement-h4-postoffice-chapter-two-entry，Perforce待Henry提交。此前41/45及相关剩余工作描述是本次取消前的历史状态；正式视频／声音等素材缺口继续如实记录。

## 第23批：Ch2_Dev出街区修复与验收（2026-11-10）

改动：
- PostOfficeS06Controller：DefaultStreetScene=Ch2_Dev，streetScene使用该默认；Cancel使用Unity对象!=null后访问同事／门／opening，避免卸载时MissingReference。
- H4S06Setup：新配置目的地使用相同常量，缺失主管面板时的来源为Assets/Scenes/Ch2_Dev.unity。未执行覆盖路线／站位的全量配置。
- PostOffice保存的streetScene从CompactDistrict_dev改为Ch2_Dev；相对作者快照仅此一行。
- StreetChapterTwoIntroController：仅场景名条件和错误文本两行改为Ch2_Dev，任务／导览内容和时序不变。
- 四份当前规划与Docs/H4SimplifiedS06.md记录现行范围。旧试玩卡仍停用，历史归档不改。

最终Play实际通过25项检查，错误0。测试以显式DEV跳过V06建立S06入口，之后使用真实Input System点击两句Next、WASD走到包前、实际开包与拿起／信外收三封信、自动开门、实际走到门口触发一次Loading。成功加载Assets/Scenes/Ch2_Dev.unity，旧场景名没有加载请求。Loading仅一次并释放，邮局原音源／VideoPlayer不残留；街区导览State=Playing且IsBlocking=true，截图ch2-arrival-reviewed.png已目视确认原导览正常。没有完成Kx任务或改变其流程，不将本轮算作街区玩法联合验收。

目标场景有32条现有BoxCollider负缩放警告，目标场景磁盘完全未改，本轮不处理这些碰撞；详细日志留在s06-ch2.json。

修复前实际错误保留attempt3-real-handoff-errors.json：邮局卸载访问已销毁同事；导览只接受CompactDistrict_dev而回退。修复后均不再出现。另保留两次夹具记录：房间声已有渐淡，不能在加载首帧断言isPlaying立刻false；Next必须等显示首帧／按钮布局就绪才注入点击。最终按实际契约复验，没有为消除夹具错误修改声音或对白。

编译两轮均0错误／0编译警告，工具仅提示现有Pipeline旧命令名，未升级。

恢复：Edit、PostOffice干净、原S04开发起点、原PostOffice场景资源选择、后台false、fps-1、TimeScale1、Listener音量1／未暂停、零临时输入设备。3326个Transform和11音源无差异；178份保护文件只有上述三份代码及PostOffice场景改变，其余包含Ch2_Dev和ProjectSettings／Build Settings均保持。退出Play出现dirty标记，先另存Library并逐字节确认与已保存场景相同，再保存清除标记。

未新增Assets资源或P4 Add／Delete，未构建、提交或归档。

人工复核：沿S06两句Next→开包→收起三封信→走到自动打开的门口；应看到黑底Loading，随后直接出现Ch2_Dev原导览。无需修改Build Settings或运行全量S06配置。当前Editor已恢复原S04起点，正常从V00体验时可改回FromBeginning。
