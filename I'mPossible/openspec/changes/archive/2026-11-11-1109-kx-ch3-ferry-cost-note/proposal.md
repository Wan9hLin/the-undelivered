## Why

渡轮时间表与售票员需要作为等价入口，引出同一段自言自语和中央便签。单一呈现组件可直接供下一张便签和最终比较复用。

## What Changes

- 直接绑定场景现有 `SeashoreEnvironment/TimeSign` 与 `NPC_TicketMan`（用户称 `NPC_ticketMan`）及其 Collider，分别作为时间表与售票员入口；获岛屿线索后任选其一完整交互即可推进。保留原对象与碰撞体，不另造重复对象或命中体。
- 新建共用便签呈现组件，以字幕事件逐项写入第一张便签并保留完整数据。
- 实现查询完成、暂停恢复、中断重试和单次交接；查询不是买票或最终选择。

本 change 对应七项拆分中的第 3 项，受影响场景为 S08.2–3／故事场景 14–15 第一张便签。前置：`1109-kx-ch3-foundation`、`1109-kx-ch3-blue-house-investigation`。

依据：[Game Design §5／§6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5／新版 H5／H6](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[Story 场景 12–18](../../../../docs/the-undelivered/zh.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。

冲突处理：DevPlan K5 和 04c 仍有场景购票／返回邮局出口、不用选择按钮等旧描述；以用户 2026-11-08 已确认并写入 Game Design／Story 的“任选信息源 → 连续双便签 → 两按钮选择；B 直接回家、次日邮局”方案为准。旧 H5 change 的共同可玩 S10 不属于本批正式路线；本次不改写该历史 change 或引用文档。

补充场景与素材约定：时间表改用 `SeashoreEnvironment/TimeSign`，原 TimeBoard 退出查询注册；共用便签纸面使用 `Assets/SeashoreArt/Texture/Original Note.PNG`，供后续第二张便签与最终比较复用。

## Capabilities

### New Capabilities

- `ch3-ferry-cost-note`：渡轮信息查询与乘船成本便签。

### Modified Capabilities

无；既有模块的复用不改变其原场景玩家合同。

## Impact

Assets/Scenes/Ch3_Dev.unity 中现有 SeashoreEnvironment/TimeSign／NPC_TicketMan 及各自 Collider、提示锚点与对话朝向绑定；拟新增 Chapter3 便签数据／呈现与渡轮查询控制；复用 ObjectInspectionPresenter、WorldInteractionQuery、DialogueSequencePlayer、SubtitlePresenter、LocalizationManager；uGUI／TMP 便签视图；JSON 文本资源。

Unity 已核对为 6000.3.23f1；沿用现有 Package 与渲染管线。本次仅提出规划，不修改 Scene、Prefab、脚本、引用文档或构建配置。正式资源不足时明确占位；不将 Unity 编译、自动化测试或 Player 构建列为本 change 的默认验收。
