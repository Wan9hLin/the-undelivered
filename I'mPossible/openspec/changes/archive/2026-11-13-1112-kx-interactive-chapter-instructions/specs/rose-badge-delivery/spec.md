## MODIFIED Requirements

### Requirement: 柜台 NPC 交互与显式绑定
新 Q2 SHALL 保留九项基础交谈引用，以及 NPC Conversation Point、Player Conversation Point。默认 NPC Standing Point 同时作为最终返回位置与朝向；Inspector 交谈点优先，留空仅解析其父级下 Q2ReturnApproach 和 Q2PlayerStandingPoint。Q2 SHALL 保持独立控制器，保留原有模型赋值与缺项诊断；Q1-only 模式移除后 SHALL 不再以单任务配置屏蔽 Q2；移除酒店门、门轴、门槛、室内引用和开门参数。自由探索中 SHALL 以指定 NPC Collider 作为候选，保留原配置距离、层过滤和实体遮挡，通过 Street 共享最近目标选择呈现独立锚点处的 E 图标加 talk／交谈；无需看准 NPC，E 只在 Q2 是当前唯一选中目标且既有业务条件有效时启动原流程。

#### Scenario: 近距离看向 NPC
- **WHEN** 玩家处于允许交互状态，靠近指定 NPC Collider 且路径未被实体阻挡，无论中心视线是否命中 NPC
- **THEN** Q2 参与全 Street 最近合格目标选择；选中时在指定位置显示 E 图标加 talk／交谈，按 E 启动既有 Note／对白流程；酒店门、柜台或其他未指定 Collider 不成为 Q2 候选

#### Scenario: 柜台开始并走到交接点
- **WHEN** 场景开始或正在交谈但尚未完成投递
- **THEN** NPC 从柜台自然待机开始，在“For me?”阶段走到 Q2ReturnApproach 并面向玩家，后续接信与故事在该点进行；酒店门关闭，NPC 保持可见；未完成的尝试异常中止后恢复原 NPC Standing Point 的自然待机并允许从头重试

#### Scenario: 未交谈与取消后的自然站姿
- **WHEN** 未完成的 Q2 初始化，或中途取消后回到待交互状态
- **THEN** NPC 立即使用双臂自然放松的待机姿态，并维持轻微呼吸；待机不依赖徽章几何检查，交谈失败清理后也恢复该姿态

#### Scenario: 小单位导入的有效徽章
- **WHEN** 绑定的徽章 FBX 局部坐标很小但经场景缩放后具有有效显示尺寸
- **THEN** 几何校验依据应用缩放后的有限非零尺寸通过，并可在隐藏状态读取网格包围盒；真正缺少 Renderer 的对象仍报告明确绑定问题

#### Scenario: 调整站位
- **WHEN** 制作者调整 NPC Standing Point 的位置或旋转并重新运行
- **THEN** NPC 从该位置和朝向开始待机，交接位置由独立 Q2ReturnApproach 决定，两点均不随 NPC 手臂动作漂移

#### Scenario: 缺少 NPC Collider 或道具
- **WHEN** 九项必要引用之一缺失或无效
- **THEN** 指出具体问题，不启动不完整投递，不用默认角色或道具冒充，玩家可继续其他有效任务

#### Scenario: Q1 更近或演示模式不开放 Q2
- **WHEN** 另一合格 Q1 目标距离更近
- **THEN** 不显示 Q2 tag，不由 Q2 独立处理 E，仍只执行全街区唯一选中目标

#### Scenario: Q2 不再被单任务开关屏蔽
- **WHEN** 已按 Ch2 tut 完成教学或直接进入探索，Q2 业务条件满足，且 Q2 是最近合格目标
- **THEN** Q2 正常显示 tag 并接受 E，旧 Q1-only 配置不再禁止其候选、交谈、完成或回位
