## ADDED Requirements

### Requirement: 玩家对白说话人标签统一显示 Me
当前游戏对白中已显示的玩家说话人标签 SHALL 统一使用 Me，涵盖英文、中文文本表和 S1 开场现有字幕。原 Bodhi 标签的颜色和其他格式 SHALL 保留。该显示约定 SHALL 不改变角色身份、对白正文、文本键、他人称呼、纸条或旁白中的 Bodhi 姓名；原本不显示说话人标签的对白 SHALL 不因此新增标签。

#### Scenario: 玩家台词显示
- **WHEN** 显示现有带玩家姓名前缀的 Q1、Q2、S01–S04 英文或中文对白
- **THEN** 前缀显示 Me 而非 Bodhi，原正文、颜色和剧情顺序保留；原本无姓名前缀的中文台词继续只显示正文

#### Scenario: 正文中的角色姓名
- **WHEN** 显示提及 Bodhi 的周日纸条、Emilia 留言或 S1 叙事文字
- **THEN** 正文中的 Bodhi 姓名保留，不被替换成 Me
