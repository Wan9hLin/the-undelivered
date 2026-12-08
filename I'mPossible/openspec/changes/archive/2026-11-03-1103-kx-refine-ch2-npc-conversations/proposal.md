## Why

街区对话需要稳定的玩家站位和镜头。玩家应能看清 NPC 的演出，并用字幕上的 Next 按自己的节奏阅读。

## What Changes

- 有效触发洗衣店、便利店、Q1 公寓入口或 Q2 酒店对话时，立即锁住玩家主动移动和视角输入。玩家以匀速移动到对应建筑的玩家站位，镜头朝向 NPC Standing Point。Q2 镜头随后跟随 Madeleine 到接信点。
- 街区对话使用与 Letter Inspection Hub 风格相近的半透明黑底字幕面板，右下角显示小型 Next 按钮。显示字幕时释放鼠标，每页最多两句。点击 Next 或等待 8 秒推进一页，末页确认后进入原有收尾。
- S06 邮局主管对白、坏信箱独白、导览和读信界面继续使用各自的现有交互。

## Capabilities

### New Capabilities

### Modified Capabilities

- `shared-dialogue-presentation`（街区 NPC 字幕的显式按钮推进）
- `q1-delivery`（三个交谈入口的玩家站位、镜头和收尾）
- `laundry-owner-animation`（洗衣店交谈结束及中断恢复）
- `rose-badge-delivery`（酒店交谈就位、镜头跟随和逐拍确认）

- `convenience-owner-animation`（便利店交谈与动画清理）
- `q1-projectionist-animation`（Henry 开场与异常退场）

## Impact

- 影响 CompactDistrict 场景的洗衣店、便利店、公寓公共入口及酒店绑定，涉及 Q1／Q2 控制器、玩家输入及字幕界面。Q2 复用已有玩家交谈点。
- 依据《ImPossible_TheUndelivered_GameDesign_ZH》Q1、Q2、S07 和通用对白规则，《ImPossible_TheUndelivered_DevPlan_Simple》街区双任务及出口验收，以及 `04b_scenes_ch2.zh-CN.md` Q1、Q2、S07 小节。Q1 线索与交付、Q2 演出和双任务自由排序继续按既有设计执行。
- 本 change 更新了设计稿中的自动推进、可自由环顾及走远中断规则在这四段街区 NPC 对话中的适用方式。Q1 完成后玩家离开触发 Henry 回屋属于交付后的独立行为。S05、S06 和 S07 的演出流程在本 change 范围之外。
