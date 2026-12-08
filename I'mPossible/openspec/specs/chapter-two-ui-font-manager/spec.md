# chapter-two-ui-font-manager Specification

## Purpose

为第二章街区提供场景级 UI 字体试用工具，使制作者在 Inspector 指定字体并主动点击按钮后，统一替换现有文字，同时保留隐藏界面、制作数据和可撤销的编辑流程，减少逐个寻找及修改文字造成的遗漏。

## Requirements

### Requirement: Inspector 提供字体配置与显式执行入口

系统 SHALL 提供可挂载在 ch2 场景对象上的字体管理组件，Inspector SHALL 展示 TMP 字体资源字段及明确的批量替换按钮。仅指定字体、重新选择对象、启用组件或进入 Play SHALL NOT 自动替换文字。未指定字体时 SHALL 不修改任何文字，并提供可见提示。

#### Scenario: 指定字体后手动执行
- **WHEN** 制作者给字体字段指定有效资源并点击替换按钮
- **THEN** 工具执行一次场景 UI 字体替换并反馈实际修改数量

#### Scenario: 只配置或字体为空
- **WHEN** 制作者只赋值但未点击，或在未指定字体的情况下尝试执行
- **THEN** 场景文字字体保持原样，空字体时 Inspector 清楚说明需要先指定字体

### Requirement: 遍历所在场景的全部现有 TMP UI 文字

系统 SHALL 替换管理组件所在场景内所有现有 TMP UI 文字，包括非激活 GameObject、禁用文字组件及 Prefab 实例的后代，不限于管理器自身子层级。系统 SHALL NOT 修改其他已加载场景、Prefab 资源、Prefab Mode 内容、世界空间非 UI 文字、旧版 UI Text、贴图文字或视频文字。管理器不在正常已加载场景中时 SHALL 拒绝执行并提示原因。

#### Scenario: 隐藏菜单与其他分支
- **WHEN** 同场景的 Hub、非激活暂停菜单和其他根对象下的字幕同时存在，制作者执行替换
- **THEN** 上述 UI 文字均使用指定字体，原激活状态和组件启用状态不变

#### Scenario: 多场景和资源隔离
- **WHEN** 管理器所在场景与另一个场景同时加载，且场景 UI 引用 Prefab 资源
- **THEN** 只修改管理器所在场景的 UI 实例，另一场景、原 Prefab 资源及非目标文字保持不变

### Requirement: 保留文字内容与排版配置

系统 SHALL 只改变目标字体及使该字体正确渲染所需的材质绑定，SHALL 保留文字内容、字号、颜色、字形样式、对齐、自动字号配置、RectTransform、层级和交互配置。已经使用指定字体的对象 SHALL 不重复修改；没有待修改对象时 SHALL 反馈零修改且不制造额外场景变更。

#### Scenario: 更换字体后保留制作设置
- **WHEN** 制作者替换已设置字号、颜色、自动字号及位置的 UI 文字
- **THEN** 字体更新并正确引用新字体材质，其他制作属性不被重设；字体度量引起的自然换行变化不视为属性被重设

#### Scenario: 重复点击
- **WHEN** 所有目标已使用指定字体后再次点击按钮
- **THEN** 工具反馈实际修改数为零，不产生多余的场景编辑或重复字体资源

### Requirement: 编辑模式变更可撤销并可保存

系统 SHALL 在编辑模式把一次批量替换作为一个可撤销操作，保留 Prefab 实例的字体属性 override 并把已修改场景标为待保存。只有保存场景后变更才持久化，工具 SHALL NOT 自动保存。工具 SHALL NOT 执行 Perforce／P4V 操作、查询工作区状态或启动版本管理进程，字体替换 SHALL 不依赖版本管理连接配置或 checkout 检查。

#### Scenario: 保存与撤销
- **WHEN** 制作者在可编辑场景执行替换并 Undo／Redo，随后保存并重开场景
- **THEN** 一次 Undo／Redo 对整批字体生效；重开后恢复最终保存的字体，Prefab 源资源保持原样

#### Scenario: 没有版本管理连接配置
- **WHEN** 使用者在正常已加载场景中指定有效字体并点击替换，Unity 进程没有可用的 Perforce 连接配置
- **THEN** 字体替换照常执行，工具不调用版本管理程序，也不显示版本管理状态或连接错误

### Requirement: Play 模式操作仅影响当前实例

系统 SHALL 允许在 Unity Editor 的 Play 模式手动替换管理器所在场景中此刻已存在的目标 UI。该操作 SHALL NOT 写入 Scene 或 Prefab 资源，退出 Play 后恢复编辑模式保存状态。点击后才动态创建的文字 SHALL 保留自身创建规则，只有再次点击按钮才参与替换；工具 SHALL NOT 增加持续扫描、全局默认字体替换或任务状态变更。

#### Scenario: 运行时文字与再次执行
- **WHEN** Play 中先生成一组 UI 并点击替换，随后又生成新的提示，再次点击
- **THEN** 首次只替换已存在的文字；第二次包含新增提示；原文字内容、任务状态、输入和暂停状态保持不变

#### Scenario: 离开 Play
- **WHEN** 制作者在 Play 中完成字体试用后停止游戏
- **THEN** Play 中的替换未写回 Scene、Prefab 或全局 TMP 默认设置，编辑模式字体保持原保存状态
