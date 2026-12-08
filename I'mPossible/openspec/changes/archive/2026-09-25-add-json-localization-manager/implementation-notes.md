# JSON 多语言 manager 实施记录

## 基线（任务 1.1）

- 项目 Unity 版本：`6000.3.23f1`（`ProjectSettings/ProjectVersion.txt`）。
- 现有包：Input System `1.20.0`、uGUI `2.0.0`、Test Framework `1.6.0`、Pipeline `0.7.0-exp.1`；TextMesh Pro 资源已在 `Assets/TextMesh Pro`。
- `Assets/Scripts` 目前只有 `PostOffice/S1` 玩法脚本；没有本地化脚本。`Assets/Tests/Editor` 有 S1 EditMode 测试，当前没有 `Assets/Resources` 文件夹。
- Perforce：`p4 opened Assets/... ProjectSettings/...` 返回无开单；本 change 的规划文件已开 `add`。本轮不会编辑 `Assets/Scenes/PostOffice.unity`、S1 脚本、Editor 版本或包清单。
- 计划新增：`Assets/Scripts/Localization` 中的 JSON catalog、manager、TMP 绑定；`Assets/Resources/Localization` 中的语言登记、en、zh JSON；`Assets/Editor/Localization` 的内容验证；`Assets/Tests/Editor` 与 `Assets/Tests/PlayMode` 的相关测试，以及 Unity 生成的对应目录／文件 `.meta`。
- Unity CLI：`unity status` 暂未发现可连接的 Editor；`unity pipeline list` 显示本项目 Editor 正在运行，Pipeline 包已安装但服务不可达，Safe Mode 检测为 false。实施期间不直接改现有场景 YAML；验证时重试连接并如实记录结果。


## 实施结果与 K1 接入

- 数据文件：`Assets/Resources/Localization/languages.json` 登记语言及默认 `en`；`en.json`、`zh.json` 采用 `{"language":"en","entries":[{"key":"...","text":"..."}]}` 格式。新增语言时加同格式 JSON，并在登记文件加入 language/resourcePath；不需改 K1 绑定组件。
- 脚本 API：`ImPossible.Localization.LocalizationManager.Get("key")` 查询当前语言文本；`SetLanguage("en")` 或 `SetLanguage("zh")` 运行时切换；`CurrentLanguage`、`DefaultLanguage`、`LanguageChanged` 可供 UI 使用。未登记语言返回 false，保留当前语言；缺少非默认语言翻译时回退英文。
- TMP 绑定：在文字对象上添加 `LocalizedTMPText`，Inspector 填 `key` 和可选的 `target`（不填时读取同对象 `TMP_Text`）；也可运行时调用 `SetKey("key")`。K1 的具体标牌 key 和英文／中文文案由 K1 change 提供。
- Editor 菜单 `Tools/Localization/Validate JSON and Keys` 检查 JSON 与项目 `Assets/` 中场景、预制体引用的英文基准 key。诊断包含资源路径、语言和 key。项目当前内容通过校验。
- 没有改动 `PostOffice.unity`、S1 脚本、包清单或项目设置；本 change 尚不提供 K1 场景标牌，也未配置 CJK 字体，K1 接入时需要验证中文字形与标牌排版。

## 验证（2026-09-25）

- `unity test . --mode EditMode`：10/10 通过。覆盖 JSON 解析、重复／空 key、缺失英文基准、英文回退、扩展语言、语言切换、Editor 项目校验及现有 S1 测试。
- `unity test . --mode PlayMode`：1/1 通过。覆盖 TMP 已显示文字即时刷新、禁用后取消订阅、重启用后恰好订阅一次、延迟启用及跨场景保持语言。
- `unity build . --target StandaloneWindows64`：成功，输出临时目录 `%TEMP%/ImPossibleLocalizationCheck`；构建日志列出 `ImPossible.Localization.dll` 及 `languages.json`、`en.json`、`zh.json`。构建日志出现 Unity LicensingClient validation 的非阻断提示，Player 构建正常完成。
- 本地 GUI Editor/Pipeline 服务未连接，本轮以 Unity 批处理 EditMode／PlayMode 和 Windows Player 构建完成验证；未对 K1 实际标牌做画面验收。
