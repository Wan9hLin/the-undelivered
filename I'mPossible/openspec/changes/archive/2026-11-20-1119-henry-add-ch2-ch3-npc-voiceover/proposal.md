## Why

Ch2_Dev 和 Ch3_Dev 的互动对白已有字幕和部分配音接线。需要按本次交付的 `NPC_CHAT.zip` 逐句核对 NPC 和 Bodhi 的录音与现行对白，确保当前游戏播放的是对应角色、台词和动作节拍的录音，并给声音设计师一份可直接补录的缺漏清单。

## What Changes

- Ch2_Dev 覆盖 Q1 的洗衣店老板、便利店老板、Henry，以及 Q2 的旅店老板／Madeleine。Ch3_Dev 覆盖 S08 蓝屋住户与售票员。以实际场景绑定、运行时节拍和英文原文为准，包括同一句拆成的多个呈现节拍。
- 对照录音内容和现行对白 ID。复用已经正确接入的录音，并补上 Bodhi 与这六位角色交谈时的录音。跳过无对应台词的素材，缺失或内容不符的录音按角色、对白 ID 和台词报告。
- 洗衣店老板指路这句的英文字幕采用录音措辞，中文字幕同步翻译。
- 移除蓝屋中 Bodhi 未配音的追问 `S08-HOUSE-03`。住户说完收件人已搬走后，直接接到岛屿线索。
- 沿用现有 NPC 字幕、Next／自动推进、任务动作及结束条件、VO 音量控制和中断清理。

## Capabilities

### New Capabilities

### Modified Capabilities

- `shared-dialogue-presentation`：为 Ch2_Dev、Ch3_Dev 的现行互动对白按节拍接入 NPC 和 Bodhi 的录音，并定义缺失素材的回退和核对结果。

## Impact

- 影响范围为实际运行的 Q1／Q2 与 S08 对白、其使用的声音资源与必要绑定。优先沿用已有对白播放器及 VO 输出。Unity 版本、Package、构建配置和章节交接逻辑沿用现有项目设置。
- 依据 [游戏设计 §4、§5 与 §7](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[简明开发计划 §1、§2 与 §5](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[第二章场景 Q1／Q2](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)和[第三章场景 S08](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。目标与现行游戏设计一致。第二章文档记录较长对白，当前运行时已缩减 Q1 部分行并将 Q2 第 2 节点拆分为多个字幕节拍，按当前游戏逐拍对录音。第三章采用港口蓝屋和售票员流程，补充文档归档的南站旧稿不参与本次录音映射。
