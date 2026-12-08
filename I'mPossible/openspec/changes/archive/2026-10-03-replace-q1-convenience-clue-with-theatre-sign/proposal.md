## Why

当前 Q1 把便利店处的检查点显示为“旧中央剧院原址”，但美术已提供可辨认的中央剧院遗址。把辅助线索放回剧院内的介绍牌，能让玩家先了解遗址，再循老放映员的线索寻找公寓住户。

## What Changes

- 撤掉便利店的 Q1 线索交互及初始化必填依赖，便利店建筑继续作为街区布景。
- 在 Q1 Controller 留出默认为空的 `Theatre Sign Collider` 序列化字段，由用户把剧院内现有告示牌的 Collider Assign 进去；不自动生成、寻找、摆放或绑定告示牌。
- 近距离对准已绑定的告示牌按 E，复用共用检查呈现，阅读剧院历史正文和联系老放映员的小备注。时间沿用旧设定的“二十年前”；不虚构具体年份、火灾或其他毁损原因。
- 备注引向剧院后方公寓，不给出 302 或精确导航。告示牌可跳过，手写信箱仍是 302 解锁的唯一线索条件。
- 未 Assign、Collider 无效时只停用这条辅助交互，不阻止 Q1 初始化或信箱投递，也不回退到便利店。
- 告示牌阅读继续复用 `FLAG_Q1_SAW_LOGO` 辅助记录；不增加任务、截图 ID 或强制阅读步骤。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `q1-delivery`: 将可跳过的剧院标志检查替换为手动绑定的剧院告示牌阅读，定义正文、备注、未绑定行为和便利店依赖移除。

## Impact

- 预计实施文件：`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`、`Assets/Resources/Localization/en.json`、`Assets/Resources/Localization/zh.json`；必要时清理现有 Q1 消费方的旧字段引用。Unity 版本已核对为 6000.3.23f1，沿用现有检查、输入和本地化机制，无 Package 或 Build Settings 变更。
- `CompactDistrict_dev.unity` 当前保存便利店线索引用，`TownArt.unity` 当前相应字段为空。优先通过脚本字段迁移和手动挂载说明交付，不自动保存场景或改动用户美术；若实施确需修改 Scene/Prefab，先列出路径并确认 checkout。新增字段不得使用旧便利店 Collider 的序列化迁移映射。
- 依据：`../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 Q1；`../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` K2；`../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` Q1.1。它们原先规定剧院标志为辅助线索，本次按用户明确要求替换为遗址告示牌；信箱核心条件、洗衣店提示、老人演出与 CAP_Q1_MAILBOX/CAP_Q1_DOOR 保持。
- 旧剧情文档中的 Q1→Q2→Q3 固定顺序已被 `free-order-district-deliveries` 主规格取代，本次保持自由排序，不恢复旧锁门顺序。
- 文案草稿与原因边界见 design.md；新增“找到本人再交付”的邮务规则、改动 Emilia 便条／老人对白不属于本次范围。世界具体年份和毁损原因未确定，不作为实施阻塞；仅用相对时间和遗址现状。
- 仅规划本次 change，不修改主设计文档、开发计划、源码或场景。实施验收提供 Unity Editor 手动步骤，不主动运行 Unity 编译、自动化测试或 Player 构建。
