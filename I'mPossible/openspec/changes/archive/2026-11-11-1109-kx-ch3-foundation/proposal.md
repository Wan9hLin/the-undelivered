## Why

Ch3_Dev 已有码头与玩家站位，但 Ch2 的镜头、提示和菜单仍包含场景名与 Q1／Q2 耦合。需要先建立可独立探索和重开的 Ch3 基础，供后续剧情绑定。

## What Changes

- 保留现有码头、Player 初始位置与已有蓝屋／住户；将现有 `SeashoreEnvironment/TimeSign`、`NPC_TicketMan`（用户称 `NPC_ticketMan`）及各自 Collider 纳入场景引用清单，保留用户摆放与碰撞体配置。
- 复用移动、冲刺、脚步、准星、镜头反馈、交互提示、暂停与重开，适配必要的 Ch2 耦合。
- 提供 Ch3 单次有效交互、阻断输入和本章会话重置的基础接口；正式跨章进入不在本 change 实现。

本 change 对应七项拆分中的第 1 项，受影响场景为 S08 场景基础。前置：无；可独立开始。

依据：[Game Design §5／§6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5／新版 H5／H6](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[Story 场景 12–18](../../../../docs/the-undelivered/zh.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。

冲突处理：DevPlan K5 和 04c 仍有场景购票／返回邮局出口、不用选择按钮等旧描述；以用户 2026-11-08 已确认并写入 Game Design／Story 的“任选信息源 → 连续双便签 → 两按钮选择；B 直接回家、次日邮局”方案为准。旧 H5 change 的共同可玩 S10 不属于本批正式路线；本次不改写该历史 change 或引用文档。

## Capabilities

### New Capabilities

- `ch3-gameplay-foundation`：Ch3 场景基础与共用模块接入。

### Modified Capabilities

无；既有模块的复用不改变其原场景玩家合同。

## Impact

Assets/Scenes/Ch3_Dev.unity；拟新增 Assets/Scripts/Chapter3/ 下的场景绑定与流程入口；按需最小调整 CompactDistrictTestPlayer、DistrictPlayerViewMotion、DistrictInteractionReticle、CompactDistrictDemoController、WorldInteractionTagView；复用 Shared/Interaction 与 Shared/State。

Unity 已核对为 6000.3.23f1；沿用现有 Package 与渲染管线。本次仅提出规划，不修改 Scene、Prefab、脚本、引用文档或构建配置。正式资源不足时明确占位；不将 Unity 编译、自动化测试或 Player 构建列为本 change 的默认验收。
