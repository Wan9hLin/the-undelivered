## Why

当前街区只有 Q1 独立原型，原计划按 Q1→Q2→Q3 解锁。玩家希望进入街区后自行决定三封信的投递顺序，在小街区中寻找收件地点；因此任务推进、Q2／Q3 内容与后续串场都需要改为顺序无关。

## What Changes

- **BREAKING**：进入街区且已取得挎包和三封信后，Q1、Q2、Q3 同时可尝试；完成其中一项不再是另外两项的入口条件。各任务内部线索和行为条件仍保留，例如 Q1 须先查信箱才能交信。
- 在现有 `CompactDistrict` 中接入 Q2 门口、留听／离开及分支截图，接入 Q3 Marin 拒收、信件在手、亲手放回包中和对应截图；保留用户确认的 Q3「任务完成但未送达」。Q1 已有行为复用，不重做。
- 三项结果以固定 QID 独立记录，任意顺序完成时只提交一次、不串用信件、对白或截图。三项均处理完且 Q3 信已收回包中，才允许进入 S07；S08 按 QID 读取原有 Q1／Q2／Q3 回忆与 Q2 分支。
- 移除 Q1 完成才解锁 Q2、Q2 完成才解锁 Q3 的旧门槛和「下一项 Q3」标记。任务位置仍需玩家在街区内寻找；不自动导航到三处门口。
- 将场景开发入口明确区分于从 S06 进入的正式会话，保留未读便条和 K1 纯灰盒模式。与另外两个独立 change `add-district-delivery-hub`、`add-delivery-letter-inspection` 约定稳定的任务状态接口；本 change 不制作 Hub 或查看界面。

## Capabilities

### New Capabilities

- `free-order-district-deliveries`: 三封街区信任意顺序的可用性、任务结果、Q2／Q3 行为、完成后的 S07 与 S08 交接。

### Modified Capabilities

无。现有 Q1 delta `openspec/changes/implement-k2-q1-delivery/specs/q1-delivery/spec.md` 仍是活跃 change 的规划产物，尚非主规格；实施和后续归档时必须协调其中「Q1 只交接 Q2 解锁」与本 change 的新规则。

## Impact

- 影响 `CompactDistrict.unity`、Q1 控制器和共享会话／截图状态的接线；增加 Q2／Q3 门口玩法、对白／本地化、信件与人物占位、S06→街区及街区→S07 的条件接缝。H4／K3／K4 的正式场景尚未完成时，先用独立街区入口验收，不把占位当作完整主线。
- 文档冲突：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §1、§4 与 `../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` §S06、Q1、Q2、Q3 仍规定固定顺序；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1–3 已按用户 2026-10-01 决定修订为自由排序。Q2 的「下一项 Q3」标记与原规定一并调整。Q3 拒收、Q2 留听／离开、Q1 信箱条件保留。`04c_scenes_ch3_epilogue.zh-CN.md` §S08 的回忆映射按 QID 保留，不依赖实际完成顺序。
- 假设：三项任务在进入街区时均已携带；三项均达到各自终态后才进入 S07。正式 S06 物品交接、对白文案及镜头素材仍须随各自场景制作核对。Unity 版本为 `6000.3.23f1`，不改 Package 或构建配置。
