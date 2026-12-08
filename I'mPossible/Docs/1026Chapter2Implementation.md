# 1026 第二章实施交接

日期：2026-10-26。活动任务只有 Q1 电影院与 Q2 玫瑰石。当前为源码实施交接，不代表编译、场景接线或用户 Play 验收已通过。

## 当前交付和待办

- 已修改 Q1 路线门槛、便利店七句、新版 Henry 二十句及语义动作 cue；信箱使用实际模型的检查副本，稳定展示后捕获，再播两句独白。
- 已同步 EN/ZH 的 8／7／2／20／13 句，旧剧院信封、两个 Note、玫瑰石模糊地址及完成提示。2026-10-28 简化后，Q2 不再需要正文或联系方式显示对象，原对白保持。
- 玫瑰石统一使用 Q2DeliveryController，旧姐妹控制器实现已移除；改为独立柜台 NPC 控制器与原地接信／另一手取石动作；交互与动作检查尝试和会话，末句结束且持物稳定才提交一次。
- 已修改双任务目录、Hub 校验、1／2 查看、交付副本和 S07 门槛。3／4 不查看旧信；旧姐妹控制器实现已移除，Marin 控制器在基类中不初始化活动任务。新 Q2 不继承旧姐妹的状态、截图或分支。
- 场景接线工具已提供，尚未运行。当前 Unity 尚未导入新类型；项目要求先获得本轮脚本导入／编译许可。现有 Q1-only Demo 默认设置保持。
- 邮局名称代码映射使用 postoffice.category.undelivered，内部 MailCategory.Close 数值及分类逻辑保留。PostOffice.unity 被 helinwan@henlinwan_ETC-Desktop 独占 checkout，未写入场景；章标签、篮标签、落印图像不得标为已完成。
- 已同步 CL 335391 的 16 项 Asset 依赖，保留五封作者信优化；S1PrototypeContent #6 自动合并无冲突。没有同步或覆盖其他规划文档。

## Q2 手动绑定（当前：互动后返回默认站位）

最新收尾：互动结束后带着信和玫瑰石走回 NPC Standing Point，按该点朝向站好并保持可见。旧开关门、进屋、室内隐藏及门状态恢复代码全部删除。保留当前玩家同步就位、移动锁、拆分字幕、鼠标推进和完成反馈。

| Inspector 字段 | 指定方式 |
|---|---|
| Player／View／Q1 | 现有玩家、第一人称相机与 Q1 共用控制器 |
| NPC | Madeleine 场景角色根对象 |
| NPC Interaction Collider | 原有交互 Collider，所在 Layer 被 Interaction Layers 包含 |
| NPC Standing Point | 默认待机位置与朝向，也是互动结束后的返回目标 |
| NPC Motion | NPC 上的 NpcInteractionAnimation |
| Recipient Letter／Badge | 原有单一信件和玫瑰石场景实例 |
| NPC Conversation Point | 原 Q2ReturnApproach，作为 For me? 时走到的交谈点；原字段通过 FormerlySerializedAs 迁移 |
| Player Conversation Point | Q2PlayerStandingPoint，玩家胶囊中心位置与朝向，包含站立高度 |
| Return Delay | 原 Departure Delay 的迁移值，默认 2 秒 |

NPC Approach Walk Speed 默认 0.95m/s，NPC Approach Step Advance 默认 0.28m、受腿长限制，仅作用于接近交谈点。玩家按 E 后立即锁 Move；NPC 接近时按相同行走进度移动玩家并调整视角，到位后恢复 Look、保留 Move 锁，末节点及稳定持物结束后释放 Q2 自己的租约。CharacterController 碰撞继续有效。玩家到位按水平 8cm、结合 skinWidth／stepOffset 的垂直容差判定，超时 warning 包含实际误差和控制持有者。

拆分字幕保持：Bodhi 先说明来意；For me? 时走到交谈点，站稳并面向玩家后接信；Wait… this badge! 时取石并翻掌展示；稳定后才显示 What's it doing here?，再接原第 3–13 节点。中文同样拆分。现有鼠标推进不会越过动作完成屏障。

末节点完成后沿用现有 BeginDeliverySuccess 反馈；回调后等待 Return Delay，用 0.65 秒收回展示手，再沿户外短路线走回默认 Standing Point。到点后 NPC 持信与玫瑰石站好、持续可见；不重复交付，玩家自由移动。暂停冻结等待和脚步；重开恢复自然待机及未交付道具，同局已返回后禁用再启用仍在默认站位持物。

Letter Palm Offset：右手掌心坐标、单位米，默认 `(0, -0.02, 0)`。Badge Palm Offset：左手掌心坐标、单位米，默认 `(0, -0.04, 0)`。两者 X 沿掌面横向，Y 沿掌面法线（负值更贴近手掌），Z 朝指尖；支持 Play 实时微调，确认后在 Edit 模式填回并保存。信件偏移参与统一 LetterCenter，左手托信和取石位置随之更新。

场景已删除 Q2DoorHinge、Q2ReturnDoorway、Q2ReturnInside；保留 NPC Standing Point、Q2ReturnApproach、Q2PlayerStandingPoint 和酒店门模型，恢复门板的原 Prefab 静态属性。Q2 Inspector 不再暴露酒店门、门轴、门槛、室内、开门角度和时长。Q1 使用的进出门逻辑保持。

本次使用 Unity CLI 编辑现有已 checkout 的场景，未主动运行项目编译、Play、自动化测试或构建。请手动观察返回路线、最后站位和朝向、道具贴手与持续可见，并回归暂停、重开、禁用和玩家解锁。后文带日期的旧实施记录仅供追溯，本节定义当前 Q2 行为。

## 状态、查看和回忆映射

| 玩家编号 | 内部身份 | 状态／Note | 查看内容 | 回忆 |
|---|---|---|---|---|
| Q1／1 | Q1=1 | 既有 Q1、S06ReadMemo1 | district.letter.1、OST_Q1_MEMO | CAP_Q1_MAILBOX／CAP_Q1_DOOR |
| Q2／2 | RoseBadge=4 | FLAG_ROSE_BADGE_COMPLETE、FLAG_ROSE_BADGE_MEMO_READ | district.letter.rose、OST_ROSE_BADGE_MEMO | 未定义新版 S08 回忆，明确无结果 |
| 无活动编号 | 旧 Q2=2／旧 Q3=3 | 保留旧键，不发信或伪造完成 | 不开放旧查看 | 当前会话不以旧图补缺项 |

FLAG_ROSE_BADGE_* 在 SharedStateStore 注册，跟随同一会话重置。完整模式门槛是 Q1Complete AND RoseBadgeComplete；Demo 收尾由既有 Q1 Demo 控制者负责，约 5 秒回屋再约 5 秒暂停。完整双任务模式共用暂停时钟，可在演出时 ESC 暂停；完整模式查看中的 ESC 仍按原合同关闭特写，Demo 查看中的 ESC 优先暂停。

旧 S08 仍依赖姐妹／Marin 图像，与当前双任务故事冲突。本轮只提供安全的无对应回忆结果，不扩写 S08，不宣称码头端到端已接通。

## Q1 二十句 cue 表

| 行 | cue／等待 |
|---|---|
| 1–2 | 到位后询问、identity |
| 3 | receive-letter；本段结束后等待真正双手接稳 |
| 4 | recognise；接稳后保留约 3 秒辨认停顿 |
| 7–10 | recall（第 7、8、10 句） |
| 11–14 | illness／sale／illness，收起笑意、低头看信 |
| 15–18 | address，沿原信上的旧地址继续讲述 |
| 19 | relief，抬头放松 |
| 20 | final-hold；完成对白后仍等待稳定姿态与 CAP_Q1_DOOR 成功 |

每句有可调时长覆盖；默认按当前文本长度估算，最长 15 秒。复用现有头部／持信动作，没有声称新增面部动画已制作。

## 街牌与邮局资源盘点

- 路名合同：St. Louis Street、St. Catherine Street 为纵向；Rue Notre-Dame、Rue Berri、Rue Rose 为横向。剧院旧址／洗衣店在 Rue Berri，手工制品店在 Rue Rose。实际街牌引用同步尚待场景接线核对，不移动道路建筑。
- 当前邮局 CloseStamp/Stamp Label CLOSE 的可见文字实际为 Undeliverable，需要修正为 UNDELIVERED；此为场景序列化文字，受独占锁阻塞。
- Sorting_Bin_Close 的 Front_With_Printed_Label.003 使用 Assets/PostalOfficeART/Textures/Postal Office Texture Atlas.png 的烘焙 CLOSE 区域，需要正式修订资源。
- 当前 L01 已盖章使用 BlueS2.jpg（字样 Undeliverable），L05 使用 L5S_new.png；旧 L1S_new.png 也含 CLOSE，但不是当前 L01 纹理。已只读核对 #22：五封作者信依次使用 BlueS2、L2S_new、L3S、L5S_new、L8S_new；Close 篮仍引用上述图集。不能仅替换无引用旧图。
- 不以遮盖文字、只改代码或缩短标签冒充烘焙资源已同步。办公室其余三类名称、颜色、交互和五封信优化保持。

## 手动验收（全部待用户执行）

1. EN/ZH 新局：Note→洗衣店→便利店→信箱检查→两句独白→公寓；先便利店／先信箱／只读告示牌不能解锁。确认无信封 302 捷径，CAP_Q1_MAILBOX 无 HUD。
2. 播放 Henry 全部 20 句；第 3 句接信、接稳后第 4 句辨认，末句稳定持信且截图成功才完成。逐阶段走远／暂停／重开／禁用，检查信件、输入租约及旧回调。
3. Q2 看向柜台 NPC 按 E，转开、实心遮挡、其他 Collider／超距不触发；第 1 句接稳信、第 2 句另一手取石，13 句结束并持稳后一次完成。无信纸状态切换，逐阶段取消返回可重试。
4. 调整 Q2 Standing Point 后重跑，确认开场自然待机、互动后走回同一点并按其朝向持物站好。酒店门不参与演出，NPC 保持可见；检查玩家解除移动锁、暂停／重开／禁用恢复与道具偏移。
5. 双卡与 1／2 在三种画幅、两语言、查看／切换／暂停／截图／重开下正确。3／4 和旧姐妹／Marin 门口不启动投递。两项交付后仍可读副本，不复制实体徽章。
6. 顺序矩阵：Q1→Q2、Q2→Q1 均须实跑；任一条件未齐不通知 S07，最后一项完成只通知一次。Q1-only Demo 不等待隐藏 Q2，保持原收尾。
7. 邮局独占锁释放、场景标签与正式贴图修订后，再验收坐姿可读名称、正确与错误章／篮、落印、自动分信、语言切换和后续复用。

本轮没有运行 Unity 编译、自动化测试或 Player 构建。静态源代码与语言表检查不替代 Play 验收。

## 本轮文件清单与静态检查

修改源码：
- Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs
- Assets/Scripts/CompactDistrict/Q1/NpcInteractionAnimation.cs
- Assets/Scripts/CompactDistrict/DistrictDeliverySession.cs
- Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs
- Assets/Scripts/CompactDistrict/DistrictDeliveryInspectionController.cs
- Assets/Scripts/CompactDistrict/DistrictDeliveryHandoff.cs
- Assets/Scripts/CompactDistrict/DistrictDoorTask.cs
- Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs
- Assets/Scripts/Shared/State/SharedStateStore.cs
- Assets/Scripts/PostOffice/S1/S1OpeningController.cs
- Assets/Scripts/PostOffice/S1/S1PrototypeContent.cs
- Assets/Resources/Localization/en.json、zh.json

玫瑰石实现写入既有 Q2DeliveryController.cs，保留该路径的原始 meta GUID，避免现有场景组件丢失；拼写错误的重复脚本／meta 已移除。新增：ChapterTwo1026SceneSetup.cs／meta、本交接文档。五个 1026 tasks.md 已记录当前进度。原先规划修订和用户的 Q2_House prefab／CompactDistrict_dev 本地修改均保留，未自动提交。

静态检查：两种语言新增键完整且无重复；全部 50 句英文与 Story 表格逐句一致；Q1 信封／Note 无黄色公寓或 302，Q2 信封／Note 不泄露徽章、往事或联系方式。28 份街区及相关 C# 文件经 Roslyn 仅语法解析无语法错误；未做项目编译、类型检查或 Play 测试。既有 OST_H1_SAMPLE_FALLBACK 只有 EN 的差异早于本轮，不属于新增键。

## 2026-10-28 简化实现验证范围

本轮修改 Q2DeliveryController、共享 NpcInteractionAnimation 的原地／取石入口、ChapterTwo1026SceneSetup 的提示以及 Q2 规划和交接。九项引用的源码映射、13 句保持、门／信纸字段移除和恢复路径做静态检查；未进行项目编译、Play 或正式模型视觉验收，先前的语法检查记录不代表本轮源码已通过编译。

本轮三份改动 C# 已通过独立 Roslyn 语法解析；九个序列化引用、门／详细信纸字段移除、原 13 句 EN/ZH 键及英文与 Story 一致、末句与双手稳定门槛、原 GUID 均已静态核对。OpenSpec 严格校验通过。以上不包含 Unity 项目编译、类型检查、自动测试或模型视觉验收。
