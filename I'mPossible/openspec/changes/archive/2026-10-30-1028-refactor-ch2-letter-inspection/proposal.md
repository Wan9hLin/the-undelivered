## Why

第二章统一采用新版两个投递故事：Q1 为 Henry／Clara 的电影院放映员故事，Q2 为 Madeleine／Theo 的玫瑰石徽章故事。当前以纸片和按钮查看信／便条，读信组件由 Q1 创建；本 change 将两封已盖章信改为 Ch1 同类型实体信封查看，资源由用户提供，并由新的独立 controller 管理。

## What Changes

- `1` 直接展示 Henry／电影院信，`2` 直接展示 Madeleine／玫瑰石信；地址面正立朝向镜头，使用提供的已盖章外观。保留当前双任务身份映射，`3/4` 不打开旧任务。
- 复用 Ch1 的横向拖动、松手吸附至正面或背面、旋转限速及信外点击判定。点击信外或 Esc 收起信封并恢复街区操作；Ch2 不出现桌面、不执行回邮局桌面的动画。
- **BREAKING**：移除本读信界面的 Letter／翻面／Emilia Note／Close 按钮流程，便条直接印在信封材质上随模型查看，不再有独立便条入口或由程序拼出的正文纸片。
- **BREAKING**：街区现有暂停／继续热键由 Esc 改为 Tab，完整双任务模式及 Q1-only Demo 一致；Esc 用于关信。Tab 暂停时保留所选信与展示进度，继续后恢复；暂停菜单的既有按钮、暂停效果及完成后自动暂停行为沿用。
- 新增场景持有的 `DistrictStampedLetterInspectionController`，负责两信绑定、输入、展示状态、光标与控制占用、关闭和清理。Q1／Q2 不承载读信实现；移除 Q1 对旧查看器的创建／配置，仅作必要引用接线迁移。
- Inspector 按任务身份绑定用户已放在场景中的 Q1Letter／Q2Letter，直接使用现有模型和材质。开始运行及关闭查看时隐藏两信；按 1／2 时将对应场景对象移到镜头前，切换／关闭时恢复其原层级与变换并隐藏。不克隆信件、不再绑定或覆盖 texture，也不制作新美术。
- 保留已有交付后可读副本、剧情／其他检查时不抢输入、任务状态与归属不被查看修改等合同；不增加读便条、翻面或盖章任务门槛。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `delivery-letter-inspection`：双信直接实体展示、Ch1 拖动翻面、材质内便条、信外／Esc 关闭、独立 controller 与资源绑定、存档副本及互斥恢复。
- `compactdistrict-demo-controls`：街区 Tab 暂停／继续、暂停菜单热键说明、读信与暂停输入分工；不改动收尾计时或跳场景行为。

## Impact

- **脚本／场景**：新增独立读信 controller 和可复用的信封展示运动辅助；从 Ch1 提取既有拖动／吸附／模型命中算法供两章使用，保持 Ch1 行为不变。影响旧 `DistrictDeliveryInspectionController` 的停用、Q1 最小接线、`CompactDistrictDemoController` 热键以及 `CompactDistrict_dev` 场景绑定。输入恢复沿用 `PlayerControlGate` 等现有机制；仅在需要时调整街区输入消费接线。
- **玩法／叙事**：只替换手动读信交互。Q1 问路、信箱门槛、Henry 接信；Q2 开信／徽章演出；Hub、任务完成、归属、现有剧情便条补特写均不在本次改写范围。信面上的便条不自动等于业务上的已读标记。
- **资源／依赖**：Unity `6000.3.23f1`；沿用现有渲染／输入体系，不增加 Package 或变更构建配置。用户已在场景 LetterInspectionController 下放置 Q1Letter／Q2Letter 并绑定；现有材质负责盖章和便条外观，保存重开、朝向与可读性仍需验收。
- **规格衔接**：以 `1026-expand-district-deliveries-to-four` 当前实际的双任务集成为运行基线，配合 `1026-add-q2-rose-badge-delivery` 的身份／归属合同。它们尚未全部手验，本 change 不替它们补勾任务。新规格取代它们有关独立 Note 入口和 Demo Esc 优先暂停的旧条款；后续同步／归档需先处理前序规格，再应用本次变更，避免覆盖回旧交互。本次不修改前序 change 或主规格。
- **新版故事依据**：以 `Docs/Chapter2_DeliveryQuests_Story.md` 的新版 Q1／Q2 正文及用户 2026-10-28 的确认作为第二章依据。Q1 保留洗衣店→便利店→坏信箱→公寓公共入口路线，Henry 20 句对白讲述与 Clara 共同经营剧院、卖剧院筹钱治病及收到她消息；Q2 保留 Rue Rose 模糊地址、Madeleine 13 句对白及认出徽章→读信→发现联系方式的顺序。两封信均沿用各自当前章面，不把 Q2 写回姐妹／HOLD 故事，不从材质便条透露未知住址或内页剧情。
- **设计文档同步**：按用户授权，将 `../docs/Chapter2_DeliveryQuests_Story.md`、`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §2／§4／相关跨章引用、`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 双任务工作范围与验收、`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` S06／Q1／Q2／S07 接口统一到上述新版双故事及本次读信决定。Ch1 交互参考 `04a_scenes_ch1.zh-CN.md` S01 与现有实现。旧任务只作为历史实现兼容信息，不能作为当前剧情、任务门槛或设计选项；后续尚无新版定义的 S08 回忆映射明确列待设计，不借用旧任务或自行补写新映射。设计文档修订不宣称游戏已经实现。
- **验收**：以用户 Unity Editor 手动验证两信、拖动、Tab／Esc、切换、交付后副本、输入互斥、重开和 Ch1 回归为准；不要求代理主动运行 Unity 编译、自动化测试或 Player 构建。实现与未完成项记录于 tasks 和交接文档。
