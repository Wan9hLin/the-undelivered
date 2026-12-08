## Why

Street 当前把 E — Knock／Talk／Inspect 放在屏幕固定位置，不能清楚对应门、信箱或 NPC 的空间位置。需要按用户参考图改成对象旁的 E 按键图标与动作文字，并让制作者自行指定位置；用户已确认改用靠近选择最近目标、按 E 直接交互。

## What Changes

- 替换 CompactDistrict_dev 当前 Q1／Q2 全部自由探索交互提示为世界空间 tag：左侧 E 按键图标，右侧对应动作 knock／talk／inspect；中文使用敲门／交谈／查看。
- 提供可复用 prefab，每个目标可显式 Assign 独立 Transform 作为提示锚点；tag 跟随该位置并始终朝向玩家游戏相机，支持调整尺寸、字体和间距。
- **BREAKING**：由正前方射线命中选择改为在原交互距离内，从满足业务条件且无遮挡的已绑定目标中选择最近的一个；不要求看准目标。全 Street 同时只显示一个 tag，E 直接执行同一个选中目标，不由 Q1／Q2 分别抢占。
- 保留现有任务前置、范围配置、绑定校验、输入占用、实际互动及完成条件；显示 tag 本身不推进任务。阅读／对白／演出／暂停／导览及截图期间隐藏；自由探索恢复后重新选择。
- 移除被替换的固定位置 E 提示，保留中心白点、检查关闭说明、字幕和其他界面。
- 使用现有 uGUI／TMP，不新增 Package、声音、漂浮摆动动画、导航箭头或距离数字。

## Capabilities

### New Capabilities

- `street-world-interaction-tags`：世界空间 prefab、手动锚点、billboard、跨 Q1／Q2 唯一最近目标、显示和 E 目标一致、隐藏与截图清理。

### Modified Capabilities

- `chapter-two-first-person-feedback`：中心白点继续保留；情境提示改为对象旁的 E 图标加动作文字，允许靠近显示而无需正前方命中。
- `q1-delivery`：Q1 自由探索提示与 E 触发接入共享近距离目标选择，保留原有有效 Collider 与剧情条件。
- `rose-badge-delivery`：指定 NPC Collider 作为近距离候选，通过共享选择显示 talk 并触发原有 Q2 流程。

## Impact

- 预计修改：`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`、`Q2DeliveryController.cs`，增加本地候选／展示组件及 prefab；`Assets/Scenes/CompactDistrict_dev.unity` 配置 prefab、玩家相机及目标锚点。新增动作本地化键时涉及 `Assets/Resources/Localization/en.json`／`zh.json`。具体文件清单在 apply 按实际实现确认。
- 复用现有 Collider、控制门、任务状态和语言系统；世界空间 UI 必须明确排除在 CAP_Q1_MAILBOX／CAP_Q1_DOOR 中，不能依赖原 Overlay 不入镜的特性。
- 项目版本已读取 `ProjectSettings/ProjectVersion.txt`，为 Unity 6000.3.23f1；沿用既有依赖，不改变构建配置。
- 参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 Q1／Q2 与 §7 共用规则、`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1 街区范围及 K2／K3、`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 Q1／Q2 章节。本次仅涉及现有 Street Q1／Q2，不实施 S05／S06／S07 主线接缝或 S08。
- 用户本轮明确决定替代旧主规格的“正前方直接命中／固定浅黄色文字”要求，也与主设计 §7 一般物件检查的“视线对准”条件有差异：Street 的目标选择和启动改为近距离最近目标；实际检查和剧情过程保留。开发计划未规定 tag 的位置及样式，无新增范围冲突。
- 假设：使用简洁白色键帽 E 与白色动作文字贴近参考图；沿用现有范围（默认 3 m）及实体遮挡限制；不添加常驻远距离任务标记。实际距离以相机到已绑定 Collider 最近点衡量，视觉锚点不决定距离。缺失锚点不猜测门边位置，单独诊断该 tag 的配置。
- 验收采用 Unity Editor 手动步骤，区分待用户运行的结果；本轮仅创建规划文件，不改引用的设计／开发计划，不实施代码或运行 Unity。

