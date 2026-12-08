## 1. 组件与 Inspector

- [x] 1.1 新增 `FontManager` 场景组件及必要 `.meta`，序列化目标 `TMP_FontAsset`；静态检查确认没有自动执行入口或 `UnityEditor` 依赖，交付路径与类名一致。
- [x] 1.2 新增 Editor 自定义 Inspector 及必要 `.meta`，显示字段、手动替换按钮、场景／模式说明和修改数量；代码检查确认应用最新字段值、空字体提示与 Play 过渡状态处理均已接入。

## 2. 场景遍历与批量编辑

- [x] 2.1 从组件所属正常 Scene 的所有根对象收集现有 `TextMeshProUGUI`，包含 inactive／disabled 和 Prefab 实例后代；静态检查确认其他场景、Prefab Stage／资源及非 UI 文字被排除，重复执行只处理字体不同的对象。
- [x] 2.2 按用户最新要求删除字体工具中的全部 Perforce／P4V 操作与状态检查；静态检查确认没有 CLI 子进程、连接配置、查询或相关拦截提示，字体和场景校验通过后直接替换，仍不自动保存。
- [x] 2.3 实现字体及匹配材质绑定替换、单批 Undo／Redo、实例 override 和场景 dirty；静态检查确认文字内容与排版属性未被重设，字体和共享材质资源未被修改，零修改不标脏。
- [x] 2.4 实现 Play 中对当前实例的手动替换并显示临时性说明；代码检查确认不持久化场景／Prefab，不改 TMP 默认字体或动态创建入口，也不增加自动扫描。

## 3. 交付与用户手动验收

- [x] 3.1 提供供用户审核的文件清单、挂载／赋值／按钮／保存说明与以下验收清单，并明确代理未运行 Unity 编译、自动化测试或 Player 构建；以交付说明齐全为完成依据。预计清单为两个新增 C# 脚本及对应 `.meta`；已有 Scene 若需用户挂载保存，单独列明其路径。
- [x] 3.2 由用户在 Unity Editor 手动验收基础替换及持久化：在已 checkout 的 `CompactDistrict_dev.unity` 挂载组件，分别选择 Hub、隐藏暂停菜单、禁用文字组件与其他根对象下的 UI；指定覆盖所需字符的 TMP 字体并点击，确认全部使用该字体且字号、颜色、位置、内容、显隐保持；确认一次 Undo／Redo 整批生效，保存重开仍保留最终字体。
- [x] 3.3 由用户手动验收空值、重复执行和隔离：未赋值时有提示且不能替换；已全部替换后重复点击反馈零修改；同时加载另一个场景并放置非 UI 世界文字，确认这些对象和 Prefab 源资源不变；在 Prefab Mode 中无法执行场景替换。确认按钮不依赖版本管理连接配置、不再显示版本管理连接或状态检查提示。
- [x] 3.4 由用户手动验收 Play 临时替换与可读性：运行街区，等待动态字幕／提示出现后点击替换，随后产生新文字并再次点击，确认各次均只更新已存在实例；按适用画幅 1280×720、1920×1080、1024×768 及 EN／ZH 检查换行、缺字与重音字符，任务／读信／暂停行为不变；停止 Play 后未写回运行时字体，记录验收结果与剩余限制。

## 4. 实施交付记录（2026-10-29）

已新增：
- `Assets/Scripts/CompactDistrict/FontManager.cs` 及 `.meta`：保存目标 TMP 字体，不自动执行替换。
- `Assets/Editor/CompactDistrict/FontManagerEditor.cs` 及 `.meta`：UI Toolkit Inspector、场景遍历、匹配材质、整批 Undo／Redo、Prefab 实例 override 及 Play 临时试用。按用户最新要求已删除所有版本管理操作和状态检查。

本轮更新本 `tasks.md`；未修改现有 Scene、Prefab、字体资源、其他脚本或 Package。后续按用户要求将组件改名为 `FontManager`，配套 Editor 改名为 `FontManagerEditor`，通过 `p4 move` 同步四个文件路径；保留两个 `.meta` 的 GUID。四个 Assets 文件现以新路径保留 pending add，本任务文件保留原 pending add，没有提交。

使用方法：
1. 用 Unity `6000.3.23f1` 打开工程，待新脚本由 Editor 正常导入后查看 Console。
2. 在已 checkout 的 `Assets/Scenes/CompactDistrict_dev.unity` 创建一个空对象，Add Component 搜索 `FontManager`（菜单 `ImPossible/Chapter Two/Font Manager`）。本轮没有自动挂载组件。
3. 在 `Target Font` 拖入已经生成的 TMP Font Asset（不是原始 `.ttf`），点击 `Replace Scene UI Fonts`。下方反馈显示扫描和实际修改数量。
4. Edit Mode 可用一次 Undo／Redo 恢复整批变更，确认后手动保存 Scene。Play Mode 只临时替换当时存在的文字，后续新建文字需再点击；停止 Play 不写回结果。

验证范围：已阅读项目 TMP 源码确认字体与共享材质绑定方式，静态复核了编辑器依赖隔离、场景遍历范围、空值／重复点击及 Undo 路径，并核对两个新脚本的 `.meta` GUID 没有与现有资源冲突。后续已静态确认字体组件及 Editor 不再含版本管理 CLI 调用、连接配置或 checkout 拦截。没有运行 Unity 编译、EditMode／PlayMode 自动化测试或 Player 构建；以上 3.2–3.4 的实际 Editor 验收仍未执行，不据此宣称字体实际渲染或交互回归已通过。

## 2026-10-30 用户验收确认

用户在当前对话明确确认本 change 已验收完毕，并要求勾选剩余任务后归档。依据该确认，将本文件剩余任务全部标记完成；以上较早实施记录中的待验收说明保留为历史记录，以本次确认作为最新验收状态。

本次仅更新验收记录及执行规格同步／归档，不代表代理重新运行 Unity 编译、Play 验收、自动化测试或 Player 构建。Q2 玫瑰石模块和 Q1 街坊线索 change 的任务状态仍独立保留。
