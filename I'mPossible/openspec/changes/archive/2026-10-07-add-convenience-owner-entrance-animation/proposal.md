## Why

CompactDistrict 的 Conv Store Owner 在敲门、开门后直接出现在 standing point，缺少从房间内走出的步伐，现有放松手臂也没有独立的连续动画控制。为 KX 增加自然的出场和双臂下垂对白姿势，使现有便利店交互在门口连贯呈现。

## What Changes

- 玩家在已有有效便利店门口按 E：沿用敲门及开门，门打开后老板从门内起点经门口走到现有 standing point，站定后开始原对白。
- 出场包含交替迈步、抬脚、落脚及克制的身体和手臂配合；在门槛处保持可读的步伐，避免用静态站姿滑移代替走路。
- 对话及信件查看期间双手放松下垂、手指向下，肘部略弯，面向玩家且身体仅轻微晃动。保留玩家现有移动、视角及检查信件时的原输入规则。
- 沿用走远取消、正常对话结束后暂留门外、离开后关门并隐藏 NPC、新局及禁用清理；旧出场不能跨尝试或会话继续写入。
- 出场起点及门口路径可调，终点使用现有 standing point；默认根据关门时的门口位置和外向推导短路线，提供可选作者锚点以处理实际房间布局。

## Capabilities

### New Capabilities

- `convenience-owner-animation`: 便利店老板敲门后的步行出场、双臂放松对白、与门和既有对白生命周期同步及姿势释放。

### Modified Capabilities

无。沿用 `simplify-q1-door-collider-interactions` 已完成实施、尚未归档的 `q1-delivery` delta，动画是其有效新便利店门交互之上的表现层，不重新定义线索或信箱条件。

## Impact

- 预计修改 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`，新增 `ConvenienceOwnerAnimation.cs` 及对应 `.meta`。默认运行时绑定已有 `q1ConvStoreBoss`、便利店门 Collider 与 standing point，不改 Laundry owner 或老人动画。
- 保存的 `CompactDistrict_dev.unity` 中 q1ConvStoreBoss 指向 `NPCs.prefab` 的 `NPC_ConvStoreBoss`，来源是 PolygonTown `Character_ShopKeeper_01`。Humanoid 源模型包含双臂、手、骨盆、脊柱、双腿、脚与脚趾；源 prefab 的 Animator 引用一个在当前文件搜索中未解析到的 controller GUID，实施时必须核对实际控制状态，不能把静态引用当作有效运行资源。
- 现有 `OpenConvenienceThenTalk` 在绑定 standing point 时直接显示 NPC；未绑定时只有 0.4 秒位置平移。本方案用连贯步行替代该表现，并保留开门、六行首段对白、信件查看、三行结束对白和原完成标志。
- 默认只改脚本与新增组件，不新建动作素材、Package、NavMesh 或通用过场系统。确需保存路径锚点时才调整已 checkout 的目标场景，保留已有修改并使用 Unity Editor 工具，不手改场景 YAML。源 prefab、FBX、其他任务及本地化正文默认无改动。
- Unity 版本已核对为 `6000.3.23f1`。交付以 KX 手动运行、视觉检查和 Q1 回归为验收；代理不主动执行 Unity 编译、运行测试或构建。
- 依据：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §2、§4 Q1、§7；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1–2、K2/K3；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` Q1.1。短出场属于少量场内动作，便利店交谈仍为可跳过的辅助入口。
- 已知文档差异：设计/场景旧文档固定 Q1→Q2→Q3，开发计划 2026-10-01 修订及实现为自由顺序，本次沿用实现。主 `q1-delivery` 仍有便利店不提供线索的旧句，未归档的 `simplify-q1-door-collider-interactions` delta 已明确恢复用户指定的新便利店入口；本方案依赖该已实施 delta，归档同步时需保持此关系，不自行改写其他 change。
- 假设：沿用按 E 敲门后的自动出场；对白结束后留在门外，玩家离开时按现有规则关门清理。路线为门口的短距离步行，末端以作者站位为准；步长、脚抬高、速度和手部偏移需实际视觉调整，不以写出代码视为完成自然动画。
