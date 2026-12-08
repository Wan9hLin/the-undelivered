# 街道与 Bridge 环境 NPC

当前状态（2026-11-13）：用户已确认原 01／03 测试 NPC 测试通过；现已再为六个既有居民启用相同的转向／直线走动。Ch2_Dev 仍有 15 个环境居民，其中 8 人可行走，另外 7 人只做轻微呼吸。全部作者站位、朝向、模型和原两个试点的配置保留。

## 当前可行走名单

| NPC | 本轮状态 | 独立 seed | 活动区宽×深（m） |
| --- | --- | ---: | --- |
| AmbientNPC_01_Street | 原已通过试点 | 111301 | 保留作者已验收配置 |
| AmbientNPC_03_Street | 原已通过试点 | 111303 | 保留作者已验收配置 |
| AmbientNPC_04_Street | 新启用 | 111304 | 4.4×2.6 |
| AmbientNPC_05_Street | 新启用 | 111305 | 4.4×2.6 |
| AmbientNPC_08_Street | 新启用 | 111308 | 4.4×2.6 |
| AmbientNPC_09_Street | 新启用 | 111309 | 4.4×2.6 |
| AmbientNPC_11_Street | 新启用 | 111311 | 4.4×2.6 |
| AmbientNPC_16_Bridge | 新启用 | 111316 | 3.6×2.2 |

Manager 仍保持当前同时最多 1 人转向／走动，八人由各自随机时钟参与调度。新增六人的区域中心偏移为 0，长边对齐世界 X；可以继续自行编辑。用户确认的是原两个试点，本轮新增六人的动态表现仍待观察。

## 编辑 NPC 的活动区域

1. 在非 Play 的 Scene 视图选中上表任意一个可行走 NPC，按 F 定位并开启 Gizmos，可看到青色填充矩形、边框手柄及活动区标签。
2. 拖动矩形边界改变宽／深，拖动区域中心手柄移动区域。也可在 AmbientNpcAgent 中输入 `Activity Area Center`（X／Z 平面偏移）、`Activity Area Size`（宽／深）和 `Activity Area Yaw`（相对初始朝向的角度）。这些编辑只改变区域，不移动 NPC 自己的 Transform。
3. 支持 Ctrl+Z／Ctrl+Y，编辑后保存场景。原两个试点配置保留；新增六人的区域尺寸见上表，其相对角度已按世界 X 长边对齐设置。区域必须包含 NPC 起点及约 0.3m 身体边距，否则它会保留呼吸待机并显示拒绝原因。
4. 区域会随 Editor 中作者整体移动 NPC 而平移，但 Play 中固定于初始站位，不随每段走动向外漂移。Play 中手柄只显示，不可拖动；请退出 Play 后编辑并保存。

运行时目标与线段首尾都必须处于扣除身体边距的矩形中，继续检查 Collider 支撑、脚边、坡度、落差、障碍、居民与玩家。无可行直线段就原地呼吸，不穿墙或自动绕路。

## 待机和走动参数

- 全部环境居民的 `AmbientNpcIdle` 默认只保留呼吸：`Breathing Degrees = 0.25`、`Period Seconds = 5.6`，不同 seed／phaseOffset 使相位错开。幅度为 0 时静态站立，不再有独立左右摆身、转头或摆手。
- `AmbientNPCs/AmbientNpcManager` 只保留 Idle／Walk 权重（默认 1／2），每次走动后随机待机 2–5 秒；旧 Sway／Bend 参数和菜单已删除。
- 直线段默认 0.8–1.4m，速度 0.45m/s，先转向再走动，使用交替抬脚和腿部 IK，结束后回站姿。最多一人转向／走动。
- 八个 Agent 的独立 seed 见上表；需要单独检查时，在组件菜单使用 `Play Mode/Request Straight Walk`。其余七个未入名单的居民不获得行走行为。

## 手动测试

1. 编辑一个区域并保存，检查开始位置仍在区域内；进入 Play，观察八个名单内居民按当前同时一人上限执行转向／走动，没有摇晃／弯腰事件。
2. 观察新增六人和一个未接入 Agent 的居民：默认应只有很小的上身呼吸、不同相位，脚和根稳定。可交互角色也按同一标准验收：洗衣店 Idle、Q2 Ready，以及出门角色的 OutsideIdle／Returned 等默认状态。
3. 观察 60 秒及多次走动，确认身体不越区域边界；用玩家或椅子挡路时停下回待机。没有地面 Collider 或把区域缩小到不足身体空间时应保持待机并给出原因。
4. 分别在待机、转向、走动中 Tab 暂停至少 5 秒再恢复；禁用／启用 Agent 或 Manager 三次，应恢复初始站位且无姿势累积。沿 Q1／Q2 路线复查原有交互和任务演出。

## 挂载与调整

每个居民结构为 `AmbientNPC_<编号>_<区域> / Model`。外层容器保存位置、朝向以及 `AmbientNpcIdle`，`Model Root` 指向 Model，`Skeleton Root` 指向该模型中原有的 Root。不要把整个 AmbientNPCs 分组或任务角色当作 Model Root。

自然站姿已作为新增模型实例的骨骼旋转覆盖保存，Editor 中也能看见双臂下垂的站姿。未接入管理器的运行组件从该实例基准计算微动，不移动外层容器、盆骨或脚；两人试点仅在走动期间移动容器并驱动腿部／盆骨。禁用组件时恢复接管前姿势及空 Animator 状态。来源模型、材质和源 prefab 不需修改。

`Breathing Degrees` 控制唯一待机呼吸幅度，设为零时保持自然站姿。旧的身体／头部／手臂独立晃动字段已删除。`Period Seconds` 控制节奏，`Seed` 和 `Phase Offset` 使居民不同步。手臂舒展、肘弯和左右腕偏移可用于衣服与体型微调。请先从默认小幅度开始，避免整个人明显摇摆。

## 更换外观模型

**只换皮肤，保留原骨骼：**停止 Play，在 Model 中切换兼容蒙皮的激活状态，或更换正确绑定到原骨骼的 SkinnedMeshRenderer／材质。保留骨骼树与 Root；Model Root、Skeleton Root、站位和微动参数均可沿用。不要同时开启源 prefab 中所有备用蒙皮。

**替换整个模型子物体：**停止 Play，保留外层 AmbientNPC 容器及组件，将新角色作为 Model 子物体放入。更新 Model Root 和 Skeleton Root；若自动映射无法唯一匹配，在 Bones 中配置语义骨骼。将新模型脚底重新对齐当前站立面，再重新进入 Play。脚本无需按新角色名增加分支。整个模型替换需要重新计算模型局部脚底高度；原站位容器保持不动。

兼容模型需要可唯一解析的 Hips、Spine、Head、双臂和双腿骨链、正常站立的骨轴和正向等比缩放；Chest／UpperChest／肩为可选。Root 同名不代表任意骨架都兼容。已有 Animator Controller、legacy Animation 或任务动作控制的模型不应再挂环境组件；错误会指明居民与具体缺失／冲突项。

## 初次布置记录（2026-11-08，历史）

容器 Y 为站立面的高度；Model 下有按实际蒙皮最低点计算的毫米级局部高度修正，避免鞋底埋入地面。具体脚底视觉仍需用户在 Editor 验收。

| 编号 | 区域 | 来源角色 | X | Y | Z | 朝向 Y |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| 01 | Street | HipsterGuy | 1.4 | 0.125 | -17 | 245 |
| 02 | Street | Grandma | -0.6 | 0.125 | -23 | 82 |
| 03 | Street | SummerGirl | -16 | 0.125 | -24.7 | 14 |
| 04 | Street | Grandpa | -26 | 0.125 | -25 | 195 |
| 05 | Street | Tourist | -37 | 0.000 | -25 | 55 |
| 06 | Street | Biker | -65 | 0.000 | -24 | 140 |
| 07 | Street | HipsterGirl | -62 | 0.000 | -1 | 85 |
| 08 | Street | ShopKeeper | -57.7 | 0.125 | -21.4 | 325 |
| 09 | Street | PunkGuy | -35 | -0.000 | -5 | 30 |
| 10 | Street | GamerGirl | -25 | 0.125 | -5 | 20 |
| 11 | Street | HipsterGuy | -16 | -0.000 | 1.5 | 290 |
| 12 | Street | PunkGirl | 12.3 | 0.125 | 2.9 | 145 |
| 13 | Bridge | Grandpa | -48.2 | 4.125 | -9 | 92 |
| 14 | Bridge | Tourist | -48.3 | 4.125 | 5.7 | 265 |
| 15 | Bridge | HipsterGirl | -55 | 4.125 | 16 | 180 |
| 16 | Bridge | SummerGirl | -68 | 4.125 | 16 | 215 |

## 原全街区手动验收（仍待完成）

1. 打开 CompactDistrict_dev，检查 AmbientNPCs 有 16 个直接子物体（Street 12、Bridge 4）；所有实例都有正确的 Model Root／Skeleton Root 和不同 seed。先观察 Grandma、Grandpa、GamerGirl 等至少三种体型的双臂、手腕与脚底。
2. 进入 Play，观察至少三个居民：应是放松站立的小幅呼吸和上身微动，各自不同步；近看持续 60 秒，根与脚底不漂移、不下沉，不发生旋转累积。将一个居民全部幅度设为零，应保留自然站姿。
3. 按现有 Tab 暂停，等待至少 5 秒再继续；暂停时保持同一姿势，恢复不赶进度。连续三次禁用／启用组件及角色，再退出／进入 Play，检查姿势不叠加、无重复居民，Animator 状态正确恢复。
4. 按上述两种方式分别换外观和换整个模型，再重新进入 Play。站位与微动参数应保持；故意缺一段手臂或重复映射时应明确诊断且不部分扭曲，其他居民仍正常。
5. 从街道走上桥，检查居民不悬空／穿栏杆，主路和楼梯可通过。沿洗衣店→便利店→坏信箱→公寓公共入口及 Q2 店铺走访，检查无新的交谈提示、不挡射线、任务角色与玩家站位可用，读信／暂停／既有交付保持。

这些步骤留给用户执行；静态场景检查与截图不能代替 Play 中的自然度、暂停／生命周期、换模与任务流程验收。碰撞优化 change 尚未完成的区域继续单列未验，不以本次布置补认其验收。

## 初次改动与验证记录（2026-11-08，历史）

- 新增：`Assets/Scripts/CompactDistrict/Ambient/AmbientNpcIdle.cs`、`Assets/Scripts/CompactDistrict/Ambient/AmbientNpcIdle.cs.meta`、`Assets/Scripts/CompactDistrict/Ambient.meta`；本说明。
- 修改：`Assets/Scenes/CompactDistrict_dev.unity`；当前 change 的 proposal、design、spec、tasks（人数同步为 16，并记录进度）。本次不需要额外包装 prefab。
- 作者状态检查：原有 16,031 个 Transform 的名称、父子关系、激活状态和 Transform 数值保持；新增居民总计 16；来源 prefab 的角色激活选择保持，新增模型无 Collider、Rigidbody 或任务行为。站点支持面已检查，路障／长椅处的候选点已调整。
- 未执行 Play、自动化测试或 Player 构建；用户 Editor 手动验收尚未进行。脚本导入／挂载已完成；代码与两份 .meta 已由 Editor 导入流程进入 pending add，场景保持 checkout。本说明当前为新增本地文件，尚未 Mark for Add；未提交。

- 另有场景布置前参考截图 `Assets/Library/CodexAmbientNPCs/top-before.png` 及图片／目录 `.meta`，由截图工具生成并自动进入 pending add；未自行变更这些文件的 Perforce 状态。当前静态站姿预览位于 `Library/CodexAmbientNPCs/standing-authoring.png`、`Library/CodexAmbientNPCs/bridge-authoring.png`，不参与运行。

- 最终作者状态记录：`Library/CodexAmbientNPCs/final-authoring-state.json`。16 个组件均有明确 Model／Root 绑定和各自 seed／phase；Street 12、Bridge 4；原有 Transform 基线仍一致，保存后的场景中存在 16 份脚本 GUID 引用。仅执行授权的导入／编译及场景作者状态核对，没有执行运行时测试。

## 两人初版记录（2026-11-13，历史）

- 新增 `Assets/Scripts/CompactDistrict/Ambient/AmbientNpcManager.cs`、`AmbientNpcAgent.cs` 及各自 `.meta`；Editor 导入已将四个文件置为 Perforce pending add。
- 修改 `AmbientNpcIdle.cs`、`Assets/Scenes/Ch2_Dev.unity`、本说明，以及本 change 的 proposal／design／spec／tasks。必要文件已按用户授权 checkout，未提交。
- 用户授权的脚本导入／编译通过：`completed`、`failed=false`、`errors=[]`。OpenSpec strict validate 通过。
- 保存了唯一 Manager 与两个 Agent；检查全部 16,795 个已有 Transform 的名称、父子关系、激活、局部位置／旋转／缩放，无变化，居民仍为 15 人。未复制模型或修改源 prefab。
- Editor 中静态采样每个试点周围 16 个方向、1m 长段的地面／脚边和身体空间：01 的 16 个方向有支撑且无身体障碍；03 的 16 个方向有支撑，其中 14 个身体空间可用，另两段被 `Chair (7)` 阻挡。该检查不代表运行时随机路径、步态或动态避让已经验收。
- 本轮作者态记录：`Library/CodexAmbientNPCs/pilot-before.json`、`pilot-authoring-check.json`；配置与检查脚本也只存于 Library，不参与游戏运行。未进入 Play、未运行自动化测试或 Player 构建，未把原全街区／换模验收勾选完成。

## 最新修订验证记录

- 新增 `Assets/Scripts/CompactDistrict/NpcBreathing.cs` 和 `Assets/Editor/CompactDistrict/AmbientNpcAgentEditor.cs` 及 `.meta`；修改原三份 Ambient 脚本、Ch2_Dev 场景及规划说明。
- 环境脚本和区域编辑器编译通过。Unity 界面中实际核对了填色、边框手柄、Inspector 字段和区域标签；拖动边界可修改中心和尺寸，Undo 已恢复初始 4.4×4.4m。该作者态交互核对不等于 Play 动态验收。
- 可交互 NPC 默认呼吸的改动记录补丁位于 `Library/CodexAmbientNPCs/interactive-breathing.patch`，涉及 NpcInteractionAnimation、LaundryOwnerAnimation、ConvenienceOwnerAnimation；用户已授权三份脚本 checkout，补丁已应用并编译通过；原对话、接信、持信和任务流程保留，未以新增组件争抢骨骼。
- 未进入 Play、未运行自动化测试或 Player 构建，不把原任务回归或呼吸自然度写成验收通过。

- 最终作者态核对：全部 16,795 个现有 Transform 未变；居民 15 人、随机走动名单仍为 01／03；拖动／Undo 后区域已恢复为 4.4×4.4m，0 偏移、0 相对角度。证据：Library/CodexAmbientNPCs/activity-area-authoring-check.json。新脚本及 .meta 为 pending add，原场景、脚本和规划为 edit，未提交。

## 六人推广验证（2026-11-13）

- 原两个试点通过由用户明确确认；未据此声称原全街区、换模、三体型或具体时长检查均通过。
- 新增六人的支撑／身体空间与区域约束已经静态核对：街道五人各有 14 个可用的一米采样方向，桥面 16 有 10 个；起点均在扣除身体边距后的区域中。
- 现有 16,795 个 Transform、原两个 Agent 的全部序列化字段及 Manager settings／同时走动上限保持。场景保存了八个 Agent 引用，居民总数仍为 15。
- 本轮只改 Ch2_Dev 场景和本说明／四份规划，没有运行脚本变更、重新编译、进入 Play、自动化测试或 Player 构建。新增六人需在 Play 中观察路线边界、脚步、避让、暂停与原任务通路。证据位于 Library/CodexAmbientNPCs/rollout-authoring-check.json。
