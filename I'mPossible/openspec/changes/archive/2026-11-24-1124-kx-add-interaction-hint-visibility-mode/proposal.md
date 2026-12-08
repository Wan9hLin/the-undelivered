## Why

Ch2／Ch3 的 Interaction Hint 先按距离选择目标，再判断提示锚点能否显示。靠得最近的碰撞体即使在镜头外也可以占据选择，让画面内的其他可交互对象没有提示。

## What Changes

- **默认使用视野模式。** 目标绑定的交互 Collider 必须进入当前玩家相机的画面、在原交互距离内，并通过现有遮挡与任务资格检查，才参与提示选择。镜头内偏离准星的目标也可参与。
- 制作人员可在 Unity Inspector 切换到距离模式。距离模式沿用原有候选选择、距离排序和提示锚点投影行为。
- 两种模式沿用唯一提示和 E 键复核。提示出现后，玩家仍需主动按 E 发起原交互。

## Capabilities

### New Capabilities

### Modified Capabilities

- `world-anchored-interaction-tags`：定义 Ch2／Ch3 共用的默认视野模式、Inspector 配置和两种模式的候选选择规则。
- `street-world-interaction-tags`：更新 Ch2 Q1／Q2 的最近候选规则，覆盖离屏目标与画面内目标同时在范围内的情况。

## Impact

- 影响 Ch2 的 `StreetWorldInteractionTags`、Ch3 的 `Chapter3InteractionSelector` 和两处选择器使用的视野判断。现有场景实例与新建组件均采用视野默认值，复用现有 Collider 绑定、提示锚点和 UI prefab。
- 复用 Q1 问路、坏信箱与公共入口，Q2 Madeleine，以及 S08 蓝屋与渡轮信息的现有交互入口。现有任务前置、对话进行中的取消条件、截图和章节交接继续按各自流程处理。
- 项目依据为游戏设计文档的 Q1、Q2 与 S08 章节，开发计划的 K2、K3 与 K5，以及场景规范中的 Q1／Q2 与 S08 分段。此次模式调整与这些文档的任务顺序和主动交互规则一致。S08 场景规范的历史结局入口与游戏设计文档的双便签按钮有差异，本 change 以游戏设计文档与现有实现为准，范围止于自由探索提示。
  - [游戏设计文档](../../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)
  - [开发计划](../../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)
  - [Ch2 场景规范 Q1／Q2](../../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)
  - [Ch3 场景规范 S08](../../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)
- 在 Unity `6000.3.23f1` Editor 中手动验收两章的默认模式和距离模式。沿用项目的 Package、构建配置和现有游戏资源。
