## MODIFIED Requirements

### Requirement: 加快接近并协调玩家就位
有效触发 Q2 后 SHALL 立即锁住玩家主动移动与视角输入，玩家独立匀速到已有 Player Conversation Point，镜头先对准 NPC Standing Point。Madeleine 在 “For me?” 朝 Q2ReturnApproach 移动时，镜头 SHALL 平滑跟随并在接信点保持构图。双方到位才执行接信。NPC 接近速度和步幅沿用各自现有设置。第 13 节点最终字幕确认且持物稳定并提交后 SHALL 释放对话控制。
#### Scenario: 按 E 至对白结束
- **WHEN** 玩家触发酒店交谈并逐拍点击 Next
- **THEN** 玩家匀速到点，镜头先对准站位再跟到接信点，鼠标移动不会转动镜头，接信须等待双方到位
#### Scenario: 取消或就位受阻
- **WHEN** 自动就位时暂停、禁用、重开或持续受阻至超时
- **THEN** 暂停冻结双方进度，取消或失败时停止就位并只释放该次对话拥有的控制，不提交投递

### Requirement: 未完成离开可重试且不丢信
Q2 未提交尝试因重开、禁用、退场或异常失败而中止时 SHALL 停止对白与动作、清理临时道具、释放输入，并依既有会话恢复规则允许重试，信仍归玩家。
#### Scenario: 动作失败后重试
- **WHEN** Madeleine 在接信或展示时本次尝试因异常中止
- **THEN** 不提交完成，恢复可交互后可重新开始，旧回调不能推进新尝试

#### Scenario: 中途走开
- **WHEN** 交谈期间尝试以移动离开
- **THEN** 玩家保持站位，当前字幕仍等待 Next

#### Scenario: 暂停与新局
- **WHEN** 交谈暂停后恢复，或开启新局
- **THEN** 恢复保持当前节拍，新局释放旧输入并清理临时道具

### Requirement: 第四与第八节点分别以两拍字幕显示
Q2 SHALL 保留原 13 个剧情节点及其语义顺序，将第 4、8 节点各拆为两个独立字幕节拍；第 2 节点的三个既有节拍保留，完整对白合计 17 拍。第 4 节点 SHALL 在英文 “with his family.” 后、中文“跟家人来这里度假。”后切换字幕；第 8 节点 SHALL 在英文 “all these years.” 后、中文“我一直带着那枚徽章。”后切换字幕。正文和引用的开闭引号 SHALL 按原有顺序连续保留，每拍均显示原说话人。

各子拍 SHALL 分别等待 Next 确认，暂停及语言切换沿用现有行为。原节点的动作通知 SHALL 只在首拍开始时触发，后半句不重复动作；最终完成仍等待原第 13 节点及稳定持物。

#### Scenario: 第四节点分两拍
- **WHEN** Madeleine 回忆小男孩来度假
- **THEN** 先独立显示 “Of course! About fifteen years ago, a little boy came here on holiday with his family.”，再显示 “Such a shy child. Always keeping to himself, thinking he couldn’t do anything right.”，之后才进入原第 5 节点；中文在相应语义边界切换

#### Scenario: 第八节点分两拍
- **WHEN** Madeleine 读到 Theo 一直带着徽章的感谢信
- **THEN** 先显示 “You may not remember me, but I’ve kept that badge with me all these years.”，再显示 “Whenever I felt I wasn’t good enough, I remembered what you said.”，原引用开头保留在首拍、结束保留在次拍，之后才进入原第 9 节点；中文对应拆分

#### Scenario: 子拍时序与动作
- **WHEN** 玩家点击 Next 推进这两个节点的子拍，或期间暂停、切换语言
- **THEN** 各子拍独立阅读和推进，原节点动作只在首拍触发一次；暂停冻结、语言切换刷新当前子拍，原剧情顺序和完成门槛保持

### Requirement: 柜台 NPC 交互与显式绑定
新 Q2 SHALL 保留九项基础交谈引用，以及 NPC Conversation Point、Player Conversation Point。默认 NPC Standing Point 同时作为最终返回位置与朝向；Inspector 交谈点优先，留空仅解析其父级下 Q2ReturnApproach 和 Q2PlayerStandingPoint。Q2 SHALL 保持独立控制器，保留原有模型赋值与缺项诊断；移除酒店门、门轴、门槛、室内引用和开门参数。

#### Scenario: 近距离看向 NPC
- **WHEN** 玩家在有效距离内，视线未被实心物体阻挡并命中指定的 NPC Collider
- **THEN** 显示 E 交谈提示，按 E 开始既有 Note／对白流程；命中酒店门、柜台或其他 Collider 不启动 Q2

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

### Requirement: 读完并持稳后才完成一次
新 Q2 SHALL 在第 13 节点末拍经 Next 确认且 Madeleine 持稳信与徽章后，才一次性提交已送达并显示角落任务完成约 2 秒。此前 SHALL 不因开始递信或老板接信而提交完成。完成后信和徽章 SHALL 归 Madeleine，玩家可恢复探索，不出现选择按钮、奖励、惩罚或强制下一任务标记。

#### Scenario: 正常提交
- **WHEN** 第 13 节点末拍经 Next 确认并达到稳定持物状态
- **THEN** 新 Q2 只提交一次完成，玩家可离开，不能重复交信或拿回实体徽章

#### Scenario: 重复按键或转头
- **WHEN** 玩家在对话中移动鼠标或连续按交互键
- **THEN** 玩家视角保持锁定，字幕等待 Next，不重复接信、重复道具或提前完成
