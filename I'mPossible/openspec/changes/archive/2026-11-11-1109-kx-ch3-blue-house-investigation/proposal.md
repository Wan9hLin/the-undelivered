## Why

玩家需要把蓝屋信的旧地址转化为新的、不确定的岛屿线索。用户已放置房屋与 NPC，可复用 Ch2 的读信、敲门和交谈能力形成首个可玩剧情段。

## What Changes

- 绑定用户替换后的 `SeashoreEnviroment/Bluehouse`、既有可旋转门与门上的 BoxCollider；NPC 初始位于门内，复用 Ch2 便利店的开门、走出、交谈及回屋过程。
- 复用 Ch2 的信件 hub、实体信查看、拖动翻面及 hint；hub 位于根 UI 下，只显示一张蓝屋信卡片。按 1 查看／收起蓝屋信，周日便条随信保留，不设独立 note 入口，也不在读信提示中混入 E。
- 字幕直接使用 Ch2 的 `UI_NPCSubtitlePanel.prefab` 和共用 Next 分页／8 秒自动推进逻辑；呈现住户九句对白，完整结束后同时记录搬家与不确定岛屿线索。

本 change 对应七项拆分中的第 2 项，受影响场景为 S08.1／故事场景 12–13。前置：`1109-kx-ch3-foundation`。

依据：[Game Design §5／§6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5／新版 H5／H6](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[Story 场景 12–18](../../../../docs/the-undelivered/zh.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。

冲突处理：DevPlan K5 和 04c 仍有场景购票／返回邮局出口、不用选择按钮等旧描述；以用户 2026-11-08 已确认并写入 Game Design／Story 的“任选信息源 → 连续双便签 → 两按钮选择；B 直接回家、次日邮局”方案为准。旧 H5 change 的共同可玩 S10 不属于本批正式路线；本次不改写该历史 change 或引用文档。

## Capabilities

### New Capabilities

- `ch3-blue-house-investigation`：信件查看、寻找蓝屋与敲门对话。

### Modified Capabilities

无；既有模块的复用不改变其原场景玩家合同。

## Impact

Assets/Scenes/Ch3_Dev.unity；Chapter3 读信与蓝屋调查控制／数据；现有信件模型、材质与 NPC 动画引用；按需适配 DistrictStampedLetterInspectionController 的通用查看行为、EnvelopeInspectionMotion、DialogueSequencePlayer、SharedDialogueAdapter 与本地化文本。

Unity 已核对为 6000.3.23f1；沿用现有 Package 与渲染管线。本次仅提出规划，不修改 Scene、Prefab、脚本、引用文档或构建配置。正式资源不足时明确占位；不将 Unity 编译、自动化测试或 Player 构建列为本 change 的默认验收。
