## Why

K1 街区灰盒已完成，但尚无信箱检查、302 开门、NPC 交信和任务完成逻辑。用户已确认本轮目标是 K2／Q1，需要消费从办公室提取的共用类，形成可独立演示的第一项街区投递任务。

## What Changes

- 在既有 `CompactDistrict.unity` 接入 Q1，复用固定出生点、旧剧院、洗衣店、公寓信箱与 `Task1_Apartment302_Doorway`，保留禁用 Q1 时的 K1 纯灰盒走访模式。
- 从当前会话接收 S06 笔记读取、包装备和任务状态；独立开发入口可显式初始化最小状态，未读 Q1 笔记补一次特写。没有办公室主线转场，也不声称 H4 联调完成。
- 给出约 20 米搜索范围；剧院和老板为辅助，唯有检查手写信箱才能解锁 302。特写稳定显示至少约 1 秒，保存 `CAP_Q1_MAILBOX`，撤范围、显示门上小标记。
- 实现敲门／开门／老人自动对白与收信占位演出、约 3 秒长停顿、双手握信、不拆信、不哭；交信后保存 `CAP_Q1_DOOR`，角落 `QUEST COMPLETE` 约 2 秒，完成后离开约 5 米才关门。
- 用户已确认：老人交信对白未完成时走开，取消本次未完成对白、不计任务完成；恢复本次未提交的交信演出，保留信箱已检查结果，返回门口可重新敲门重试。该规则不采用 Q2 的不可逆离开分支。
- Q1 业务驱动共享检查、对白、状态和截图类；搜索范围与门标记由最小场景呈现组件控制，不额外复制一套共用框架。
- 完成时发布 `FLAG_Q1_COMPLETE`／`EVT_QUEST_COMPLETE(Q1)`，只交接 Q2 解锁条件；不实现 Q2／Q3、S07／S08、视频素材、正式角色美术或跨重启存档。

## Capabilities

### New Capabilities

- `q1-delivery`: Q1 入口、环境线索、信箱门锁、老人交信、截图与完成交接。

### Modified Capabilities

- `compact-district-graybox`: 将“无正确门导航”和“不触发任务”明确限定为纯 K1 灰盒模式，允许启用 Q1 后在检查信箱后显示门标记并运行任务；保留街区与多语言标牌基线。

## Impact

- 前置 change：`extract-shared-world-inspection`、`extract-shared-dialogue-presentation`、`add-shared-session-state-and-capture`，三者必须先实施并提供接口；OpenSpec 的 planning-ready 不代表这些外部实施依赖已完成。
- 预计修改 `Assets/Scenes/CompactDistrict.unity`、`CompactDistrictTestPlayer.cs` 的检查输入适配和 `Assets/Resources/Localization/en.json`／`zh.json`；新增 Q1 控制器、线索／门口组件、最小导航呈现、台词数据、NPC／信件占位和必要 `.meta`。不升级 Unity `6000.3.23f1`，不改包清单或 Build Settings。
- 来源：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 S06／Q1、§7；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` K1／K2、H1／H4 交接；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` S06 进入街区、Q1.1／Q1.2；`05_systems.zh-CN.md` §2／§4／§5／§6／§8；`06_dialogue_and_text.zh-CN.md` Q1 ID；现有主规格 `compact-district-graybox` 和 K1 归档交付说明。
- 差异与待确认：计划分工表“小地图”与游戏设计冲突，采用搜索范围和门标记，不做小地图；Q1 台词版本按 ID 留待正式稿核对，原型暂用简明设计的自然中文，不把明显误译定为正式文案；场景文档未规定 Q1 中途走开的恢复方式，本轮按用户明确选择的取消／返回重试规则补齐；老板之后突出信箱的等待时长未规定，采用可配置原型参数并记录。
- 正式音频与角色素材未确认，允许编号明确的占位；交付将区分占位验收与正式素材验收。提供 Editor 手动步骤和实际文件清单，不主动运行 Unity 编译、自动化测试或 Player 构建，不修改引用的项目文档。
