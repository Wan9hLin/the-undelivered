## Why

Ch2、Ch3 的交互 tag 共用 World Space Canvas，虽然始终朝向相机，仍可能被目标模型或前景几何局部遮住，导致玩家已满足交互条件却看不清操作。将世界锚点与提示的绘制空间分开，可以保留物体旁提示的空间联系，并稳定呈现 E 键和动作文字。

## What Changes

- 保留每个目标显式绑定的 `promptAnchor`，将其投影到 Screen Space Overlay Canvas；提示不再参与场景模型深度遮挡。
- 两章共用同一显示组件和 prefab，保留独立 E 键帽、现有动作本地化与美术样式，提供 UI 尺寸和屏幕偏移配置；字号与尺寸不随世界距离缩小。
- Ch2／Ch3 统一按相机到绑定 Collider 最近点的距离，选择范围内无遮挡的最近合格目标；等距按固定绑定顺序。不要求准星命中或中心角度，Ch3 移除 Center Angle Degrees，旧 Range Anchor 不再参与距离判定。保留各目标配置的最大距离、任务前置和控制占用判定，提示锚点只控制显示。
- 锚点在镜头背后或视口外时隐藏提示；不吸附到屏幕边缘，不新增箭头。屏幕内提示尽量完整落在安全区域；无法完整容纳时隐藏。无实际可见 tag 时 E 不启动交互，候选不会因 UI 隐藏而自动改选另一个对象。
- 保留阅读、对白、便签、暂停、视频、重开和离场清理；Overlay 提示仍纳入 Q1 无 UI 记忆截图的隐藏范围。

## Capabilities

### New Capabilities

- `world-anchored-interaction-tags`: Ch2／Ch3 共用的世界锚点投影、屏幕层显示、可见性与输入一致性、UI 层级和生命周期合同。

### Modified Capabilities

- `street-world-interaction-tags`: 将世界空间绘制要求改为世界锚点驱动的屏幕提示，并明确最近目标在视口外时不显示、不触发 E，其余业务选取规则保持。

## Impact

- 实施预计涉及 `Assets/Scripts/CompactDistrict/WorldInteractionTagView.cs`、`StreetWorldInteractionTags.cs`、`Assets/Scripts/Chapter3/Chapter3InteractionSelector.cs`、`Assets/Prefabs/UI_WorldInteractionTag.prefab`；必要时适配 `Assets/Editor/Chapter3/Chapter3FoundationSetup.cs` 的配置校验。保留组件身份和 prefab 引用，避免现有场景丢失绑定。
- 检查 `Assets/Scenes/Ch2_Dev.unity`、`Ch3_Dev.unity` 的现有 UI 层级和锚点；只在确需保存引用／配置时修改，保留模型、Player、NPC 与 Collider 摆放。核对 `Q1DeliveryController.CaptureHiddenRoots()` 与 tag 根对象的截图隐藏关系。
- 已确认 Unity 6000.3.23f1。复用现有 uGUI／TMP／本地化，不增加 Package、字体、美术素材、构建配置或剧情内容。本轮仅生成规划产物。
- 依据项目根的 `../docs` 下文档：`ImPossible_TheUndelivered_GameDesign_ZH.md` §4 Q1／Q2、§5 S08.1–S08.5、§7 共用规则；`ImPossible_TheUndelivered_DevPlan_Simple.md` §2、§3 K2／K3／K5、§4。Q1／Q2 对应 `undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 Q1、Q2 章节，Ch3 对应 `04c_scenes_ch3_epilogue.zh-CN.md` §1、§2 的 S08。
- 文档一致性：本变更与上述主设计、开发计划的交互和截图合同一致。补充文档 04b 的 S07 仍有旧时刻表／检查出口，04c §2 仍有世界出口选择、无按钮面板的旧建议，与主设计的 V08 直接切章、双便签按钮选择不同；本次按主设计保留现行流程，仅优化探索提示，既不实施旧建议也不修改来源文档。
- 与进行中的 `1109-kx-ch3-foundation`、蓝屋调查和渡轮信息 change 共享显示组件／场景；本变更在现有绑定上适配，不补认这些 change 的剩余任务或验收结果。主规格中旧的 World Space 绘制合同由本 change 的 delta 明确替换。
- 假设：首版沿用现有白色键帽和动作样式，不增加引导线、动态避让、目标轮廓或固定准星提示；尺寸／偏移为 Inspector 可调参数，最终视觉效果由用户在 Editor 验收。
