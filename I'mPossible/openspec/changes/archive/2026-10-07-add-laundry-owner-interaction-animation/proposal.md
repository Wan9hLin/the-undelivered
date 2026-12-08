## Why

CompactDistrict 的 Laundry owner 已有 E 键对白入口，但当前仅在初始化时放松双臂，缺少叉腰待机、回应玩家和对白中的连续身体动作。为 KX 的街区交互补上克制、自然的角色表现，使洗衣店辅助线索从静态人物变成可交谈的场内演出。

## What Changes

- 未交互时，Laundry owner 位于已有 laundry standing point，左手叉腰、右手自然下垂、膝盖微屈，呈放松站姿。此姿势按 KX 2026-10-06 的连续反馈替代初版抱胸和双手叉腰，并保留关节弯曲方向及手腕旋转约束。
- 有效按 E 启动既有洗衣店对白时，NPC 平滑转向玩家，右手从自然下垂位置抬起并向前伸出，左手继续自然放在腰侧，以自然的交流手势回应；不增加握手、递信或抓取动作。
- 对白过程中叠加轻微的身体、头部和右手变化；保持脚底稳定和站位，不随玩家移动追赶。
- 正常结束或玩家走远取消时，平滑收手并恢复 standing point 朝向和叉腰待机。重开、禁用和离场清理临时姿势，旧对白回调不能影响新一轮动画。
- 用户已确认保留现有玩家移动和视角，以及走远取消对白的行为。沿用既有对白、字幕、语言和线索完成条件，洗衣店仍是可跳过的辅助线索。

## Capabilities

### New Capabilities

- `laundry-owner-animation`: Laundry owner 的放松叉腰待机、朝向回应、右手交流、轻微动态和演出生命周期恢复。

### Modified Capabilities

无。现有 `q1-delivery` 的信箱解锁条件、线索完成和取消规则，以及 `shared-dialogue-presentation` 的对白时序保持原契约；本次在它们之上增加角色表现。

## Impact

- 实施预计修改 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`，新增专用骨骼姿势组件及对应 `.meta`，在 Q1 初始化、洗衣店对白开始/结束/取消和清理处接入。具体组件路径与参数见 design。
- 保存的 `Assets/Scenes/CompactDistrict_dev.unity` 已绑定 `q1LaundryBoss`、`laundryStandingPoint`，NPC 来源为 `Assets/Prefabs/NPCs.prefab` 内的 PolygonTown `Character_Daughter_01`。其骨骼包含双臂、手、脊柱、骨盆、腿和脚，Animator 当前未绑定 controller。以上为文件检查，未读取 Editor 尚未保存的状态或验证动画视觉效果。
- 默认运行时绑定已有角色，复用其骨骼，不要求改 Scene、Prefab、FBX、材质或其他 NPC。若实施检查发现必须调整这些资源，先列出具体路径与理由；已跟踪文件写入前确认 checkout。
- Editor 版本已从 `ProjectSettings/ProjectVersion.txt` 核对为 `6000.3.23f1`。不引入 Package 或修改构建配置；交付使用 Unity Editor 手动检查姿态、过渡和既有任务回归。
- 依据：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §2、§4 Q1；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1–2、K2/K3；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` Q1.1。少量动作、低多边形表现和可跳过洗衣店线索与文档一致。旧游戏设计/场景规范的 Q1→Q2→Q3 固定顺序与开发计划 2026-10-01 的自由顺序修订存在既有冲突，本次沿用已实现的自由顺序，不调整投递排序。
- 假设：左手在展开右臂后保持腰侧；交流为掌心略朝上、肘部自然弯曲的手势；结束恢复初始朝向。姿势角度、微屈程度、晃动幅度和过渡时长是可调制作参数，需要在实际角色上确认，不能以写出骨骼角度代替视觉验收。
