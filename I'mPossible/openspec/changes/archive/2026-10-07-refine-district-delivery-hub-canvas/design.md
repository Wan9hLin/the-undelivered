## Context

动机和文档依据见 `proposal.md`。当前 `DistrictDeliveryHub.Configure` 创建 Canvas、底板、三行 TMP 文本；`Q1DeliveryController.BuildRuntime` 在会随控制者销毁的 `runtimeRoot` 上动态添加 Hub。现有 `DistrictDeliverySession.Status` 已提供 Pending／Delivered／AwaitingReturn／NotDelivered 四种状态，Hub 订阅会话状态、RunReset 和语言变更。

Hub 是 Screen Space Overlay，参考分辨率 1280×720、排序 25；Q1 字幕／完成文字排序 45，Q2／Q3 排序 50，检查控件排序 65。`MemoryCaptureService` 使用 URP 世界相机独立渲染，不包含 Screen Space Overlay。沿用已核对的 Unity 6000.3.23f1、uGUI 2.0.0 与项目现有 TMP／本地化。

此迁移涉及场景制作、Q1 初始化与 Hub 生命周期，因此保留 design 说明绑定和隐藏恢复决策。符合 DevPlan 的常驻三信 Hub 例外及自由排序修订；Q2 留／走、Q3 拒收和回包语义沿用主规格，文档中的旧顺序冲突见 proposal。

## Goals / Non-Goals

**Goals:**
- 让 UI 层级、外观与布局成为场景中可保存的制作结果；仅内容和显示状态由脚本更新。
- 保留现有 QID、数字键检查和会话契约，同时清楚展示三封信的视觉身份。
- 避免持久场景 Hub 随临时玩法对象销毁或因隐藏而失去恢复能力。

**Non-Goals:**
- 不迁移其他屏幕 UI、不改信件检查内容／三维代理，不改导航标记、世界资源或门口玩法。
- 不增加点击卡片、打开鼠标的交互模式、任务日志、完成计数、精确路线或奖励反馈。
- 不扩展共用状态／截图／本地化框架，不要求制作正式美术或新增 Package。

## Decisions

### 1. 将单个 Hub Canvas 直接保存到目标场景

采用独立 `DistrictDeliveryHubCanvas`，放在场景的持久 UI 层级，不能成为 `Q1 Runtime` 的子物体。制作者通过 Unity Editor 制作并保存层级；apply 时遵循场景操作工具规则，不通过手写 YAML 生成场景。最终结果进入 Edit 模式即可看到且可调整；不交付要求每次 Play 运行的 UI 生成器。

建议层级：

```text
DistrictDeliveryHubCanvas  [Canvas, CanvasScaler, DistrictDeliveryHub]
└── HubContent            [CanvasGroup, Image, VerticalLayoutGroup]
    ├── Q1Card            [LayoutElement]
    │   ├── EnvelopePreview [RawImage]
    │   ├── KeyHint         [TMP：1 查看]
    │   ├── LetterLabel     [TMP]
    │   └── StatusLabel     [TMP]
    ├── Q2Card            [同构，2 查看]
    └── Q3Card            [同构，3 查看]
```

Canvas 沿用 Screen Space Overlay、排序 25；CanvasScaler 用 Scale With Screen Size，1280×720，宽高匹配 0.5。HubContent 左上角锚点和 pivot 均为 (0,1)。布局初始建议：距左／上 20 个参考像素，宽 370，高约 294；三张卡片高约 86，间距 8，内边距 10，信封缩略图约 78×44，名称字号 18、状态和键提示 16。名称／状态允许换行，用 LayoutElement 和明确的文本区域保留最长英文状态空间，不强制缩到难读。具体数值可在 Editor 调整，不形成运行时硬编码覆盖。

深色半透明底板配纸色信封、浅色文字；状态使用文字表达，颜色仅辅助，Q3 不使用表示「送达」的成功图章。非交互 Graphic 的 raycastTarget 全部关闭，CanvasGroup 不阻挡射线；Hub 不新增 EventSystem 或鼠标输入占用。原查看控件继续使用现有 EventSystem。

替代方案：动态 Instantiate Prefab 可以复用，但这里仅一个场景且要求 Play 前可编辑，直接保存场景实例更明确。额外 Hub Prefab 暂不需要；后续若复用，可在独立变更中提取。

### 2. 占位图直接引用现有信封纹理

已检查 L1.PNG：包含上下排列的信封正反面和边缘空白，导入类型为普通 Texture，不能当作已切好的 Sprite。每个 EnvelopePreview 使用序列化 RawImage.texture 与 uvRect，裁取正面并按裁取区比例显示。三张卡片优先从 L1／L2／L3.PNG 中选择；apply 时分别核对图像方向、区域和是否有误导性盖章，再保存 UV；必要时三张复用同一合适正面，占位身份仍由 QID 文本和键提示区分。

纹理只提供纸色／邮票等占位外观，正式信件名称和任务结果由独立本地化文本承载；不把办公室原地址或退回注释当街区线索。避免显示完整正反面图集、拉伸或上下颠倒。既有 PostOffice 素材和 `.meta` 不需改变，Hub 日后可在 Inspector 直接更换纹理。

替代方案：改共享纹理的 Sprite 导入设置会扩大 PostOffice 资源影响；实时渲染三维 Envelope Prefab 需要额外 Camera／RenderTexture。当前 RawImage 裁取满足占位和 Canvas 制作要求，资源影响最小。

### 3. Hub 通过序列化引用绑定，无生成后备路径

`DistrictDeliveryHub` 改为绑定 HubContent 和三组带明确 QID 的名称、状态、键提示 TMP 引用；保持固定 Q1／Q2／Q3 映射和当前本地化 key。`Q1DeliveryController` 新增场景 Hub 引用，BuildRuntime 调用已有场景组件的绑定／配置入口，删除 `AddComponent<DistrictDeliveryHub>().Configure(this)`。

初始化在引用校验成功后立即刷新，不依赖第一个完成事件。重复 Configure 不重复订阅；重开、恢复和语言切换读当前会话，无独立完成数组或第二份库存。缺引用给出指明组件／字段的开发诊断并隐藏受影响 Hub，不生成替代界面，也不让 Hub 异常中止世界交互初始化。

其他 `DistrictDeliveryUI` 调用保持不动。`Q1DeliveryController` 已有其他变更的本地修改，apply 前重新读取并确认状态，仅改变 Hub 接入相关位置。

替代方案：按名字搜索场景卡片容易把错误对象当作绑定，运行时创建备用 UI 又破坏本次制作契约；显式引用使缺失情况可检查。

### 4. 独立处理显示和生命周期

Hub 行为组件保持启用，仅控制子级 HubContent 的 CanvasGroup 显示／交互属性，避免对行为组件所在 GameObject 使用 SetActive(false) 后无法执行恢复检查。显示条件仍为包装备、所属 Q1 控制者启用、无打开的物件检查、无播放的剧情 sequence，沿用现有状态观察机制即可，不为此重写全局事件系统。

OnDisable 取消事件订阅并隐藏内容；OnEnable 在读取状态后重新判断可见性，绑定稍后到达也可刷新。Q1 禁用时隐藏，重新启用时继续使用同一组件／卡片；runtimeRoot 的销毁不能销毁、移动或清除 Hub 场景引用。重开清旧文字并读新会话，正常刷新不更改制作者布局。

状态映射：

| 会话状态 | 现有 key | 展示含义 |
| --- | --- | --- |
| Pending | district.status.pending | 待处理 |
| Delivered | district.status.delivered | 已交付 |
| AwaitingReturn | district.status.return | 信待收回 |
| NotDelivered | district.status.not_delivered | 已处理·未送达 |

Q3 的 AwaitingReturn 转 NotDelivered 只能来自现有亲手回包流程，Hub 不写任务标志。Q1／Q2 完成后卡片可降低强调程度但仍保留身份、状态与查看提示。

替代方案：隐藏整个 Canvas GameObject 会连同观察可见性的 Hub 组件停用，因此只隐藏内容。继续把组件放在 runtimeRoot 则无法满足持久制作结果的生命周期。

### 5. 保持截图排除和查看边界

采用 Overlay 保持现有世界相机截图排除机制，手动查看 CAP_Q1_MAILBOX／CAP_Q1_DOOR 确认迁移后仍无 Hub；不修改 `MemoryCaptureService`。后续视频与检查隐藏通过既有可见性条件处理。三封卡片仅提示数字键，仍由 `DistrictDeliveryInspectionController` 检查 CanOpen、控制租约、剧情占用和回包门槛。

替代方案：改为 World Space 或 Camera Canvas 可能影响截图、遮挡和深度，当前没有此需求。

## Risks / Trade-offs

- [场景与脚本引用须同时迁移] → 对照三组 QID、引用校验和初始化顺序逐项检查，验证不会同时出现旧 Hub；单独审阅 Q1 接入差异。
- [隐藏逻辑使组件自身停用] → 行为组件留在 Canvas 根，显隐仅操作子级 CanvasGroup；验证检查关闭、控制者重新启用能恢复。
- [纹理裁取不正确或占位文字误导] → apply 时检查实际图像与 UV，卡片名称独立叠层，信件检查仍读原街区数据。
- [最长英文或小画幅溢出] → 固定可调整的卡片最小高度、文字换行与三个目标画幅手动核对，不依赖无限 AutoSize。
- [目前未核对 Q2／Q3 的场景可运行绑定] → 本次不补建 NPC／门／模型；如验收前置缺失，记录未验证状态并提供现有会话状态下的 UI 复核步骤，不能宣称整段玩法已通过。
- [共用场景和 Q1 正被其他变更编辑] → apply 前检查 Perforce checkout 与当前内容，保留其他变更，缺 checkout 时只暂停相应文件写入。

## Migration Plan

1. 复核目标场景、Q1 生命周期、现有引用和素材；列出需要修改且已 checkout 的文件。
2. 在目标场景制作独立 Canvas 和三张占位卡片，保存外观、布局及引用。
3. 把 Hub 改为状态呈现组件，再替换 Q1 的动态 Hub 创建入口；清理仅属于旧 Hub 的生成逻辑。
4. 审阅差异，提供 tasks.md 中的 Editor 手动步骤；视觉与玩法结果由 Kx 运行并记录，代理不主动编译／自动测试／构建。
5. 若需撤回，恢复本 change 的 Q1 绑定入口、Hub 组件修改并移除新增场景 Hub 层级；与用户其他修改逐项合并，不自动 revert 整个文件或工作区。

## Open Questions

- 正式字体、配色和专用 Q1–Q3 信封美术尚未定；此次使用可替换的现有素材及当前字体，不阻塞占位 Hub。
