# rose-badge-delivery Specification

## Purpose

让 Bodhi 在 Rue Rose 寻找模糊地址所指的手工制品店，把 Theo Martin 长大后寄出的信与玫瑰石徽章交给 Madeleine Moreau，并通过酒店接待柜台边的 NPC 交谈故事看见十五年前的一句鼓励如何持续影响一个人。

## Requirements

### Requirement: 模糊地址只提供寻找依据
新 Q2 SHALL 位于 Rue Rose 的既定手工制品店，收件人为老太太 Madeleine Moreau，寄件人为已长大的 Theo Martin。信封 SHALL 只写 Rue Rose 上一家手工制品店的老板、该街的一家手工制品店、Theo Martin 和 UNDELIVERABLE；SHALL 不显示精确店名、门牌、老板姓名或邮戳日期。Emilia 的 Note SHALL 只说明地址模糊、寄信人希望送到、建议再寻找，不透露徽章、十五年前的往事或信件正文。

#### Scenario: 找到店铺前查看
- **WHEN** 玩家查看新 Q2 信封和 Note
- **THEN** 获得 Rue Rose 与手工制品两条寻找依据，尚不知道 Madeleine 姓名、徽章或联系方式，UNDELIVERABLE 不被解释成拒收

#### Scenario: 街道和店铺识别
- **WHEN** 玩家寻找新 Q2 的收件地点
- **THEN** 可依据 Rue Rose 街牌和店铺手工制品特征识别目标，原信封不被补写精确地址，不出现精确门口导航

### Requirement: 十三句故事与简化接信取石
新 Q2 SHALL 保留原 Story Q2 的 13 个对白节点及 EN/ZH 语义顺序，按最新用户要求将第 2 节点拆成三个独立字幕。第 1 节点 Bodhi 只说明来意；Madeleine 说“For me?”时 SHALL 从 NPC Standing Point 走到 Q2ReturnApproach，站稳并面向玩家后才伸右手接信。实际接稳后 SHALL 单独显示“Wait… this badge!”，右手继续持信，左手靠近信件、手中显示玫瑰石、翻掌向上并向玩家展示。展示稳定后 SHALL 单独显示“What’s it doing here?”，再接原第 3–13 节点。中文对应“给我的？”、“等等……这枚徽章！”、“怎么会在这里？”。玫瑰石 SHALL 使用已绑定的单一实例，按模型轴心与厚度贴合掌面，先定位再显示。信件 SHALL 仅使用一个模型，不要求密封／打开、折叠／展开、信纸正文或联系方式显示对象。第 8–12 节点的读信和联系方式信息 SHALL 继续由原对白表达。Theo SHALL 不现场出场，十五年 SHALL 指赠徽章至今，不表现为信积压十五年。

#### Scenario: 正常完整演出
- **WHEN** 玩家在有效距离看向酒店柜台 NPC 并按 E 开始新 Q2
- **THEN** 第 1 节点说明来意后，NPC 以“For me?”触发走到交接点并转向玩家；接稳信后以“Wait… this badge!”触发取石展示，展示稳定后才说“What’s it doing here?”，随后原第 3–13 节点继续；完成后带物件回默认站位，不添加联系成功或重逢

#### Scenario: 接信与字幕的动作屏障
- **WHEN** 接近交接点、转向、接信或取石展示仍未完成
- **THEN** 后续动作和字幕不得仅因固定秒数到期提前开始；“Wait… this badge!”等待实际接稳信，“What’s it doing here?”等待托石展示稳定，暂停冻结动作与字幕等待，语言切换刷新当前独立字幕

#### Scenario: 展示过程与终态
- **WHEN** 玫瑰石在左手出现并开始展示
- **THEN** 玫瑰石随左手平滑翻转、前伸，右手持续持信；只有前伸结束且掌心朝上、道具稳定可见才算取石完成，暂停冻结每一阶段，中断重试恢复未取石状态

#### Scenario: 实际接信前
- **WHEN** NPC 尚未接稳信件
- **THEN** 玫瑰石不可见，不提前取石；接信后无需切换信封开合或展开信纸模型

### Requirement: 读完并持稳后才完成一次
新 Q2 SHALL 在第 13 节点末拍经 Next 确认且 Madeleine 持稳信与徽章后，才一次性提交已送达并显示角落任务完成约 2 秒。此前 SHALL 不因开始递信或老板接信而提交完成。完成后信和徽章 SHALL 归 Madeleine，玩家可恢复探索，不出现选择按钮、奖励、惩罚或强制下一任务标记。

#### Scenario: 正常提交
- **WHEN** 第 13 节点末拍经 Next 确认并达到稳定持物状态
- **THEN** 新 Q2 只提交一次完成，玩家可离开，不能重复交信或拿回实体徽章

#### Scenario: 重复按键或转头
- **WHEN** 玩家在对话中移动鼠标或连续按交互键
- **THEN** 玩家视角保持锁定，字幕等待 Next，不重复接信、重复道具或提前完成

### Requirement: 未完成离开可重试且不丢信
Q2 未提交尝试因重开、禁用、退场或异常失败而中止时 SHALL 停止对白与动作、清理临时道具、释放输入，并依既有会话恢复规则允许重试，信仍归玩家。

#### Scenario: 中途走开
- **WHEN** 交谈期间尝试以移动离开
- **THEN** 玩家保持站位，当前字幕仍等待 Next

#### Scenario: 暂停与新局
- **WHEN** 交谈暂停后恢复，或开启新局
- **THEN** 恢复保持当前节拍，新局释放旧输入并清理临时道具

#### Scenario: 动作失败后重试
- **WHEN** Madeleine 在接信或展示时本次尝试因异常中止
- **THEN** 不提交完成，恢复可交互后可重新开始，旧回调不能推进新尝试

### Requirement: 新故事状态与旧分支隔离
新 Q2 的完成、Note 已读及演出状态 SHALL 与姐妹来信、Marin 拒收状态隔离。接入电影院／玫瑰石双卡 Hub 前 SHALL 可在明确配置的独立入口验收，不改变 Q1 进度或覆盖已有截图。旧姐妹／Marin SHALL 不作为本轮活动任务或本模块必需验收入口；保留的旧数据不构成当前完成门槛，未定义的 S08 回忆映射不以徽章故事冒充。

#### Scenario: 徽章故事先完成
- **WHEN** 玩家独立完成新 Q2
- **THEN** 只提交玫瑰石完成，Q1 进度不被改变；不激活或伪造旧姐妹／Marin 结果，已有截图不被替换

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

### Requirement: 互动结束后走回默认站位
新 Q2 SHALL 在末节点及稳定持物提交已送达、释放 Q2 输入租约并结束既有完成反馈后，按 Return Delay 等待并收回展示手，带着信和玫瑰石走回 NPC Standing Point。到达后 SHALL 使用该点朝向站好，持续保持可见与持物，不重复交付。Q2 SHALL 不控制酒店门、不进入室内或隐藏 NPC；相关门绑定、角度、时长、室内锚点和状态逻辑 SHALL 删除。

#### Scenario: 返回默认站位
- **WHEN** 互动完成且既有完成反馈结束
- **THEN** NPC 带信和玫瑰石沿户外路线返回默认站位，按站位朝向站好并保持可见，酒店门不被 Q2 操作，玩家可自由行走，已送达保留

#### Scenario: 已经位于默认站位
- **WHEN** 返回开始时 NPC 已在 NPC Standing Point 附近
- **THEN** 可原地调整朝向并进入稳定持物姿态，不重复走动或报零距离错误

#### Scenario: 暂停与重开
- **WHEN** 返回途中暂停、重开或禁用后再启用
- **THEN** 暂停冻结当前进度；新局清理旧回调并恢复未交付自然待机，同局已返回者保持默认站位可见与持物，输入租约不会残留

#### Scenario: 返回失败
- **WHEN** 返回动作中断或超时
- **THEN** 报告具体原因并保留已送达，恢复默认站位可见持物姿态，世界输入可用

### Requirement: 加快接近并协调玩家就位
有效触发 Q2 后 SHALL 立即锁住玩家主动移动与视角输入，玩家独立匀速到已有 Player Conversation Point，镜头先对准 NPC Standing Point。Madeleine 在 “For me?” 朝 Q2ReturnApproach 移动时，镜头 SHALL 平滑跟随并在接信点保持构图。双方到位才执行接信。NPC 接近速度和步幅沿用各自现有设置。第 13 节点最终字幕确认且持物稳定并提交后 SHALL 释放对话控制。

#### Scenario: 按 E 至对白结束
- **WHEN** 玩家触发酒店交谈并逐拍点击 Next
- **THEN** 玩家匀速到点，镜头先对准站位再跟到接信点，鼠标移动不会转动镜头，接信须等待双方到位

#### Scenario: 取消或就位受阻
- **WHEN** 自动就位时暂停、禁用、重开或持续受阻至超时
- **THEN** 暂停冻结双方进度，取消或失败时停止就位并只释放该次对话拥有的控制，不提交投递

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
