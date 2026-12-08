# 蓝屋调查实现交接（2026-11-09，按用户本轮修订）

## 入口与完成状态

Change：`1109-kx-ch3-blue-house-investigation`；Unity 6000.3.23f1。入口为 `Assets/Scenes/Ch3_Dev.unity`，保留 Player 原开发站位。

实现与交接任务完成；任务 2.1、2.2 仍待用户在 Editor 手动验收。该阶段终点是完整结束蓝屋九句对白，写入 `SharedStateStore.BlueHouseChecked` / `IslandClueHeard`，一次通知下游渡轮信息阶段。尚未实现的后续渡轮、双便签、选择或结局不在本批范围。

## 玩家行为

- 按 **1** 查看蓝屋信，左右拖动翻面，再按 **1** 或点击外部收起，与 Ch2 实体读信规则一致。周日便条保留在蓝屋信上，没有独立按键、独立 note 模型或额外正文框。
- 信件入口使用 `UI/LetterHub`，从实际 Ch2_Dev 的 HubContent 复制原布局，保留一个 BlueHouseCard。卡片显示蓝屋原信预览、名称、待处理状态与按 1 提示；探索显示，检视／交谈／暂停／禁用隐藏。hub 不接入固定双任务的 DistrictDeliveryHub，不写 Q1 / RoseBadge 状态。
- 查看提示直接复制 Ch2 的 `StampedLetterInspectionCanvas`，沿用原布局、字体、hint 文案 `ch2.letter_inspection.exit_hint` 和 outlineWidth 0.16。探索区只使用原 `district.hub.inspect` 的按 1 提示，E 仅用于门口世界交互。
- 到用户替换后的 Bluehouse 门前按 **E**，按 Ch2 便利店过程走到玩家交谈点，敲门、等待 0.65 秒、开门；NPC 从门内穿过门口走到门外上层平台，关门后开始九句对白。
- 字幕直接实例化 `Assets/Prefabs/UI_NPCSubtitlePanel.prefab`，使用 Ch2 的 `DistrictConversationPanel` 和 `DialogueSequencePlayer.AdvanceInput`。保留 prefab 原 880×136 面板、844×40 正文、字体和按钮布局；复用说话人解析、每页两句、有效鼠标 Next、每页 8 秒自动推进、暂停及防持键逻辑。没有独立的 Ch3 Next 实现。
- 对话期间的控制仲裁、玩家定位和镜头朝向与 Ch2 一致。Esc 可取消后离开并重新敲门。读信不会写 Q1 / RoseBadge 完成、不会改变原信归属。
- 只有第九句正常结束后才记录两项状态。正常交谈结束后 NPC 转身走回门内、隐藏、关门；再次敲门可以重看对白，但不重复发布完成。
- 取消、禁用、重开或旧代次失效时，取消自己的协程和对白、释放 UI 鼠标租约与 foundation 呈现租约、停门音效、恢复关门姿态，并将 NPC 复位到门内隐藏。重开只清本批 Ch3 状态，不重置 Ch2 会话。

## 场景与 Inspector 引用

场景中的实际拼写为 `SeashoreEnviroment/Bluehouse`，不是 Environment；本批未改名。

| 绑定 | 实际对象 |
|---|---|
| chapter | 原 `Ch3Foundation` |
| chapter.blueHouse / houseTarget | `SeashoreEnviroment/Bluehouse` 及新增 Chapter3InteractionTarget |
| houseDoor / interactionCollider | `SeashoreEnviroment/Bluehouse/Door_BlueCottage_Right` 的原 Transform / BoxCollider |
| 门口提示与范围 | `Ch3BlueHouseInvestigation/DoorAnchor`，约 (-169.8355, 3.8230, 61.1066)，绑定原门 Collider 中心 |
| residentInside | 约 (-170.2458, 2.6650, 60.3622) |
| residentDoorway | 约 (-169.8355, 2.6650, 61.1066) |
| residentStand / residentFacing | 门外上层平台，约 (-169.5941, 2.6650, 61.5445)，朝向 (0, 28.86, 0) |
| playerStand | 约 (-168.7735, 1.5239, 63.0333)；实际玩家胶囊随碰撞面落地，按 Ch2 只对齐水平坐标 |
| residentAnimation | 原 `NPC_BlueHouse` 上的 ConvenienceOwnerAnimation；旧 NpcInteractionAnimation 已移除 |
| resident 初始姿态 | 位于 residentInside，朝向门外，GameObject 初始 inactive |
| conversationPanel | 私有序列化 DistrictConversationPanel，root / speaker / body / next / nextLabel 全部绑定到 Ch2 prefab 实例 |
| UI 根层级 | `UI/HouseConversation`；UI 为场景根 Canvas，保留原 ScreenSpaceOverlay / sortingOrder 100 / CanvasScaler / GraphicRaycaster |
| 单信 Hub | `UI/LetterHub`，CanvasGroup / VerticalLayoutGroup；根大小 370×178，只保留 BlueHouseCard、InspectionHint、MovementHint |
| 信卡预览 | `UI/LetterHub/BlueHouseCard/EnvelopePreview`，使用原 Blue.jpg，UV rect 保留 Ch2 的 (0.09, 0.51, 0.82, 0.46) |
| blueHouseLetter | 原独立 Ch3 蓝屋信实例及其附带便条，初始隐藏 |
| hint / hintText | `Ch3BlueHouseInvestigation/InspectionCanvas/ExitHintPanel/ExitHint` |
| FerryTimetable | 用户指定的 `SeashoreEnviroment/TimeSign` 及其原 BoxCollider，替代已删除的 TimeBoard |
| knock / open | 原 `SFX_DOOR_KNOCK.wav` / `SFX_DOOR_OPEN.wav`，经 foundation 的 StreetAudioFeedback 和原 SFX Mixer 路由 |

`NPC_BlueHouse` 的 Chapter3InteractionTarget 保留且 available=false，避免出现绕过敲门的独立谈话目标。目标绑定诊断使用 includeInactive=true 解析父级身份，允许住户初始在屋内隐藏；实际选择仍要求目标有效且可用。

蓝屋原门、建筑的 BoxCollider 不改变。原 `Stairs_BlueCottage` 没有碰撞体，本批只在该场景物体添加引用其原网格的非 convex MeshCollider，支持玩家台阶与 NPC 落脚；没有修改 FBX、网格资源或美术 Transform。NPC 站在门外上层平台，避免在交谈时跨站台阶边缘。

## 可重复配置

菜单：`ImPossible/Chapter3/Configure blue house investigation in Ch3_Dev`。仅允许正确场景的 Edit Mode，先以 p4 CLI 确认场景 edit / add。重复配置复用现有根、组件、原门 Collider、楼梯 Collider、prefab 实例、信和读信 Canvas，不重复创建；门绑定未变时保留已调整的路线锚点。

按用户要求，HouseConversation 已整理到场景根 `UI` 下；保留原 Canvas、字幕 prefab 和 Next 对象身份、布局及脚本引用。配置工具优先复用根 UI，并迁移旧的调查根下 PresentationCanvas，避免重新配置后把字幕放回旧层级。

蓝屋世界交互提示由 `SeashoreEnviroment/Bluehouse` 的 Chapter3InteractionTarget.promptAnchor 指定，当前指向 `Ch3BlueHouseInvestigation/DoorAnchor`。位置等于门原 BoxCollider 的世界 bounds.center，无额外显示偏移，约 (-169.8355, 3.82319, 61.10656)。该锚点目前也被 rangeAnchor 共用，因此移动会同时改变提示位置和交互距离判断中心。

foundation 配置工具也改为解析新 Bluehouse 和原门 Collider，避免重新引用用户已替换的 placeholder。

## 本轮运行报错修复

单信 Hub 追加实现：新增独立菜单 `ImPossible/Chapter3/Configure single-letter hub in Ch3_Dev`，只处理 hub 与相关文字引用，不重置 NPC、门或路线。该配置也由蓝屋总配置调用。源 UI 从 Ch2_Dev 的只读 preview scene 复制，完成后关闭 preview；原 Ch2 Scene／Hub 不变。重复配置后根下只有一份 LetterHub、一张卡；卡片内部控件位置尺寸及字体／字号与 Ch2 源卡对应，外层布局由原 VerticalLayoutGroup 驱动。新 hub 根按原组的 preferredHeight 收紧至 178，目标文字置于其下，不重复显示按 1 提示。

Chapter3LetterInspection 增加 hub 引用、本地化与显示条件，沿用既有数字键／翻面／收起输入，不另建一套检视。新增中英文 ch3.hub.letter / inspect_hint / move_hint 三项文案；状态与按键复用原共享 key。必要编译通过，hub 与检视绑定完整，预览纹理有效；尚未进行 Play 验收。

交互查询持续 ClosestPoint 警告的修复：Bluehouse 父级挂有目标组件，旧查询会把同一父级下的 Stairs_BlueCottage 非凸 MeshCollider 也当作候选。Ch3 现在在调用查询几何前限定为 interactionCollider，避免楼梯／建筑冒用门的身份；可见性检查仍让实际墙体阻挡门。共用查询也对 Collider 类型分支，仅 Box / Sphere / Capsule / convex Mesh 调用 ClosestPoint，其他形状使用 Collider.Raycast 的真实表面命中，不把 AABB 近点当成表面。

必要编译通过。Edit Mode 几何查询核对：绑定过滤准确返回 Door_BlueCottage_Right；不带过滤的共用查询也能命中 Stairs_BlueCottage 非凸表面，两种查询均未产生 ClosestPoint 日志。相机姿态已恢复，场景 dirty=false；没有运行 Play 或修改 Collider 形状。共用源文件通过 p4 edit checkout，Perforce diff 只含相关修改。

蓝屋出门拒绝的追加修复：底层日志明确为 `entrance starts inside obstacle Door_BlueCottage_Right`。原 78° 开门姿态使门自身的 BoxCollider 与室内起点胶囊重叠；不是缺引用，也不需要移除门碰撞。按当前 NPC 身高约 1.8161 米、路线胶囊半径约 0.17253 米作 Edit Mode 几何查询，78° 可复现门重叠，90°、95°、100° 的两段出门路线不再与门相交。蓝屋新增可调 `doorOpeningDegrees`，当前绑定 95°；出门与回屋共用该角度，原门 Collider 和关闭姿态保留。实际动作仍待用户 Play 验收。

用户报告 Chapter3LetterInspection.Start 的 outlineWidth 空引用，以及 foundation 的缺目标错误。

- 描边初始化原先在 Start 调用，但 hint Canvas 初始 inactive，TMP Awake 尚未缓存内部 CanvasRenderer。已移除 Start setter，改为首次显示 hint 时先激活 Canvas，再确认 TMP 已启用、材质有效并通过 TextMeshProUGUI.canvasRenderer 缓存渲染器后设置 0.16 描边；同实例只初始化一次。
- 编辑场景的旧 TimeBoard 已被删除，targets[2] 为 null。按用户明确选择，已将 `SeashoreEnviroment/TimeSign` 的现有 BoxCollider 绑定到新的 FerryTimetable 组件，补建该对象的提示锚点并修复 targets[2]。保留用户删除旧对象及其他编辑。
- foundation 与蓝屋配置工具均改用 TimeSign；蓝屋工具在修改前检查必需时刻表 Collider 和售票员引用，避免重新写入空目标。foundation 错误信息现在给出数组下标或具体目标的 chapter 问题，仍要求四项身份齐全。
- 必要编译通过，调查／读信／foundation 绑定检查无缺失，四个目标的归属及 Collider 均通过静态检查，Ch3_Dev 已保存。为修复场景从用户当前 Play 退出到 Edit Mode；修复后未重新进入 Play，尚需用户验证重新启动和首次按 1 显示提示。

## 实际改动文件

本轮修改：

- `Assets/Scenes/Ch3_Dev.unity`：替换后的房屋／原门绑定、室内住户、路线锚点、Ch2 prefab／hint、楼梯场景 Collider 和原门声音引用。
- `Assets/Scripts/Chapter3/Chapter3BlueHouseInvestigation.cs`：复用 Ch2 字幕分页组件与便利店出门／回屋动画，管理门、玩家交谈姿态、取消与状态。
- `Assets/Scripts/Chapter3/Chapter3LetterInspection.cs`：只按 1 查看原信与附带便条，使用 Ch2 hint 和收起规则。
- `Assets/Scripts/Chapter3/Chapter3InteractionTarget.cs`：正确诊断初始隐藏住户的 Collider 归属。
- `Assets/Scripts/Chapter3/Chapter3InteractionSelector.cs`：查询前只接受目标明确绑定的交互 Collider，建筑与楼梯仍参与遮挡判断。
- `Assets/Scripts/Shared/Interaction/WorldInteractionQuery.cs`：支持可选 Collider 过滤；非凸 MeshCollider／其他不支持 ClosestPoint 的形状通过实际表面 Raycast 选择，避免非法 API 调用。
- `Assets/Editor/Chapter3/Chapter3BlueHouseSetup.cs`：显式绑定新房屋、门、室内外路线、原字幕 prefab、读信 Canvas 和台阶网格。
- `Assets/Editor/Chapter3/Chapter3FoundationSetup.cs`：更新原房屋／门路径。
- `Assets/Resources/Localization/zh.json`、`en.json`：九句添加 Ch2 说话人格式，探索提示移除独立 note 和读信区 E，删除本批已不用的额外读信说明。
- 本 change 的 proposal / design / spec / tasks 与本记录：同步用户已明确的新要求。

此前本 change 还修改了 foundation 的可选控制通道、selector 的精确范围锚点、SharedStateStore 的两项状态注册；这些接口继续保留。三个本批新脚本及其 meta 已处于 pending add。既有 Ch2 prefab、Ch2 逻辑源码、声音、字体、材质和贴图通过原引用复用，没有编辑源资源。

## 验证与限制

沿用用户在当前对话的必要脚本导入／编译、Editor 绑定及场景保存授权。未进入 Play，未执行 EditMode / PlayMode 自动化测试或 Player 构建。

当前已静态核对：必要编译 compilationFailed=false；调查与 foundation BindingIssue 均为空，四项目标绑定诊断均为空；字幕实例的源路径为 `UI_NPCSubtitlePanel.prefab`，五个共用分页引用均存在，正文尺寸与源 prefab 相同；独立 SundayNote 和旧自制 InspectionHint 均为 0。

新路线的原模型门口尺寸可容纳当前 NPC 骨骼高度。台阶网格采样确认门前 0–0.7 米为上层平台，住户交谈点放在门外 0.5 米处。以上是 Edit Mode 几何／引用证据，不能视为实际出入门、落脚或显示通过。

最终必要编译通过，Editor 为 Ch3_Dev / Edit Mode / dirty=false / compilationFailed=false。配置重复执行后仍只有 1 个调查根、1 个 InspectionCanvas、1 个楼梯 MeshCollider、0 个独立 SundayNote；字幕所有 RectTransform 的锚点、pivot、尺寸和位置与原 prefab 一致。

以本轮用户已替换房屋后的场景为新基线（17,728 个 Transform），保存后为 17,729。除本批自有呈现／路线对象、明确授权移入屋内的 NPC 根姿态及新增楼梯 Collider 外，原 Transform 与 Collider 比对没有额外变化；尤其新蓝屋及门的原摆放与原 BoxCollider 保留。两份本地化 JSON 均无重复 key，各有 9 句带 Ch2 说话人格式的对白；OpenSpec strict 校验通过。

所有本轮修改文件已核对处于当前 workspace 的 edit / add 状态；没有提交、归档或修改源 prefab／美术资源。实际 Next／8 秒计时、台阶与门碰撞、NPC 走出和回屋、音频听感及所有暂停／取消场景仍待用户验收。

## 手动验收（任务 2.1、2.2 未勾选）

1. 从原 Player 位置进入 Ch3_Dev。按 1 查看带便条的蓝屋信，左右拖动翻面，重复按 1 和点击外部收起。确认 hint 与 Ch2 一致，2 无独立 note 入口，查看区没有 E 或额外正文框，读信不写调查／街区投递完成。
2. 走到新蓝屋原门前，确认 E 敲门提示只对应门上原 BoxCollider。按 E 后检查玩家正常接近站位、敲门声、门轴旋转、住户从屋内走出并在上层平台站稳；没有穿门、穿墙、悬空或挤占玩家。
3. 对照 Ch2 核对同款字幕、说话人、Next 位置和两句一页。测试有效点击、持键／连点及每页 8 秒自动推进；尤其第八句英文有三句，应分两页。第九句正常结束前 IslandClueHeard=false，结束后两项状态 true、完成通知仅一次。
4. 确认结束后住户开门、转身回屋、消失、关门；再次敲门能重看，但不会重复完成或提前启动便签。信仍可查看。
5. 在玩家定位、敲门等待、开门、走出、对白、回屋、关门期间分别 Tab 暂停／继续，检查冻结、无旧鼠标穿透或自动计时赶进度；Esc 取消后住户在屋内隐藏、门关闭，再次交互可重试。
6. 读信、出门、对话中途及完成后分别重开，连续重开两次；检查门／NPC／输入／UI 清理，初始 Player 姿态和 Ch2 完成记录保持。
7. 回归原 Ch2 的字幕、Next、便利店动画及读信提示，确认本批只通过共用接口复用，没有修改它们的源 prefab 或行为。

## 2026-11-11 归档补记：用户确认测试完成

用户在本对话明确确认本 change 已测试完毕，可以同步并归档；本次据此更新 tasks.md 中剩余任务。此确认取代上文历史交接时的“待用户验收／尚未提供结果”状态。未收到逐项截图、性能数据或详细测试日志，不补造测试记录。本次仅做 OpenSpec 文档同步、任务记录与 Perforce 归档跟踪，未重新执行 Unity 编译、自动化测试或 Player 构建。

本次归档未新增玩法范围或更改 proposal 决策；既有实施偏差与来源文档冲突仍保留在原 proposal／实施记录中。其他 change 的便签、最终选择、双结局与跨章联合验收不由本次确认代为完成。
