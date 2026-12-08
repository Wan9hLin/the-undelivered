# Street 世界空间交互 tag

2026-11-06，change：`1105-kx-street-world-interaction-tags`。目标场景为 `Assets/Scenes/CompactDistrict_dev.unity`，由用户明确选择；本轮不对 Ch2_Dev 挂载新组件。

## 当前交付

世界空间 prefab 为 `Assets/Prefabs/UI_WorldInteractionTag.prefab`。E 键帽与动作文字分开，英文为 knock／talk／inspect，中文为敲门／交谈／查看。每个目标的视觉锚点可显式 Assign，显示实例持续面向玩家相机。

场景中 `StreetWorldInteractionTags` 对象挂载唯一协调器。它在保留原任务资格、各 controller 的交互距离和实体遮挡限制后，选择距离最近的一个目标；无需中心视线命中，按 E 操作当前 tag 的同一目标。距离使用相机到既有 Collider 最近点，移动 tag 点位不改变交互范围；两个 controller 当前范围均为 3 m，仍在原 Inspector 字段调整。等距时按 Targets 数组固定顺序选择。

仅靠近不触发动作。剧情或 UI 占用时隐藏并撤销选择；目标失效不使用旧选择启动另一项。当前场景 Q1／Q2 通过序列化引用交给协调器处理 E；未配置协调器的其他原型场景仍保留原提示／视线入口，避免共享脚本改变未授权场景的可操作性。

## 自行 Assign 和摆放

1. 打开 CompactDistrict_dev，选中层级中的 `StreetWorldInteractionTags`。
2. 展开组件的 `Targets`。每项 `Target` 是业务目标，`Prompt Anchor` 是显示位置。
3. 移动 `StreetWorldInteractionTags/PromptAnchors` 下对应空物件，或把自己创建的、同场景内激活的 Transform 拖到 `Prompt Anchor` 字段。
4. 保存场景。运行时只移动／转动显示实例，不改锚点、门、Collider 或相机。
5. 缺失锚点时 Console 会指出目标，系统跳过该项，不自动猜门边位置。

| Target | 现有交互对象 | Prompt Anchor |
| --- | --- | --- |
| Laundry | Door_Laundry_Right | LaundryPromptAnchor |
| Convenience | Door_MapleMart_Right | ConveniencePromptAnchor |
| Mailbox | MailBox | MailboxPromptAnchor |
| Apartment | Door_House_Left | ApartmentPromptAnchor |
| RoseRecipient | Q2 指定 NPC Interaction Collider | RoseRecipientPromptAnchor |

五个锚点已提供初始位置，最终视觉点位可自行调整。Q1 的 Theatre 候选代码保留，但本场景原 Theatre Sign Collider 为空，因此没有补建告示牌或对应锚点；日后明确绑定告示牌后，可增加 Theatre 项并 Assign 视觉锚点。

## 编辑图标和样式

在 Prefab Mode 打开 UI_WorldInteractionTag：

- 根对象 RectTransform 的 Scale 控制世界大小，当前为 0.003；Canvas 保持 World Space。
- `Keycap` 是白色边框，`Keycap/Inset` 是深色底，`Keycap/KeyLabel` 是 E。
- `ActionLabel` 控制动作字体、字号和颜色，默认 32；左侧 offset 为 53，可调图文间距。
- 所有图形关闭 Raycast Target；没有 GraphicRaycaster 或 Button，tag 不接收点击。
- `WorldInteractionTagView` 引用 Canvas、E 文本及动作文本。保留这些引用与节点，运行时会更新动作文字和朝向。

默认样式的静态预览在项目本地 `Library/CodexStreetTags_20261106/TagPrefabPreview.png`。这是隔离预览场景渲染的 prefab 图片，不是 Play 验收截图。

## 用户手动验收

在 Unity 6000.3.23f1 中进入 Play，按原流程结束导览／入口界面，或使用已有开发设置进入自由探索。不要通过这份说明改写任务标志来冒充正常资格。

1. **靠近、偏转视线、按 E。** 在有效范围内靠近洗衣店门，白点偏向门旁仍应显示 tag；按 E 只启动原洗衣店流程，不按 E 则只显示。
2. **唯一最近目标。** 用现有 Inspector 距离形成两个目标的重叠范围，移动玩家使最近者变化，始终最多一个 tag。E 对应此目标，不会同时触发 Q1／Q2；验完恢复原范围。等距按 Targets 顺序保持稳定。
3. **范围／遮挡／资格。** 走出 3 m 后提示撤下；隔实体墙不显示后方目标。洗衣店问路前便利店不可提示，两段问路前信箱不可提示，已完成任务不重复启动。公寓门沿用现行可尝试条件，不在本轮调整任务时点。
4. **锚点与朝向。** 修改 Prompt Anchor 位置，tag 应跟随新位置，原 Collider／范围不变；侧移、绕行、抬头时正面可读、无反字／倒置。视口外不吸附屏幕边缘。移除某个锚点，只该项失效，恢复 Assign 后可再选。
5. **占用／恢复。** 显示 tag 时按 Tab 暂停、1／2 读信、进入检查或对白，tag 应隐藏且 E 不开启新世界交互；结束后按真实状态恢复。释放光标、Restart、禁用再启用和目标停用均无残留或重复实例。
6. **语言／窗口／点击。** 切换 EN／ZH，并在 1280×720、1920×1080、宽屏和明暗环境检查文字完整；E 不重复，旧固定位置 E 文案不出现，检查关闭说明、中心白点和原 Next／鼠标操作保持。场景字体工具仍只按其显式按钮规则工作。
7. **业务回归。** 按正常路线完成 Q1 问路、信箱和门口流程，及 Q2 完成／异常中断重试；验证 Q1→Q2／Q2→Q1 两种顺序。Q1-only Demo 不开放 Q2，已交付结果和道具归属保持。
8. **截图。** 按原流程保存、预览 CAP_Q1_MAILBOX／CAP_Q1_DOOR，图中不得有 tag；截图失败或流程取消后不会复活旧目标，不重复提交任务。

## 已验证与未验证

已完成：获用户授权的一次脚本导入／编译，新类型已加载，Editor 当前编译错误为 0；prefab 层级／World Space／引用与非拦截图形核对；五个锚点和唯一协调器保存后，通过隔离重新加载的场景确认引用；15,507 个原 Transform 的局部位置、旋转、缩放和父级与配置前相同；中英文新增 JSON 键解析正确；OpenSpec 严格校验通过。静态核对截图调用均传入 tag 根。生成了默认英文 prefab 的 Edit Mode 静态预览。

实施交付时代理未执行 Play 模式验收，也未运行自动化测试或 Player 构建。2026-11-06，用户在本次对话明确确认“测试成功”，并要求先同步主规格再归档本 change；据此关闭其余 9 项用户验收任务，任务进度为 13/13。运行验收来源为用户确认，未另行取得逐项日志或截图，不声称代理重跑了上述测试。

本次归档记录保留在 `openspec/changes/archive/2026-11-06-1105-kx-street-world-interaction-tags/`。主规格同步包含新建 street-world-interaction-tags，以及更新 chapter-two-first-person-feedback、q1-delivery、rose-badge-delivery；实施范围与已批准方案一致，可选 Theatre 仍按原空绑定保留。归档阶段不修改 Unity 脚本、prefab 或场景，不重新运行编译、测试或构建。

## 本轮文件清单

新增：

- `Assets/Scripts/CompactDistrict/StreetWorldInteractionTags.cs` 及 `.meta`
- `Assets/Scripts/CompactDistrict/WorldInteractionTagView.cs` 及 `.meta`
- `Assets/Prefabs/UI_WorldInteractionTag.prefab` 及 `.meta`
- `Docs/StreetWorldInteractionTags.md`

修改：

- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`
- `Assets/Scripts/CompactDistrict/Q2DeliveryController.cs`
- `Assets/Scenes/CompactDistrict_dev.unity`
- `Assets/Resources/Localization/en.json`
- `Assets/Resources/Localization/zh.json`
- `openspec/changes/archive/2026-11-06-1105-kx-street-world-interaction-tags/tasks.md`（随 change 归档）

以上是在已有本地修改上做的本轮增量，原有其他修改未撤销。文件待用户审核并提交。

