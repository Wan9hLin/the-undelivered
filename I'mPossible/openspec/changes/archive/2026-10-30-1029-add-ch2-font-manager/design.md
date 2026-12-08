## Context

动机及文档依据见 `proposal.md`。已核对项目 Editor 为 Unity `6000.3.23f1`。ch2 现有界面主要为 `TextMeshProUGUI`；`DistrictDeliveryUI.Text`、Q1／Q2 及旧检查控制者会在运行时创建文字并指定默认字体。管理器因此以点击时的场景快照为目标，不改变创建管线。

现有 `Assets/Editor/CompactDistrict/DeliveryControllerStandingPointEditor.cs` 使用 UI Toolkit 自定义 Inspector，可作为按钮呈现模式的参考。字体工具仅复用 Inspector 模式，不接入该编辑器中的版本管理检查，也不重构这一现有编辑器。

## Goals / Non-Goals

**Goals:**
- 单个场景组件保存目标字体引用；Inspector 明确显示执行范围、模式及实际修改数量。
- 在一次显式操作中覆盖场景所有分支的现有 UI，支持隐藏 UI、Undo 和场景保存。
- 限定正常已加载场景，所有 Editor API 留在 Editor 脚本内。

**Non-Goals:**
- 不维护运行时全局字体服务、不订阅对象创建、不在 Update 或 OnEnable 中扫描。
- 不同步旧版 UI Text 字体，不覆盖非 UI 的世界文字、材质便条和视频内文字。
- 不导入字体、不自动生成 TMP Font Asset、不改变本地化 fallback 或 TMP 全局设置。
- 不自动挂载或保存现有场景，不修改已有 UI 创建脚本。
- 不进行 Perforce／P4V 操作、工作区状态查询或版本管理进程调用。

## Decisions

### 1. 场景组件保存配置，Editor Inspector 执行替换

新增 `ImPossible.CompactDistrict.FontManager`，序列化一个 `TMP_FontAsset` 字段。新增 `Assets/Editor/CompactDistrict/FontManagerEditor.cs`，用已有 UI Toolkit 模式展示默认字段、说明、按钮及反馈。提交最新字段值后再读取目标字体，空值时禁用按钮并说明原因；执行函数仍做空值校验。

选择 Custom Inspector 保证按钮直接可见；单用 ContextMenu 无法提供常驻 Inspector 按钮。组件本身不引入 `UnityEditor` 依赖，避免把编辑器行为带入 Player。

### 2. 按组件所属 Scene 的根对象遍历

从 `manager.gameObject.scene` 取得正常已加载 Scene，逐个根对象用包含 inactive 的后代查询收集 `TextMeshProUGUI`，筛出字体不同的对象。检查组件处于正常场景而非持久化资源或 Prefab Stage；Play 下也保留场景隔离。管理器可以挂在任意根对象或子对象，扫描范围不随挂载层级缩小。

采用场景根遍历避免全局查找误改其他加载场景，也不要求制作者手动维护 Canvas 列表。目标类型直接对应当前 ch2 UI；不使用会连世界非 UI 文字一起选中的宽泛 TMP 基类查询。

### 3. 直接批量替换，保留撤销与手动保存

编辑模式在字体和场景校验通过、存在实际候选时直接替换。按用户最新要求删除版本管理检查、CLI 子进程、连接配置、超时及相关提示；按钮不检查 checkout 状态，也不自动保存。工作区文件管理由使用者自行处理，不嵌入字体工具。

对所有候选建立同一 Undo group 并记录对象，替换字体引用及对应默认字体材质绑定；不得直接修改字体共享材质资源。记录 Prefab 实例属性变更并标记场景 dirty，整个批次可一次 Undo／Redo。没有候选时只反馈零修改，不建立无用 Undo 或标脏。

替换字体需要使用新字体匹配的材质；保留文字颜色、布局、字号及样式属性，但不承诺继承旧字体专有的描边／阴影材质预设。替换结果可能自然改变换行，需按实际画幅手动检查。

### 4. Play 模式显式试用

同一按钮可在 Play 中处理当前实例，不执行持久化写入、不标记编辑场景保存、不录制资源 override。停止 Play 后不复制运行时结果回场景。退出／进入 Play 的过渡期间禁用按钮。

另一方案是同时改造所有动态 UI 创建入口或改全局 TMP 默认字体，但这超出本次“点击后遍历”的需求，也会影响其他章节，因此保留现有创建行为，并在 Inspector 说明后来生成的文字需再次点击。

### 5. 制作和剧情合同

遵循游戏设计 §4／§7、开发计划 K2／K3／K4／H6 及第二章场景规范的 S05–S07、Q1／Q2。替换不改变文本键、任务、演出、输入、截图显隐或材质便条；没有新增玩家 UI 或对白。主规格中残存的旧任务描述不影响本工具遍历当前实例。

## Risks / Trade-offs

- [字体缺少中文或重音字形] → 使用者选择覆盖所需字符的 TMP 资源，按 EN／ZH 与重音文字验收；工具不生成或补充字形。
- [新字体宽度和材质外观不同] → 保留排版属性，反馈材质使用新字体的默认绑定；手动检查截断、换行和背景对比度，Undo 可整批退回。
- [Play 时创建的 UI 不继承 Edit 中的替换] → Inspector 和交付说明明确快照范围，运行时创建后可再次点击；不声称实现全程字体主题服务。

## Migration Plan

1. 新增组件、Editor 脚本及必要 `.meta`，提供挂载与 TMP Font Asset 使用说明。
2. 使用者 checkout `CompactDistrict_dev.unity`，在场景对象挂载组件并指定字体；点击后检查结果，再手动保存。
3. 需要还原时使用同批 Undo，或重新指定原字体并点击。未保存时可由使用者决定放弃场景改动；工具不执行任何 Perforce revert。
4. 所有验收在 Unity Editor 手动完成；不自动编译、运行测试或构建 Player。
