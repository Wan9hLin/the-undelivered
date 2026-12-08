## Why

`CompactDistrict_dev` 的三信 Hub 当前在运行时由 `DistrictDeliveryHub.Configure` 生成文字行，编辑状态无法直接预览、布置或调整，且缺少直观的信封识别。改为随场景保存的 Canvas Hub，并复用 PostOffice 信封素材作占位，让三项自由投递任务更易辨认，也便于在 Unity Editor 中持续调整界面。

## What Changes

- 仅迁移 `Assets/Scenes/CompactDistrict_dev.unity` 的三信 Hub：使用预先制作并序列化保存的单个 uGUI Canvas 和 Q1／Q2／Q3 三张固定信封卡片，进入 Play 前可见、可编辑。
- 每张卡片包含 PostOffice 信封占位图、信件身份、状态文字及对应 `1/2/3` 查看提示；沿用左上角紧凑布局，避免遮挡中心视线、字幕与右上角完成提示。
- Hub 脚本改为绑定已有 UI 引用，仅刷新内容、状态和显隐；移除该 Hub 的运行时 Canvas／行／文本创建，不保留自动生成备用界面的路径。
- 保留逐 QID 的自由排序和会话状态，明确区分「待处理」「已交付」「信待收回」「已处理·未送达」。Q3 拒收后不可表现为成功投递。
- 沿用检查、视频期间隐藏及回忆截图不含 Hub 的契约；重开、恢复、禁用／重新启用后从当前会话刷新且不复制界面。
- 用户已确认仅改三信 Hub。信件查看控件、检查物件、字幕、交互提示、`QUEST COMPLETE`、导航和其他场景 UI 保留现有行为与制作方式。Hub 仍通过数字键调用现有查看功能，本次不增加点击卡片入口。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `district-delivery-hub`：补充可在编辑状态预览及调整的 Canvas Hub 制作契约，并将三个条目的视觉身份明确为 PostOffice 信封占位卡片；保留既有状态、显隐与截图要求。

## Impact

- **Scene**：仅 `Assets/Scenes/CompactDistrict_dev.unity` 增加并保存 Hub Canvas 层级和引用；不重建街区、角色、门或任务锚点，不修改 `TownArt` 或 `PostOffice` 场景。
- **脚本**：预计修改 `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs` 和 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`，将 `runtimeRoot.AddComponent<DistrictDeliveryHub>()` 改为显式绑定场景组件。`DistrictDeliveryUI` 继续支持其他既有 UI，不在此变更中全局清理。
- **资源／Prefab**：复用 `Assets/PostalOfficeART/Textures/L1.PNG` 等现有正反面纹理的正面区域作为临时图形。具体三张纹理与 UV 裁取在 apply 时核对并保存到卡片；占位内容不作为 Q1–Q3 叙事文本。直接绑定纹理的 RawImage 可避免改变 PostOffice 共用导入设置；本次默认直接保存场景层级，不要求额外 Prefab 或新美术资产。
- **架构／依赖**：复用 `DistrictDeliverySession`、`SharedGameSession`、本地化、现有检查与截图服务。已核对 `ProjectSettings/ProjectVersion.txt` 为 Unity `6000.3.23f1`；采用现有 uGUI `2.0.0` 与 TMP，不升级 Editor、Package、存档或构建配置。
- **设计依据与场景映射**：已参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 S06／Q1／Q2／Q3、§7 共用规则，以及 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 的 2026-10-01 街区玩法修订、§1 街区 Hub 例外、§3 K3 三信 Hub 验收；补充查阅 `../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 S06、Q1、Q2、Q3 章节。受影响的剧情场景为 Q1–Q3 街区游玩段，S06 入口和 S07 离场仅沿用现有显隐接缝，不扩展办公室或串场制作。
- **已知文档冲突**：设计正文与 `04b` 仍写 Q1→Q2→Q3 固定顺序及有限 UI；开发计划已明确修订为自由顺序、常驻三信 Hub，主规格 `free-order-district-deliveries`／`district-delivery-hub` 已采用该修订。本提案遵循已批准修订，不恢复顺序锁或扩展任务日志，也不修改这些参考文档。
- **假设／待验证**：具体字体和正式配色未定；此次以现有字体、纸色信封和克制的深色底板形成可替换占位。素材确切裁取及不同画幅的最终视觉效果由 apply 后 Editor 手动检查确认。
- **验证／交付**：提供编辑态预览、三信状态、数字键检查显隐、视频／截图、重开与重新启用的手动步骤及验收标准；不要求代理运行 Unity 编译、自动化测试或 Player 构建。apply 时仍须按项目规则确认已有文件 checkout，保留其他活跃变更的本地修改。
