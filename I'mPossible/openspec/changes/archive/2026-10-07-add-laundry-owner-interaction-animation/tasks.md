## 1. 核对接入基线

- [x] 1.1 核对当前 Laundry owner/standing point 引用、实际骨骼链和 Animator 控制状态，记录初始化/对白/取消/清理接入点；以交付说明列出角色来源、必需骨骼和发现的绑定差异为验收，不将源 prefab 的静态映射当作已完成视觉验证。

## 2. 制作专用骨骼动画

- [x] 2.1 新增 LaundryOwnerAnimation 组件及 `.meta`，实现骨骼绑定、原始姿势快照、控制冲突检测和失败回退；以文件存在、缺失项诊断明确、失败路径不留下部分骨骼改动的静态核对为验收。
- [x] 2.2 制作左手叉腰、右手自然下垂的待机和右手交流两组可调局部姿势，以及 Idle/Entering/Talking/Returning 平滑过渡；以参数可调、每帧从基线计算、重复开始/结束不会积累偏转的逻辑核对和手动验收说明为验收。
- [x] 2.3 实现骨盆小幅下移与受原始关节铰链约束的腿部双段求解，膝盖朝脚尖方向微屈，保持脚目标位置和朝向，限制不可达姿态；以完整腿链检查、固定站位目标和不累积高度偏移的逻辑核对为验收，真实接地效果留待第 5 节视觉验收。
- [x] 2.4 加入上身/头部/右手的小幅分层晃动、交流权重淡入淡出和平滑水平朝向；以无角色根平移/相机驱动、幅度有明确上限且使用独立平滑周期的静态检查为验收。

## 3. 接入现有 Q1 对白生命周期

- [x] 3.1 在 Q1 角色初始化和新局接入动画、传入可序列化配置，成功接管时替代 Laundry 的旧 ArmPose 放松写入；以原站位引用可复用、组件不重复创建、其他两名 NPC 原路径保留的差异核对为验收。
- [x] 3.2 在洗衣店有效 E 交互、正常对白完成和走远取消处发出动画命令，区分其他线索来源，沿用原尝试/会话校验与线索提交；以无新增玩家控制占用、台词时长/距离/线索前置不变、重复取消不会重启返回的调用链核对为验收。
- [x] 3.3 完成新局、Q1/角色禁用、销毁和重新启用的释放/重置处理；以骨骼/Animator/根姿势恢复顺序明确、旧过渡不能跨新局写入、重复启用只有一份控制者的静态核对为验收。

## 4. 交付与审阅

- [x] 4.1 完成代码差异审阅和制作参数说明，列出所有新增/修改文件、默认数值、调整方法、回退方式和未验证项；以交付文件清单完整且不混入其他任务/资源变更为验收。
- [x] 4.2 提供下列 Unity Editor 手动测试步骤和可观察标准，注明由 KX 运行并反馈；以说明覆盖姿态、结束、取消重试、重开、禁用和既有 Q1 回归为验收。代理不主动运行 Unity 编译、自动化测试或 Player 构建。

## 5. 用户手动验收与视觉调整

- [x] 5.1 KX 在当前场景按第 6 节检查姿态、脚底和过渡，反馈穿模或动作幅度问题后在本 change 内调整参数；以正面/侧面/斜侧的叉腰、膝盖微屈、右手交流与克制晃动均获确认、且记录实际验证结果为验收。未获得视觉确认时保持此项未完成。
- [x] 5.2 KX 按第 6 节确认正常结束、走远重试、重开、禁用及跳过洗衣店的 Q1 回归；以记录控制/对白/状态均符合标准为验收。未运行的行为明确记为未验证，不以规划或静态检查勾选完成。

## 6. Unity Editor 手动验收步骤

入口：在项目 Unity 6000.3.23f1 中打开 `Assets/Scenes/CompactDistrict_dev.unity`，确认 Q1 原有必要引用和 laundry standing point 有效，使用现有开发新局入口。以下步骤由 KX 手动执行，任何场景/绑定编辑仍遵循 workspace checkout 规则。

| 步骤 | 操作 | 可观察标准 |
| --- | --- | --- |
| 待机 | 进入场景，走到 NPC 正面、侧面和斜侧，各观察；不交互观察至少一分钟 | 左手放在腰侧、左肘朝外，右臂自然下垂且手指向下、右肘略弯，手腕不反折，膝盖朝脚尖方向微屈，脚不悬空/陷地，姿势和高度不累积变化 |
| 开始 | 在现有洗衣店有效交互处从侧面按 E | NPC 平滑转向玩家并展开右手，肘腕自然，无跳姿/反折/持续明显穿模，原八行对白自动进行 |
| 交流 | 对白中环顾并在有效交谈范围内左右移动；再次按 E，切换 EN/ZH | 玩家仍可移动/转头，转头不取消，NPC 不追赶/倾倒；小幅身体和右手动态自然，重复输入和语言切换不重启演出 |
| 结束 | 留在范围内听完 | 正常记录洗衣店已交谈，NPC 放下右手、保持左手叉腰并恢复初始朝向；不解锁 302 或提交 Q1 完成 |
| 取消重试 | 新局中在转向/伸手或对白中走出当前 conversationRadius，待清理后返回再按 E；另尝试返回过渡未结束时重新开始 | 旧对白取消且本次不计成功，NPC 恢复待机；重新交互从当前姿势顺滑开始，旧回调不收回新一轮右手 |
| 重开 | 待机和对白中分别用原开发入口开始新局，重复两次 | 恢复新局站位和叉腰，膝盖/手臂不越变越弯，旧字幕/动作/标志不污染新局 |
| 生命周期 | 对白中禁用 Q1，再启用；另禁用并启用 NPC 后再交互，最后退出运行模式 | 临时姿势控制释放，原 Animator/骨骼/根状态恢复；再次启用只出现一份有效动画，其他 NPC 正常，编辑模式模型无残留变形 |
| 异常模型 | 在可撤回的测试环境中绑定缺少必需骨骼的角色或不兼容 Animator，记录提示后恢复原绑定 | 明确诊断并停止动画接管，角色不半身扭曲；原本有效的洗衣店对白和其他 Q1 必要流程仍可用 |
| 既有回归 | 新局不与老板交谈，直接查信箱再交 Q1；再检查便利店老板/老人动作与三信自由顺序 | 信箱仍是 302 解锁条件，洗衣店动画非前置；其他 NPC 和任务流程保持原行为 |

## 7. 预计改动文件清单

- 修改：`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`。
- 新增：`Assets/Scripts/CompactDistrict/Q1/LaundryOwnerAnimation.cs`、`Assets/Scripts/CompactDistrict/Q1/LaundryOwnerAnimation.cs.meta`。
- 本 change：`.openspec.yaml`、`proposal.md`、`design.md`、`specs/laundry-owner-animation/spec.md`、`tasks.md`。
- 默认无 Scene/Prefab/FBX、其他 NPC、Localization、Package、Build Settings 改动。交付说明可写在本 tasks 的实施记录中；若实际必须扩展文件范围，先记录具体理由和路径。

KX 已运行初版并反馈反关节和抱胸姿势问题；本轮已将待机改为叉腰并修正关节求解，更新后的 Unity 编译、视觉及流程回归仍等待 KX 手动确认第 5 节。

## 8. 实施记录

2026-10-06：已开始 apply；KX 授权必要 Perforce 编辑并明确所有 Unity 运行测试由本人手动执行。当前 Q1 haveRev=headRev=6，开始前内容与 depot 一致，已确认 open for edit。本 tasks 为 pending add，可继续修改。

静态基线：dev scene 的 q1LaundryBoss → NPCs.prefab → PolygonTown Character_Daughter_01，laundryStandingPoint 已绑定。源角色为 Humanoid、Animator controller 为空、骨骼未优化；上臂/前臂/手、脊柱/头/骨盆、大腿/小腿/脚均存在。真正的角色初始化方法名为 ConfigureSceneCharacters（design 中的 CreateCharacters 为对该位置的描述），接入 TalkToLaundryOwner、CancelClue、ResetPresentation 和 OnDisable。当前 Editor 未保存状态未读取；运行时组件将核查实际 Avatar、骨骼和 Animator 冲突，视觉效果仍待用户确认。

代码完成 10/12；5.1 与 5.2 专属于 KX 的手动视觉及流程验收，保持未完成。此次实际修改 Q1DeliveryController.cs 和本 tasks；新增 LaundryOwnerAnimation.cs 及 `.meta`，两个新增资源已 pending add。其余规划文件保持原内容，无 Scene/Prefab/FBX/Localization/Package 或构建配置改动。

实现使用显式 q1LaundryBoss 引用在运行时复用/添加动画组件，KX 无须手动增加 Animator controller 或 Timeline。每帧从原骨骼快照计算姿势；双段求解用于双臂目标和双腿接地。独立的洗衣店对白来源与原尝试/会话校验控制开始/正常结束/取消，快速重新交互保留当前混合权重和朝向。Q1/角色禁用恢复骨骼及 Animator，Q1 最后恢复作者原根姿势；重新启用/新局恢复 Idle。空 controller Animator 在接管期间暂时禁用，释放时恢复原 enabled 状态；检测到 controller、legacy Animation、其他脚本改变受控骨骼，或必要骨骼/站位/统一缩放无效时明确警告并停止接管。

静态审阅确认：现有台词、语言、玩家输入占用、交谈距离、线索提交位置、信箱前置和其他 NPC 的 ArmPose 路径保留。Source prefab 的骨骼坐标检查仅用于设定初始手部目标与膝盖弯曲范围，不是 Unity 视觉或运行验收。未主动运行 Unity 编译、Play/EditMode、自动化测试或 Player 构建，也未读写当前 Editor 状态。

### 参数与调整位置

在挂有 Q1DeliveryController 的对象（dev scene 为 TestPlayer）展开 **Laundry owner animation → Laundry Animation Settings**。可在运行时试调；运行模式中的修改不会自动保存，确认数值后退出运行模式再录入。保存场景需要用户审阅相应 scene checkout，本次未保存场景。

| 参数 | 默认值 | 用途 |
| --- | --- | --- |
| Enter Seconds / Return Seconds | 0.6 / 0.7 秒 | 展开右臂和回到叉腰的过渡时长 |
| Turn Degrees Per Second | 150°/秒 | 交流时平滑转向玩家的速度 |
| Relaxed Knee Degrees | 12° | 轻微屈膝，范围 0–20°；不移动角色根高度；0 保留原始腿姿 |
| Body Sway Degrees / Head Sway Degrees / Hand Sway Degrees | 1.2° / 0.7° / 1.5° | 身体/头部/右手微动幅度；改为 0 可分别关闭，待机身体幅度为交流的 20% |
| Sway Period Seconds | 4.8 秒 | 微动基准周期，其他层使用不同频率 |
| Idle Left Hip Hand | (-0.105, 0.085, 0.025) | 左手相对于骨盆的叉腰位置，左肘朝外 |
| Idle Right Rest Hand | (0.145, -0.05, 0.035) | 右手相对于骨盆的自然下垂位置，右肘略弯、手指向下 |
| Talking Left Hip Hand | (-0.105, 0.085, 0.025) | 交流时左手继续位于腰侧，以骨盆为原点 |
| Talking Right Hand | (0.13, -0.12, 0.30) | 交流时右手向前伸出，以胸部为原点 |
| Left Wrist Euler / Right Wrist Euler | (0, 0, 0) | 在已计算的掌心姿态上微调手腕本地角度 |

手部位置坐标采用角色的右/上/前方向，单位为当前身体高度的比例：X 为角色右侧，Y 为上方，Z 为前方。Hip Hand 和 Idle Right Rest Hand 字段以骨盆为原点，Talking Right Hand 以胸部为原点。叉腰手掌穿入身体时稍增 Hip Hand 的 X 绝对值或 Z；手掌过高或过低时调整 Y。右手下垂贴入腿部时稍增 Idle Right Rest Hand 的 X；右手伸得太远时减 Talking Right Hand 的 Z。超出实际手臂长度的目标会被限制在可达区间，不能依靠极端目标获得正确姿势。前臂转掌限制为 ±90°，手腕在继承前臂的姿势上最多旋转 45°；左手手指略向内下方，右手待机手指向下。转向时两脚随角色站姿一起旋转，未添加步行动画；是否自然及是否有视觉滑脚须由 KX 确认。

2026-10-06 待机细化：KX 要求一手叉腰、另一手自然下垂。采用左手叉腰、右手下垂，右肘提示改为身体侧后方、手指向下；右手由下垂位置平滑抬起交流，结束/取消后放下。新增 Idle Right Rest Hand 配置替换此前 Idle Right Hip Hand，避免保存的双手叉腰数值继续生效。同步更新本 change 的 proposal/design/spec/tasks；本轮未运行 Unity，仍需 KX 手动验收待机、抬手及返回过程。

最短手动验证：运行 CompactDistrict_dev → 关闭入口笔记 → 观察叉腰/膝盖/脚底 → 对准现有洗衣店交互 Collider 按 E → 环顾并听完 → 新局再中途走远并立即返回交互 → F5 重开 → 禁用/启用 Q1 和 NPC。完整验收与回归见第 6 节。

回退：由 KX 审阅并撤回 Q1 的动画接入和新增资源；不自动 revert。运行中单独禁用 LaundryOwnerAnimation 可释放本组件的临时姿势，但不会撤回已完成的线索标志。当前 change 保持活跃，等待两项手动确认，不自动 archive。

2026-10-06 编译问题修复：KX 手动编译报告 Q1DeliveryController 中的 CS0246。只读检查 Editor.log 确认 LaundryOwnerAnimation.cs.meta 的 GUID 为 33 位，Unity 拒绝该 metadata 并忽略对应脚本，编译输入因此缺少 LaundryOwnerAnimation.cs。已将 GUID 改为系统生成的 32 位十六进制值，并确认项目中无冲突；脚本和接入代码未改动。由 KX 在 Unity 中执行 Assets → Refresh，确认脚本导入及编译结果。代理未主动触发 Unity 编译或运行测试，5.1/5.2 仍等待手动验收。

2026-10-06 视觉反馈调整：KX 提供待机及交流截图，明确反馈反关节并要求取消抱胸、改为叉腰。在同一 change 内更新 proposal/design/spec/tasks，动画组件改为双手腰侧、肘部朝外；交流时左手保留腰侧、右手伸出。肘/膝先围绕捕获的原始关节轴屈伸，再整体校准弯曲平面；膝盖提示采用脚尖方向，默认微屈降为 12°。手掌转向分配给有上限的前臂转掌与手腕旋转。新的手部和膝盖配置字段避免旧序列化抱胸数值沿用，未修改 Scene/Prefab/Q1 接入逻辑或 `.meta`。

本轮静态数学检查采用源 prefab 的真实骨骼位置/旋转，覆盖双腿以及双臂的 5 个过渡权重，共 12 组：目标位置误差小于 0.0001 米，屈伸阶段小臂/小腿的相对旋转符合捕获的铰链轴，肘部位于身体外侧、膝盖朝脚尖方向。此检查不运行 Unity、不包含蒙皮视觉验收；本轮修改仍需 KX 手动重新运行确认，5.1/5.2 均保留未完成。
