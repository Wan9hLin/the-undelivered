## Why

为 2026-10-09 的展示准备稳定的街区 Q1 → 邮局演示循环。`CompactDistrict_dev` 目前可展示老人 Q1，需要隐藏尚未用于展示的 Q2/Q3 Hub 条目，并让展示者能暂停、重开或直接切换至邮局。

## What Changes

- 在用户确认的 `Assets/Scenes/CompactDistrict_dev.unity` 中启用明确的 demo 配置，Hub 只显示 Q1；保留 Q2/Q3 的卡片、绑定和真实任务状态，关闭 demo 配置可恢复三信 Hub。
- 监听 Q1 已有完整完成事件：老人交信对白／演出及有效回忆截图完成、提交 `FLAG_Q1_COMPLETE` 后，等待 20 秒有效游戏时间，自动加载 `Assets/Scenes/PostOffice.unity`。中断、重试或只触发敲门不启动计时。
- 街区 demo 中按 ESC 打开暂停 Canvas，再按 ESC 继续；暂停冻结玩家控制、剧情推进、动画、声音与跳转计时，鼠标可操作菜单。
- 暂停 Canvas 随场景保存，提供且仅提供“重新开始街区”和“前往邮局”两个按钮；继续游戏使用 ESC。
- 默认 ESC 在信件／物件特写中也优先暂停，继续后保留原特写；菜单输入不关闭底层特写、不触发世界操作。关闭特写沿用鼠标入口。
- 重开重新加载街区入口，清理上一轮任务状态、截图和计时；自动跳转与菜单跳转均进入 PostOffice 当前正常入口。

## Capabilities

### New Capabilities

- `compactdistrict-demo-controls`: 仅街区开发展示启用的完成延时跳场景、ESC 暂停／继续、暂停菜单及重开清理契约。

### Modified Capabilities

- `district-delivery-hub`: 为三信展示与场景保存要求增加 demo 只显示 Q1 的显式例外，保留三卡制作与状态契约。
- `delivery-letter-inspection`: demo 暂停优先于 ESC 关闭，暂停期间保留正在查看的信件与便条。
- `q1-delivery`: Q1 告示牌等物件检查在 demo 中遵循暂停优先的 ESC 策略；完整投递／截图／一次完成条件保持既有契约。

## Impact

- Scene／UI：修改 `CompactDistrict_dev` 的 demo 绑定、Q2Card／Q3Card 显隐及新增可编辑暂停 Canvas；复用 uGUI／TMP、已有 EventSystem 约定和本地化。暂停只作用于街区 demo；不为 PostOffice 新增暂停菜单或改其章节内容。
- 脚本：新增场景所有的 demo 控制者，复用 `Q1DeliveryController.QuestCompleted`、`PlayerControlGate`、`InspectionInputAdapter` 和共享会话清理。按需调整 Hub、街区检查与输入适配，防止暂停关闭特写或点击穿透。
- 素材／Prefab／Package：无需新 NPC、美术、视频或 Package；沿用工程已核对的 Unity `6000.3.23f1`。Canvas 直接保存于目标场景，无必需新增 Prefab。
- 场景加载／构建：当前 `EditorBuildSettings.asset` 仅包含 PostOffice。Editor 演示复用项目现有按资产路径加载的方式，不必修改构建列表；非 Editor 的 demo 支持仅在实际要求时配置，当前不以 Player 构建为交付项。
- 验证：提供 Editor 手动验收，包括三种 Q1 阶段暂停、特写恢复、20 秒有效计时、重开、重复按钮和加载失败恢复；本次只创建规划，不运行 Unity 编译、自动化测试或构建。

### 设计依据与 demo 例外

- 已参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 Q1–Q3／S07、§3 S01、§7 共用规则；以及 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1、§2、§3 HALVES／三信 Hub 和 §4 恢复与重开。
- 街区 Q1／Q2／Q3 与 S07 对应 `../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 Q1.1、Q1.2、Q2、Q3、S07 章节；邮局目标入口对应 `04a_scenes_ch1.zh-CN.md` 的 S01.1–S01.5。仅加载当前邮局入口，不改 S02–S04 流程。
- **与正式设计的差异**：正式三信 Hub 显示三项，开发计划要求三项收尾后接 S07；本次只显示 Q1，并在 Q1 后返回邮局，是用户要求的展示循环，不能计为正式第二章串场验收。原设计／检查规格以 ESC 关闭特写，demo 改为 ESC 暂停；仅 demo 启用时适用。
- 游戏设计与场景圣经仍描述固定投递顺序，开发计划 2026-10-01 修订和现有主规格采用自由顺序；本 change 不重新裁定正式任务顺序，也不伪造 Q2/Q3 完成来绕过出口条件。

### 已确认与默认假设

- 用户已确认 CompactStreet dev 指 `CompactDistrict_dev`；目标 PostOffice 为现有 `Assets/Scenes/PostOffice.unity`。
- ESC 特写优先级作为已提示的默认假设：按原请求采用暂停优先，恢复保留特写。20 秒默认排除暂停时间、不显示可见倒计时。
- “重新开始街区”恢复该场景现有独立入口（含 `memoReadAtStart` 配置）；“前往邮局”进入已有正常开场，不指定 S10 或某个中途检查点。
- 只隐藏 Hub 中 Q2/Q3；不扩大为删除任务、关闭其数字键查看入口或禁用门口逻辑。展示专用行为可显式关闭。
