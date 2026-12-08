## Why

ch2 的 Hub、字幕、交互提示和菜单分散在多个 UI 对象中，试用新的字体时逐个替换容易遗漏隐藏界面。需要一个挂在场景对象上的 Font Manager，让制作者指定字体后，通过 Inspector 按钮一次替换场景内现有 UI 文字的字体。

## What Changes

- 新增 ch2 Font Manager 组件，提供一个 `TMP_FontAsset` 字体字段和 Inspector 中的“替换场景 UI 字体”按钮。
- 每次点击遍历管理器所在场景的所有现有 `TextMeshProUGUI`，包括非激活对象、禁用组件和 Prefab 实例中的 UI，只替换字体引用及必要的字体材质绑定。
- 编辑模式支持一次 Undo、Prefab 实例 override 和场景保存；空字体或目标不在正常已加载场景时不修改对象，明确反馈原因及处理数量。
- 字体工具不包含 Perforce／P4V 操作或状态查询，不启动版本管理进程，按钮执行不依赖工作区连接配置。
- Play 模式允许手动替换当时已经生成的 UI；以后新建的文字需再次点击。仅指定字体、启用组件或运行游戏不会自动执行替换。

## Capabilities

### New Capabilities

- `chapter-two-ui-font-manager`: 场景组件、Inspector 手动批量替换、遍历范围、Undo／保存、诊断及编辑安全边界。

### Modified Capabilities

无。既有 Hub、字幕、暂停、信件查看和任务行为保持原有合同。

## Impact

- 预计新增 `Assets/Scripts/CompactDistrict/FontManager.cs` 和 `Assets/Editor/CompactDistrict/FontManagerEditor.cs`，以及必要的 `.meta`；Editor 逻辑与 Player 编译隔离。复用现有 TMP、uGUI 和自定义 Inspector 模式，不新增 Package。
- 项目版本已核对为 Unity `6000.3.23f1`。现有 `DistrictDeliveryUI.Text`、Q1／Q2 等脚本会在运行时创建文字并设置默认字体；本 change 不修改这些创建入口，不承诺运行后新文字自动继承字体。
- 主要使用入口为 `Assets/Scenes/CompactDistrict_dev.unity`。交付新组件及手动挂载说明，不要求实现阶段自动改写现有 Scene；使用者在已 checkout 的场景上挂载、指定字体、执行并保存。场景里的 Prefab 实例只产生 override，不修改原 Prefab 资源。
- 字体资源由使用者指定，不自动导入前述推荐字体或更改 TMP 全局默认字体。范围为当前 ch2 实际使用的 `TextMeshProUGUI`；旧版 `UnityEngine.UI.Text`、世界空间 `TextMeshPro`、信封材质文字与视频内文字不属于本工具目标。
- 参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §2、§4（S05–S07、Q1／Q2）及 §7；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1、§3 的 K2／K3／K4／H6；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 S05、S06、Q1、Q2、S07 章节。工具只改变现有 UI 的视觉字体，不增加 S05 的字幕或 HUD，不改两项任务、读信／材质便条、完成门槛及主线接缝，与现行设计和计划无冲突。
- 部分已同步主规格仍含历史三信措辞；本 change 不据此恢复旧任务，也不处理其他 change 的设计同步。字体选型尚未定案，本工具只提供可重复试用入口。
- 验证采用 Unity Editor 手动步骤，覆盖可见／隐藏 UI、保存重开、Undo、空字体、场景范围与 Play 临时对象。无需自动编译、自动化测试或 Player 构建；不修改游戏设计文档、开发计划或构建配置。
