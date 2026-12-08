## 1. 工程基线与 JSON 资源

- [x] 1.1 核对 Unity `ProjectVersion.txt`、现有 TMP／输入包及 Perforce 映射和开单状态；记录本 change 将新增的脚本、JSON、测试与 `.meta` 路径，并验证未计划修改 `PostOffice.unity` 或 S1 脚本。
- [x] 1.2 定义并加入 UTF-8 的 `en`、`zh` JSON 文本资源及可扩展的语言登记方式；用 Editor 解析两份文件并验证语言标识与条目格式，且不增加 Unity 包依赖。

## 2. 文本查询与显示绑定

- [x] 2.1 实现 JSON 装载、稳定 key 查询、英文默认与非英文缺词回退；用 EditMode 测试验证英文默认、中文命中、中文缺词显示英文，以及新增语言资源遵守同一回退规则。
- [x] 2.2 实现运行时 `SetLanguage` 和语言变更通知；用 EditMode 或 PlayMode 测试验证切换后当前语言变化、未登记语言不覆盖当前语言，并且当前语言跨场景保持一致。
- [x] 2.3 实现可绑定世界空间／UI `TMP_Text` 的轻量组件；在 Unity Play 中验证已显示文本切换后立即刷新、切换后才启用的文本显示当前语言、禁用对象不会留下重复订阅。

## 3. 内容校验与交付

- [x] 3.1 加入开发用 JSON 校验，检测无法解析文件、重复／空 key、被引用 key 缺少英文基准；用含这些错误的测试资源验证诊断能指出语言、文件和 key，且错误不会被误报为有效翻译。
- [x] 3.2 在 Unity Editor 编译并运行相关 EditMode／PlayMode 验证，再用项目现有 Windows 构建入口检查新脚本与 JSON 可进入 Player；仅记录实际执行结果及未验证项。
- [x] 3.3 将本 change 的新脚本、JSON、测试和对应 `.meta` 依 Perforce 映射 `p4 add`，若确需改既有配置先 `p4 edit`；核对 `p4 opened` 与实际文件清单，并交付给 K1 可调用的 key／语言切换／TMP 绑定用法。




