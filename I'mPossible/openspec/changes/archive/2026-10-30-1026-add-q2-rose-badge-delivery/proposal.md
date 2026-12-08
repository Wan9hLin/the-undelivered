## Why

Madeleine 收到 Theo 寄回玫瑰石与感谢信的 Q2 已有独立对白和状态。玩家在酒店接待柜台旁看向 NPC 按 E 开始，信背对玩家；接信后左手取石、翻掌并递出展示。用户最新要求互动结束后带着信和徽章走回默认 NPC Standing Point 并保持可见；旧开关门、进屋和隐藏分支全部删除。

## What Changes

- 最新交互：有效按 E 后立即锁玩家移动，For me? 阶段 NPC 以默认 0.95m/s、目标 0.28m 步幅走向 Q2ReturnApproach，玩家按相同行走进度平滑移动到其前方的 Q2PlayerStandingPoint 并调整朝向。到位后保持移动锁、恢复转头和既有对白推进；整段对白及末节点稳定完成后释放移动，异常退出同样清理。
- Q2DeliveryController 保持独立 NPC 控制器，不继承 DistrictDoorTask；保留原有交谈引用、NPC Conversation Point、Player Conversation Point 和返回等待时间，移除全部酒店门、门轴、门槛、室内引用及开门角度／时长。
- Madeleine 从 NPC Standing Point 自然待机开始。Bodhi 说明来意后，原第 2 节点拆为 For me?／Wait… this badge!／What's it doing here? 三个字幕节拍；For me 时走到 Q2ReturnApproach 并面向玩家，站稳后接信，接稳后才说 Wait 并取石，展示到位后说最后一句。投递完成及现有完成反馈后，等待 Return Delay、收回展示手，带物件走回 NPC Standing Point，按该点朝向站好；玩家走远不取消返回。
- 道具仅保留单一 Recipient Letter 和 Badge：先接稳信，再用另一只手从信中取出玫瑰石并持有。移除密封／打开信封、折叠／展开信纸、Letter Body 和 Contact Details 引用，不制作面向玩家的信件内容展示。
- 保留原 13 个 EN/ZH 剧情节点及顺序，第 2 节点按用户最新要求拆成三个字幕，原第 3–13 节点和 lineSeconds 索引保持。末节点结束且持物稳定后一次完成；中途离开可从头重试。读信和联系方式仍由原对白传达，Theo 不现场出场，不增加重逢结局。
- 信封和 Note 的模糊地址、UNDELIVERABLE、不提前剧透规则不变；本轮场景交互调整不重写已确认的信封文本。
- Q2 专属引用仍由用户手动指定，准备工具不查找角色、Collider、站位或道具，不生成占位模型，不改 Q1-only Demo 默认设置。

## Capabilities

### New Capabilities

- `rose-badge-delivery`：NPC 交互、接信取石、13 句故事、完成和恢复契约。

### Modified Capabilities

无；双卡 Hub、1／2 查看和 S07 门槛继续由 `1026-expand-district-deliveries-to-four` 负责。

## Impact

- 修改 Assets/Scripts/CompactDistrict/Q2DeliveryController.cs，保持现有脚本 GUID 和同名共用引用；玫瑰石统一使用正确拼写，旧姐妹脚本实现已移除。
- 为共享 NpcInteractionAnimation 添加 Q2 持物收手与显式返回路线入口，Q1 继续使用原来的进出门与双手持信流程及路线校验。
- 在 CompactDistrict_dev 中经 Unity CLI 清除旧门绑定，删除 Q2DoorHinge、Q2ReturnDoorway、Q2ReturnInside 三个专用锚点，保留交谈点、玩家站位和酒店门模型并恢复门板静态属性。同步手动绑定交接和本 change 规划；不主动运行项目编译、自动测试或构建。
- 使用独立 ROSE_BADGE 完成／Note 状态，保留原 13 句本地化文本；不把玫瑰石映射为旧姐妹／Marin 截图或 S08 回忆。
- 依据：用户对原地交谈、左手托石展示及剧情后走回默认站位的最新明确要求；Story 的对白原文继续保留。正式 NPC／道具和返回路线的视觉验收仍由用户在 Editor 完成。
