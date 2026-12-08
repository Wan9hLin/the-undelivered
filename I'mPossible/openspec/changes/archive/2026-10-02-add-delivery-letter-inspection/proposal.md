## Why

三封信自由选择投递时，玩家需要随时回看每封信和 Emilia 的对应便条，而当前 Q1 仅在入口自动展示一次便条，没有 `1/2/3` 的完整查看方式。

## What Changes

- 在普通街区游玩中，键盘 `1/2/3` 分别打开 Q1／Q2／Q3 的查看模式；显示所选信件与对应 note，鼠标可点击信件和 note 切换、查看内容，使用 H1 已交付的物件检查与输入占用能力。
- 查看期间锁定步行和镜头环顾，释放鼠标供点击；退出后恢复原输入与光标状态。Escape 关闭；重复按键、切换编号、剧情占用、禁用或重开均不得遗留输入锁或打开错误信件。
- 已交出的 Q1／Q2 信仍可查看存档副本和便条；Q3 拒收后显示留在包中的原信与便条，不把拒收变成成功投递。信件正文与 note 使用当前语言，现有 S06 便条和 S01 信件检查表现作为内容与交互参考。
- 实际信件与便条数据由 QID 对应，不在 UI 中复制任务完成状态；本 change 不实现 Hub 布局或 Q2／Q3 门口任务。

## Capabilities

### New Capabilities

- `delivery-letter-inspection`: 街区三封信的数字键入口、鼠标查看、存档副本、输入锁定和生命周期。

### Modified Capabilities

无。

## Impact

- 影响 `CompactDistrict.unity`、信件／note 数据与显示 Prefab、输入适配和本地化内容；复用 H1 的 `ObjectInspectionPresenter`、`InspectionInputAdapter`／`PlayerControlGate` 思路及 S01 已有信件内容表现，避免重建检查框架。与 `add-district-delivery-hub` 共用 QID，消费 `enable-free-order-district-deliveries` 的任务结果以判断原信或副本。
- 文档冲突：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §1、§4 与 `../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` §S06、Q1、Q2、Q3 仅规定进入任务时的便条特写及局部检查；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1、§3 已按用户 2026-10-01 决定加入数字键查看。用户要求在街区自由操作时按 `1/2/3` 并用鼠标交互；Q3 门口「信仍在手」与「放回包」的剧情动作保持有效。
- 假设：数字键只在玩家可自由操作的街区响应；信件交出后展示可读副本，不把实体信还给玩家。Unity 版本 `6000.3.23f1`，不新增 Package 或构建配置。
