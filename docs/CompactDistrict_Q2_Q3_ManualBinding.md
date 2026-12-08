# CompactDistrict：Q2 / Q3 手动挂载说明

## 当前状态

2026-10-02 接线更正：Q2、Q3 的任务逻辑保留，场景模型和交互位置改为用户手动提供。Q1 不再生成或自动挂载 Q2/Q3；原自动生成的两处空锚点已移除。未绑定模型时不创建替代门、人物、信或挎包。此说明取代已归档 implementation.md 中关于自动创建 Q2/Q3 模型、锚点和控制器的接线步骤。

Q3 已有 Marin 对白、拒收完成提示、持信、便条重读、亲手回包、门缝后续及 CAP_Q3 状态逻辑；正式人物和道具尚待你挂载。Q2 已有交信、留下/离开分支、截图和电话事件。源码导入/编译已获授权；这次未进入 Play。

## 挂载位置

1. 你自行把门、人物和道具摆在正确位置。
2. 在独立、始终激活的门口触发对象上手动添加 `Q2DeliveryController` 或 `Q3DeliveryController`。控制器不要放在会被隐藏的 NPC、信件、包或便条层级内。
3. 引用拖入的是 Hierarchy 中的场景实例，不能直接拖 Project 中尚未放入场景的 Prefab 资产。代码不会帮你实例化或移动模型。
4. 在 Edit 模式绑定好引用后进入 Play。缺少引用时只提示未接线，流程不启动。

## 两个控制器共有字段

| Inspector 字段 | 手动绑定内容 |
| --- | --- |
| Player | 场景的 CompactDistrictTestPlayer |
| View | 玩家视角 Camera |
| Q1 | 原 TestPlayer 上的 Q1DeliveryController，用于共享会话/输入状态 |
| Doorstep Anchor | 你放好的门前位置，可直接使用触发对象 Transform；forward 朝门外。分支距离和未指定截图机位时的取景使用此位置 |
| Door Hinge | 实际门轴 Transform；进入 Play 时的旋转作为关闭姿态 |
| Hinge Axis | 门轴的局部旋转轴，默认 Y；需反向开门时使用负轴 |
| Recipient Visual | Q2 收件人或 Q3 Marin 的模型根对象，控制器只切换显隐，不调整位置 |
| Door Interaction Collider | 你指定的敲门交互 Collider；可勾选 Is Trigger。面向它、在 3m 内按 E 敲门，进入触发区本身不会自动开始对白 |
| Recipient Interaction Collider | 可选的收件人交互 Collider，Q2 交信时可使用 |
| Interaction Layers | 敲门/HOLD/回包检测层；默认排除 Ignore Raycast |
| Memory Camera Pose | 可选的手动截图机位 Transform，位置及旋转完全沿用；不绑定时沿门前位置取景 |

控制器按绑定的 Collider 判断目标，不必再挂 DistrictDoorInteractionTarget。门口交互 Collider 不应放在开门前会隐藏的人物对象上。每个 Collider 只绑定一种角色，避免共用同一个 Collider 作为门和印记等不同目标。

## Q2 额外字段

- **Recipient Letter**：放在收件人模型层级中的信件模型。交信时显示，人物退场时随人物隐藏。
- **Hold Interaction Collider**：该信件层级中 HOLD 印记的 Collider。你手动准备 HOLD 贴图/材质；可以复用已有 `Assets/PostalOfficeART/Textures/hold.png`。控制器不生成或贴入印记模型。
- **Telephone Source / Telephone Clip**：可选，引用你摆好的室内 AudioSource 和声音。你自行设置声源位置及空间音参数。未绑定声音仍可使用 TelephoneCue 事件。

## Q3 额外字段

- **Hand Letter**：你自行放在玩家手或相机层级中的未盖章信模型。
- **Bag**：玩家挎包模型，摆在低头可看见的位置。
- **Bag Memo**：包附近可重读的便条模型。
- **Bag Interaction Collider / Memo Interaction Collider**：分别属于挎包、便条模型层级内的 Collider，可用 Trigger；保证从玩家视角可瞄准。
- 共有字段 **Recipient Letter** 在 Q3 可留空；Q3 的信始终使用 Hand Letter，不交给 Marin。

这些模型只由流程切换显隐。代码不会改变其位置/父级，也不会在清理时销毁它们。手中信的 Collider 如挡住低头回包的瞄准，可取消它的 Collider 或将它放在 Ignore Raycast 层；包和便条的交互 Collider 仍须在 Interaction Layers 内。

## 手动验收

1. 不挂载 Q2/Q3 时进入街区：不出现任何自动生成的 Q2/Q3 门、人物或锚点；数字键信件检查和三行 Hub 保持可用。
2. 手动绑定 Q2 后直接先做 Q2：门从你的门轴打开，收件人出现在你摆放的位置，E 交信只提示一次完成；分别检查留下/离开两条路线，HOLD 检查及截图。
3. 手动绑定 Q3 后直接先做 Q3：你的 Marin 模型配合对白和拒收；完成时信仍在你设置的手中位置。低头瞄准包按 E 后才恢复步行；门缝后续使用同一门轴。
4. 验证 F5 重开、禁用/启用 Q1、禁用/启用门口控制器：不销毁用户模型，不残留输入锁；原有会话状态仍保持正确。
5. 手动指定 Memory Camera Pose 后检查实际 CAP_Q2_STAY/LEAVE 和 CAP_Q3 的构图；正式模型、碰撞、门轴方向和流程实际表现尚未在 Play 中验收。

源码改动：Q1DeliveryController、DistrictDoorTask、DistrictDoorPresentation、Q2DeliveryController、Q3DeliveryController、DistrictDeliverySceneSetup。CompactDistrict_dev 场景只移除了先前生成的空锚点并清除了其旧引用，没有替你挂载新控制器。Editor 菜单现在只提供 Bind Existing HOLD Artwork，供数字键信件检查绑定已有图片，不再创建门口位置。
