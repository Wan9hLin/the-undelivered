## ADDED Requirements

### Requirement: 原 CLOSE 类别对玩家统一显示为 UNDELIVERED
当前邮局分信及复用其类别的可玩章节 SHALL 将原 CLOSE 的玩家可见名称统一为 UNDELIVERED／未送达，包含章文字、篮标签、相关提示与实际可见落印。系统 SHALL 保留原第四类的判断、固定信件答案、反馈、点击区域、入篮判定、自动分信和第五篮规则；另三类仍为 DELIVER、HOLD、RETURN。代码内部 Close 身份 SHALL 不因显示名称更新而改变其序列化含义。

#### Scenario: 手动选择第四类
- **WHEN** 玩家对原本应选 CLOSE 的信执行同一套查看、选章、落印与入篮动作
- **THEN** 章／篮／可见印记显示 UNDELIVERED，原正确答案仍正确且只计一次，错误章／错误篮反馈保持

#### Scenario: 自动分信与章节复用
- **WHEN** 原第四类在自动分信或已接入的后续办公室章节出现
- **THEN** 名称与手动阶段一致，原动画、计数和第五篮未盖章入口不变；关闭按钮和关门文字不被误改

### Requirement: UNDELIVERABLE 仅是新 Q2 信封标记
Q1 信封 SHALL 使用 UNDELIVERED，Madeleine 信封 SHALL 使用 UNDELIVERABLE 表示地址模糊无法常规投递。该标记 SHALL 不成为新分信类别，不新增可用章或篮，也不表示收件人拒收。本轮街区 SHALL 只要求电影院和玫瑰石两封活动信；邮局 DELIVER／HOLD／RETURN 三类仍保留，不因旧姐妹／Marin 投递停用而删减分信类别。

#### Scenario: 对照两个故事信封
- **WHEN** 玩家查看 Henry 与 Madeleine 的两封活动信
- **THEN** 分别看到 UNDELIVERED 与 UNDELIVERABLE，不把徽章信改成第五类或拒收，不要求旧任务参与本轮验收
