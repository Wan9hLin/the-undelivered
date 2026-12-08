## Context

Q2DeliveryController 现仅表示玫瑰石任务；旧姐妹实现已移除。NPC 在酒店接待柜台边通过注视和 E 开始原地交谈。最新决定是互动结束后收回展示手、带物件返回默认 NPC Standing Point 并保持可见，旧开门进屋逻辑全部删除。13 句对白、末句后稳定完成和未完成时中断重试全部保留。Unity 为 6000.3.23f1。

## Goals / Non-Goals

**Goals:** 从柜台走至交接点、面向玩家后接信与托石展示；按动作完成状态推进拆分字幕；完成后持物走回默认站位；保持状态、暂停和重试合同。

**Non-Goals:** 不控制酒店门、不进屋或隐藏 NPC；不制作信封开合、信纸展开、可读正文或联系方式显示对象；不改 13 句对白，不增加实时通信、重逢、奖励、S08 回忆、背包或导航网格系统。

## Decisions

1. **独立 NPC 控制器。** Q2 继承 MonoBehaviour，使用共享 DialogueSequencePlayer、SubtitlePresenter、PlayerControlGate、检查 UI 与会话服务。Q1 和旧 Marin 的门口实现不变。Q2 保留 DLG_ROSE_BADGE_01..13、OST_ROSE_BADGE_MEMO、FLAG_ROSE_BADGE_COMPLETE 和 FLAG_ROSE_BADGE_MEMO_READ。
2. **交谈与返回引用。** 保留九项基础引用、NPC Conversation Point 和 Player Conversation Point。原 hotelReturnApproach 改为 npcConversationPoint，原 departureDelay 改为 returnDelay，使用 FormerlySerializedAs 保留已保存值；交谈点仍绑定 Q2ReturnApproach。没有酒店门、门轴、门槛或室内引用及开门参数。缺项诊断继续有效。
3. **自然待机与交接点。** NPC 从柜台 NPC Standing Point 自然待机开始。Bodhi 第 1 节点只说明来意；“For me?”时使用 BeginStationaryApproach 走到已绑定 Q2ReturnApproach，经过行走、收步、面向玩家后才允许接信。后续故事在该点进行，酒店门在完成前关闭。启动、未完成取消和新局恢复仍回原站位自然待机。近距离射线命中指定 NPC Collider 才显示 E 交谈；实心遮挡会阻止交互。开始对白后无需持续注视。
4. **拆分字幕与托石展示。** 原第 2 节点使用 DLG_ROSE_BADGE_02（For me?）、DLG_ROSE_BADGE_02_BADGE（Wait… this badge!）、DLG_ROSE_BADGE_02_SURPRISE（What’s it doing here?）三个 EN/ZH 字幕键。For me 保持至走到交接点、面向玩家并实际接稳信；随后显示 Wait 并取石。左手用约 0.55 秒靠近信件、在手中显示既有玫瑰石，停约 0.15 秒、用约 0.45 秒翻掌向上、再约 0.75 秒递出。HasTakenBadge 稳定后才显示 What's it doing here，再接原第 3–13 节点。字幕由独立 opening owner 管理，语言切换刷新当前键，暂停、取消和旧尝试清理均覆盖三拍。lineSeconds 的 13 项原节点映射保留，第 2 项若有覆盖则按 20%／40%／40% 分配最短阅读时长，动作未完成仍继续等待。道具几何与掌面定位沿用既有逻辑。
5. **完成和恢复。** 只有第 13 句结束、右手信件和左手玫瑰石稳定且可见时提交一次完成，显示约 2 秒提示。左手取石稳定判定覆盖约 1.9 秒的完整展示动作，并确认掌心朝上与位置可达；恢复已完成姿态同样使用该终态。超距、禁用、重开或角色动作被打断会取消未完成尝试，恢复道具父级和姿态、清理对白及输入租约；未完成可从第 1 句重试，已完成不重复交付。暂停冻结对白、取石动作与超时计时。
6. **完成后返回默认站位。** 末节点和稳定持物后保留已送达、释放 Q2 输入租约，并沿用现有 BeginDeliverySuccess 完成反馈。回调后等待 Return Delay（默认 2 秒），用 0.65 秒收回展示手，带着信和玫瑰石沿户外短路线走回 NPC Standing Point，最终朝向使用该点 rotation；到点后继续保持动作控制与可见持物姿态，不隐藏或再交付。暂停冻结等待及脚步，重开恢复原自然待机。
7. **场景与清理。** 使用 Unity CLI 在编辑模式移除 Q2DoorHinge、Q2ReturnDoorway、Q2ReturnInside，清空旧门相关引用并恢复门板的 Prefab 静态属性覆盖。保留 NPC Standing Point、Q2ReturnApproach、Q2PlayerStandingPoint 和实际门模型。删除 Q2 的开关门、室内路线、隐藏、门姿态快照及专用室内地面／上台阶分支；Q1 原进出门实现保持。
8. **完成恢复。** 返回成功后 stage=Returned；同局禁用再启用恢复默认站位、正确朝向和贴身持物姿态。返回失败时给出具体诊断，保留已送达并恢复默认站位持物姿态。未完成取消仍回默认自然站姿并允许重试。原地零距离返回可只转向，不报无效路线。

## Risks / Trade-offs

- **协调就位与控制租约。** Q2 增加 Player Conversation Point、NPC Approach Walk Speed（默认 0.95m/s）、NPC Approach Step Advance（默认 0.28m，受腿长上限约束）。有效按 E 后立即取得 Move|Interact 租约；For me? 阶段暂用 All 租约，按 NPC ApproachProgress 同步玩家位置和视角至已配置站位。玩家通过 CharacterController.Move 移动，碰撞保持有效，到位后退回 Move|Interact，直到末节点稳定完成才释放。SharedPlayerAdapter 的全局 suppression 不再将单独 Move 锁当作 Look 锁，播放器逐通道处理移动，查看／视频的 Look／Cursor 锁与暂停仍有效；现有鼠标对白推进只忽略 Q2 自己的租约。
- **玩家占位与退出。** 场景在酒店下创建 Q2PlayerStandingPoint，位于交接点前方约 1.7m，Transform 代表玩家胶囊中心而非脚底，含站立高度且朝向 NPC。引用优先使用 Inspector，留空只解析既有酒店下同名锚点；不作为 NPC 的子物体。就位失败或被碰撞阻挡至超时会取消尝试、清理字幕和自己的租约。暂停冻结双方位移与视角，重开／禁用／角色中断停止就位并释放输入，不覆盖其他控制者的锁或重置位置。正常对白中无法以 WASD 走出范围；原超距取消仍防御外部位移。

- [NPC 或道具尚未指定] → 逐项诊断，任务不开始，Q1 和世界控制继续可用，不生成替代模型。
- [骨骼或手部位置不适配] → 原地动作失败时取消，不伪造完成；用户用正式模型手动观察接信和取石。
- [导入徽章局部尺寸很小] → 优先读取 sharedMesh.bounds，累计局部包围盒后转换到最终显示尺寸，再判定有限且非零；不能用固定局部尺寸阈值拒绝放大后的有效 FBX。确实没有 Renderer 时单独报告对象名，失败清理后仍恢复自然待机。
- [中断时物件残留] → 对信和徽章保存并恢复原父级、局部姿态及显示状态，旧会话不能提交新局。

## Migration Plan

玩家就位容差：旧版使用 0.05m 三维球形误差，角色因地面碰撞保持略高于锚点时会持续等待。改为水平误差不超过 0.08m；垂直容差至少 0.06m 或 skinWidth+0.02m，着地时允许 stepOffset+skinWidth+0.02m 的支撑高度差。NPC 接近进度以 0.9999 视为到达，仍需角色 Move 返回可接受位置才结束就位，水平受阻不放行、不直接写 Transform 穿过碰撞。超时日志补充水平／高度误差、NPC 进度／姿态及其他控制持有者，取消时继续释放输入。

在原九项绑定基础上使用已保存的酒店返回锚点；关闭 Q1-only Demo 后验证 NPC 注视提示、柜台遮挡、全部 13 句、托石展示、稳定完成和随后走回默认站位。分别暂停及重开验证门与道具恢复。保留旧数据身份但不恢复姐妹／Marin 活动入口，S07/S08 的既有边界不变。
