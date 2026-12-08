## Why

当前街区以短暂便条特写、搜索范围和靠近目标才出现的 `E` 提示引导，试玩时玩家难以看出手中有三项投递工作及各项进度。需要一个清楚、稳定的街区 Hub，让玩家进入后即知道要处理哪三封信。

## What Changes

- 在街区游戏画面中显示轻量 Hub，固定列出 Q1、Q2、Q3 对应的三封信和各自状态；顺序仅用于辨认与 `1/2/3` 映射，不代表完成顺序。进入街区时三项均可见，任一项完成后立即更新对应行。
- Hub 用当前会话状态驱动，不把 Q3 拒收写成「已送达」：Q1／Q2 成功交出、Q3 任务完成但未送达且信已回包，应有可区分文字。重开与跨场景恢复时重新读取状态。
- Hub 提供可发现的 `1/2/3` 查看提示，实际信件／便条查看交互由独立 change `add-delivery-letter-inspection` 实施；Hub 不创建另一套物品状态。
- 仅街区游玩时显示；检查界面、剧情视频和无 UI 的记忆截图期间隐藏或避让，不遮住字幕、交互提示和角落 `QUEST COMPLETE`。可与现有 Q1 搜索范围、信箱后的门标记共存。

## Capabilities

### New Capabilities

- `district-delivery-hub`: 街区三封信的常驻任务概览、状态更新、查看提示及剧情／截图显示边界。

### Modified Capabilities

无。

## Impact

- 影响 `CompactDistrict.unity` 的屏幕空间 UI、街区 HUD 呈现组件与本地化资源；消费 `enable-free-order-district-deliveries` 提供的 QID 与任务状态契约，复用 H1 的会话和条件 UI／HUD 隐藏模式。没有新的 Package、地图或任务导航系统。
- 文档冲突：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §1、§4 与 `../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` §S06、Q1、Q2、Q3 仍排除任务日志或只列短暂提示；用户明确要求三封信 Hub，因此本提案把它限定为街区任务概览，不扩展为全游戏日志。`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1、§3 已加入这个例外；`05_systems.zh-CN.md` §5 的旧「不做任务日志」需在设计文档后续同步时核对。Q1 线索机制、Q2 行为选择与 Q3 拒收表现保留。
- 假设：Hub 在普通街区游玩中可持续看见，但视觉权重低于场景、对白与信件查看。样式与具体措辞在 Unity `6000.3.23f1` 的现有 uGUI/TMP 和 EN/ZH 本地化中实现，不升级 Package。
