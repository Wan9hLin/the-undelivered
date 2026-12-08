## Why

便利店老板已经告诉玩家黄色公寓和 302 的位置。玩家找到公寓公共入口后，可以自行决定先看坏信箱，还是直接敲门找 Henry。

## What Changes

- 完成洗衣店和便利店两段问路后，玩家可以直接在公寓公共入口敲门并完成 Q1。
- 先查信箱时，保留特写、无 UI 截图、两句独白、转向公寓及之后的敲门路径。独白进行期间继续占用输入。
- 跳过信箱时，交付仅生成真实的门口回忆。Hub、Demo 收尾和双任务交接使用真实交付结果。

## Capabilities

### New Capabilities

### Modified Capabilities

- `q1-delivery` — 公寓入口可在问路后直接交互，信箱及其回忆成为可选。
- `q1-projectionist-animation` — 由有效敲门进入现有出门演出。
- `free-order-district-deliveries` — Q1 完成可独立于信箱回忆。
- `compactdistrict-demo-controls` — 两条路径均可触发现行 Demo 收尾。

## Impact

- 涉及 Q1 状态恢复、敲门提示与输入、完成校验、回忆读取及 Demo 和双任务交接。复用现有场景绑定、Prefab、对白与动画。方案沿用 Unity 6000.3.23f1。
- [游戏设计 §Q1](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 §HALVES／K2 与共同验收](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)及[第 2 章场景规范 §Q1](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)将坏信箱和独白列为必经步骤。本提案按最新需求覆盖该前置规则，保留两段问路、Henry 交付及门口截图验收。
- `refine-ch2-npc-conversations` 同时涉及 Q1 对白与动画。实施时依据当时的已实现版本合并触发条件和验收，保留其对白控制及取消清理。
