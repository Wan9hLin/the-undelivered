## Why

K1 街区的标牌将出现英文和中文，后续章节也会复用文本；当前工程没有统一的多语言文本来源，S1 文本仍直接写在控制器中。先建立可复用的 JSON 文本 manager，避免 K1 把两种语言硬编码到场景对象里。

## What Changes

- 新增由 JSON 文件管理的共用文本 manager，以稳定 key 获取文本；首批提供英文和中文文本资源，英文为默认语言，并允许以后添加其他语言资源。
- 提供运行时切换语言的能力：切换后，已绑定的画面文字立即刷新。当前语言缺少某个 key 时显示该 key 的英文默认文本。
- 提供可供 Unity 场景标牌绑定的轻量文本组件／接口。K1 的可见标牌作为首个使用者，在独立的 K1 change 中接入；本 change 不迁移现有 S1 办公室硬编码文本，也不新增语言设置菜单。
- 定义 JSON 文本文件的格式和验证要求，使缺失英文基准、重复 key 或格式错误能在开发检查中被发现。

## Capabilities

### New Capabilities

- `json-localized-text`: 从 JSON 读取多语言文本、按 key 查询、在运行时切换语言并刷新绑定文本，当前语言缺词时回退英文。

### Modified Capabilities

无。

## Impact

- **文档依据：** 现行制作脚本 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` 和开发计划 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 未规定语言系统，也无与本需求冲突的规则。配置规则仍指向不存在的旧 `../docs/ImPossible_TheUndelivered_DevPlan.md`，本 proposal 依照配置 context 的有效路径读取简明计划，不修改这些文档。
- **Unity：** 兼容项目既定的 Unity `6000.3.23f1`；新增共用脚本、英文／中文 JSON 文本资源及必要测试，不升级 Editor 或包。现有 S1 控制器与 `PostOffice.unity` 保持原状。
- **K1 依赖：** `build-k1-compact-district-graybox` 的标牌将依赖此 manager 的 key 查询和刷新能力。实施顺序先完成并验证本 change，再将 K1 的静态标牌接入；K1 场景的几何布局和走访入口仍由 K1 change 负责。
- **版本控制与验证：** 新脚本、JSON、测试及 `.meta` 按 Perforce 映射开 `p4 add`；如需修改既有项目设置须先 `p4 edit`。验证英文默认、中文显示、运行时切换立即刷新、中文缺词回退英文，以及错误 JSON／缺失英文基准被明确报告。

