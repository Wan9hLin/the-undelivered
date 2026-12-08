## ADDED Requirements

### Requirement: Q1 信封与便条只提供旧剧院线索
Q1 的信件检查及任何复用的可读正面 SHALL 显示 Henry、Clara、Rue Berri · Central Theatre · Upstairs Projection Room 与 UNDELIVERED。Emilia 的 Note SHALL 仅说明剧院已拆、Henry 曾是放映员、建议去旧址附近问人。信封、Note、查看标题与占位文字 SHALL 不预先显示黄色公寓或 302，也不强制玩家在便利店对白中查看信封。EN 文字 SHALL 对应最新 Story，ZH SHALL 保留同义信息与英文人物名。

#### Scenario: 问路前查看 Q1
- **WHEN** 玩家尚未接触店主就查看 Q1 信封、背面或 Note
- **THEN** 只能获得旧剧院地址与问路动机，找不到新公寓或 302 信息

#### Scenario: 问路后再看或切换语言
- **WHEN** 已知新住址的玩家再次查看并切换 EN/ZH
- **THEN** 原信封继续保留寄出时的旧地址，不被自动补写新住址，查看不改变任务进度
