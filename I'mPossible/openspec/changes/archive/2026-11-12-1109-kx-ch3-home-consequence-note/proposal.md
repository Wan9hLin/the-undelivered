## Why

在比较选择前，玩家需要看到按计划回家与继续等待各自意味着什么。第二张应复用第一张的呈现机制，连续接续而非新增查询或点击关卡。

## What Changes

- 第一张便签完整结束后，按用户补充要求像 Hub 一样平滑缩小移到左侧，动画结束后自动打开“今天先回家”中央便签；第一张完整文字持续可见。
- 按故事稿五句自言自语逐项写出安排和后果，保留第一张内容。
- 以独立完成事件交给最终选择界面，处理暂停、重开及重复回调。
- 按用户后续要求，已实现的自言自语统一复用 NPC 对话脚本与 `UI_NPCSubtitlePanel.prefab`：包括两张便签及 Q1 坏信箱两句、洗衣店问路提醒，沿用 Next／分页自动推进；触发与任务完成条件保留。

本 change 对应七项拆分中的第 4 项，受影响场景为 S08.4／故事场景 15 第二张便签。前置：`1109-kx-ch3-ferry-cost-note`。

依据：[Game Design §5／§6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5／新版 H5／H6](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[Story 场景 12–18](../../../../docs/the-undelivered/zh.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。

冲突处理：DevPlan K5 和 04c 仍有场景购票／返回邮局出口、不用选择按钮等旧描述；以用户 2026-11-08 已确认并写入 Game Design／Story 的“任选信息源 → 连续双便签 → 两按钮选择；B 直接回家、次日邮局”方案为准。旧 H5 change 的共同可玩 S10 不属于本批正式路线；本次不改写该历史 change 或引用文档。

纸面素材沿用任务 3 的共用配置：`Assets/SeashoreArt/Texture/Original Note.PNG`，在第二张便签中继续使用同一原图与动态文字层。

## Capabilities

### New Capabilities

- `ch3-home-consequence-note`：直接回家后果便签。

### Modified Capabilities

Q1 自言自语的字幕呈现改为现有 NPC 对话面板，触发条件、任务门槛与完成结果保留；此扩展来自用户对“所有自言自语”的明确补充要求。

## Impact

Chapter3 共用便签数据／流程控制、第一张收边动画与第二张内容配置；Ch3_Dev 的同一便签视图及既有 NPC prefab 实例引用；共用 `DistrictConversationPanel` 显示层级与 Q1 自言自语调用点；本地化文本。

Unity 已核对为 6000.3.23f1；沿用现有 Package 与渲染管线。实施修改上述流程、共用面板与配置脚本，复用既有 Scene／Prefab 引用，不修改引用设计文档或构建配置。正式资源不足时明确占位；不将 Unity 编译、自动化测试或 Player 构建列为本 change 的默认验收。
