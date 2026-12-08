## 1. Demo 入口与 Hub

- [x] 1.1 核对当前 Q1 完成事件、独立入口重置、检查输入与场景 UI，记录本 change 拟改文件及与进行中的 Q1 动画 change 的交集；验收：交付清单明确使用 CompactDistrict_dev／PostOffice 和 Unity 6000.3.23f1，不把旧本地修改或其他 change 的未验证内容计作本次成果。
- [x] 1.2 新增场景所有的 demo 控制者及显式启用配置，绑定 Q1、玩家、输入门禁和准确场景路径；验收：控制者随街区卸载，关闭 demo 后无暂停菜单及 Q1 延时跳转，也不更改正式 ReadyForS07 条件。
- [x] 1.3 给已有 Hub 接入仅显示 Q1 的 demo 策略，并在场景中隐藏 Q2Card／Q3Card；验收：整张 Q2／Q3 卡片及所有标签不可见，三项绑定／制作数据保留、Q1 状态正常更新，关闭 demo 并重新运行可恢复三卡，检查及截图显隐规则不受破坏。

## 2. 暂停与保存菜单

- [x] 2.1 实现先于现有检查输入执行的 ESC 暂停／继续，消费当帧输入、叠加可释放的暂停 lease，并保存／恢复游戏时间与世界音频状态；验收：搜索及老人对白／演出期间可暂停，移动、视角、剧情、动画和声音停止，继续接续原进度，禁用／销毁／场景加载后无全局暂停残留。
- [x] 2.2 为信件检查与 Q1 物件检查接入 demo 暂停兼容，保留原 lease、页面与最短展示进度，防止新增暂停占用自动 Close，并检查受影响的直接 UI 回调和 LateUpdate；验收：信件背面／note、入口便条、信箱及告示牌中的 ESC 只暂停／继续，菜单点击不关闭特写或提交已读，继续后仍可正常鼠标关闭；非 demo 的 ESC 关闭保持原行为。
- [x] 2.3 在 CompactDistrict_dev 保存可编辑的暂停 Canvas、全屏点击遮罩及“重新开始街区”“前往邮局”两个按钮，接入 EN／ZH 文字并复用单一 EventSystem；验收：Edit 模式调整可保存，Play 初始隐藏，暂停显示且两按钮可点击，继续使用 ESC，无 runtime 重复菜单，底层检查 UI 与世界交互不接收菜单点击。

## 3. 完成计时与场景操作

- [x] 3.1 监听真实 QuestCompleted(Q1)，以本轮 Generation 启动一次 20 秒有效游戏时间等待，暂停时停止累计，重置／禁用／卸载时取消旧等待；验收：未完成或中断 Q1 不计时，重复通知不叠加，完成后游玩 8 秒再暂停 30 秒，恢复后约 12 秒跳转，没有可见倒计时。
- [x] 3.2 建立自动到期与两个按钮共用的单次场景操作入口，使用项目现有 Editor 路径加载约定；验收：自动／手动去邮局进入现有正常开场，重开重新加载街区并由既有独立入口清状态／截图，避免额外双重开新局；重复点击、同帧竞争与旧轮回调至多执行一次场景加载。
- [x] 3.3 补齐加载前校验、失败恢复与幂等清理；验收：无效目标有明确开发诊断，场景可恢复游玩或菜单重试，不遗留 timeScale、音频静音、输入锁或每帧自动重试，不让旧计时继续作用于 PostOffice。

## 4. 交付与手动验收说明

- [x] 4.1 对照四份 delta specs 检查实施范围与序列化引用，整理实际新增／修改文件及展示例外；验收：交付能逐项对应规格，未改正式 Q2／Q3 状态与主线出口，不要求改 Build Settings、升级 Package 或运行 Player 构建。
- [x] 4.2 向用户提供下列 Unity Editor 手动测试步骤及可观察通过条件；验收：覆盖 Hub、两类检查、老人演出、计时、两按钮、重复操作、禁用／加载失败与 demo 关闭回归，明确由用户运行，不把提供步骤当作运行通过。
- [x] 4.3 汇报实现完成项、未验证事项和场景入口；验收：列出实际文件清单，明确是否完成用户手动验收，未主动运行 Unity 编译、EditMode／PlayMode 自动化测试或任何 Player 构建。

## 5. Unity Editor 手动测试步骤（由用户执行）

使用 Unity 6000.3.23f1，打开 Assets/Scenes/CompactDistrict_dev.unity，启用 demo 配置。以下为实施后的手动验收说明，代理未运行 PlayMode，尚无运行验收结果。

| 操作 | 可观察的通过条件 |
| --- | --- |
| Edit 模式预览 Hub 与暂停 Canvas，调整布局并保存后重开场景；Play 中关闭入口便条 | 只显示 Q1 卡片；Q2／Q3 根与三项引用仍存在；布局保留且只有一份菜单，正常游玩菜单隐藏 |
| 分别在 1280×720、1920×1080、1024×768 与 EN／ZH 查看菜单及 Hub | 可见文字完整可读，两个按钮不重叠、不出屏，菜单置于检查控件之上 |
| 搜索时按 ESC，移动鼠标并按 WASD／E／1／2／3，点击菜单空白处，再按 ESC | 暂停中位置与镜头不变，世界不交互；鼠标可用；继续后正常移动，无点击穿透 |
| 查看 Q1 信背面或 note 时暂停并继续；对入口便条、信箱及告示牌重复 | 同一内容及原检查占用恢复；暂停期间不关闭、不标记新线索；继续后鼠标关闭恢复控制，检查 Hub 显隐正常 |
| 在老人走出、对白／交信、完成后回屋的阶段分别暂停数秒后继续 | 字幕、音频、NPC／门动作保持进度，继续接续，不重复对白、不取消投递、不重复完成 |
| 未查信箱敲门，或老人交信中离开造成中断；等待超过 20 秒 | 不自动进入邮局；按原 Q1 条件重试并真实完成后才计时，回忆截图不含菜单／Hub |
| 完整完成 Q1，正常游玩并测时 | 小字完成提示正常显示，20 秒有效游戏时间到期后一次进入 PostOffice 正常开场 |
| Q1 完成后游玩约 8 秒，ESC 暂停至少 30 秒，再继续 | 暂停时不跳转；继续后约 12 秒进入邮局，暂停前进度不重置 |
| Q1 完成后约 10 秒暂停，点重新开始街区 | 回到原独立入口和配置的便条状态，Q1 未完成，旧截图清除，旧计时不跳转；新轮完成需完整等待 20 秒 |
| 在便条／搜索／老人对白／完成后分别暂停，点前往邮局 | 一次进入邮局现有开场，声音、时间和输入正常，街区菜单与旧回调不再作用于目标场景 |
| 快速双击按钮，在计时将到期时暂停并选择按钮；完成后用原 F5／F6 开新轮 | 至多一次加载，旧轮计时失效，无重入加载／旧完成状态／重复菜单 |
| 暂停时禁用 demo 控制者；单独使用无效目标路径尝试加载后恢复正确路径 | 时间、声音和控制恢复；失败有诊断，可再次操作或重试，无卡死／持续静音；恢复配置后正常加载 |
| 关闭 demo 配置，重新运行街区并完成 Q1、查看特写后按 ESC | 三卡恢复，特写 ESC 沿用关闭行为，无 20 秒邮局跳转；正式三项收尾规则保持原状 |

## 6. 预计实施文件（实际清单以 apply 交付为准）

- 新增 `Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs` 及对应 `.meta`。
- 修改 `Assets/Scenes/CompactDistrict_dev.unity`；如场景制作采用辅助 Editor 脚本，列出实际新增脚本及 `.meta`。
- 修改 `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs`、`DistrictDeliveryInspectionController.cs` 与 `Q1/Q1DeliveryController.cs`。
- 按实际暂停兼容需要调整受影响的输入适配或 NPC 动画文件，仅处理 demo 暂停分支，不重构其剧情逻辑。
- 修改现有 EN／ZH 本地化内容文件，准确路径在实施盘点中确认；无必需新增美术、Prefab 或 Package。
- 默认无需修改 PostOffice 场景／脚本、正式会话出口或 ProjectSettings/EditorBuildSettings.asset。

实施及场景接线已完成，用户手动运行验收尚未完成；本清单不包含由代理执行的 Perforce 提交。

## 7. Apply 盘点记录（2026-10-08）

- 已核对工程版本 6000.3.23f1，Unity CLI 连接当前 Editor，目标场景 CompactDistrict_dev 已打开、未处于 Play 且无未保存场景修改。尚未执行 Unity 编译、自动化测试或 Player 构建。
- 主脚本 Q1DeliveryController.cs 为已有 pending edit，ProjectionistInteractionAnimation.cs 为已有 pending add，包含进行中的老人动画 change 的本地工作。已读取差异，后续仅在此基线上补 demo 兼容，不覆盖／重建该工作，不把它的验收计作本 change。
- 真实完成入口仍为 QuestCompleted(Q1)，发生在信箱／门口截图成功、交信结果合法提交后。独立街区入口自行开新轮，重载不应再额外 BeginNewGame；邮局沿用自身正常 S01 初始化。
- 信件查看在其他控制 lease 或当帧 InputConsumed 下会主动关闭；暂停和继续当帧均需避免走该取消路径。Q1 特写在普通门禁判断前响应 ESC／点击，需要优先暂停早退并消费恢复当帧输入。
- 老人回屋及其他角色演出存在 Time.realtimeSinceStartup 超时保护；暂停必须冻结／补偿这些期限，不能只把 Time.deltaTime 归零，否则长暂停后会误取消或提前关门。三个角色的 LateUpdate 在暂停时也需要保留原姿态。
- 已确认本地化目标为 Assets/Resources/Localization/en.json 与 zh.json。拟改现有文件：Assets/Scenes/CompactDistrict_dev.unity、Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs、DistrictDeliveryInspectionController.cs、Q1/Q1DeliveryController.cs、Q1/ProjectionistInteractionAnimation.cs、Q1/ConvenienceOwnerAnimation.cs、Q1/LaundryOwnerAnimation.cs，以及两份本地化 JSON；新增 demo 控制脚本与其 .meta，场景制作脚本如需要另列。
- 用户已明确授权本 change 所需 checkout 与新增文件登记。场景、Hub、信件检查、便利店／洗衣店动画和两份 JSON 已 open for edit；新 demo 控制脚本及 .meta 已 pending add。未提交改动。
- 源码已接入 demo 策略、暂停与输入拦截、动画超时补偿、真实完成后的 20 秒等待和统一场景操作。已在 Editor 保存暂停 Canvas、两个按钮、单一 EventSystem，并隐藏 Q2／Q3 卡片根。用户运行后脚本已导入；已补挂 CompactDistrictDemoController、全部六个场景引用及两个持久化按钮回调，demoEnabled=true、demoOnlyQ1=true、延时 20 秒，场景已保存。
- EN／ZH JSON 可解析，各有 5 个 demo key，无重复 key。用户运行后 Editor 中新脚本 MonoScript 与类型均已可用，代理未主动刷新或运行 Unity 编译，也未运行自动化测试或 Player 构建。只核对 Edit 模式引用、显隐与保存的配置，运行行为由用户手动验收。

- 已修复本次反馈：此前仅保存卡片 inactive，Hub 的 demoOnlyQ1=false 在运行刷新时重新显示三卡；现已保存 demoOnlyQ1=true，并由场景控制器管理启用／关闭后的策略。
- 实际新增：Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs 和 .meta（pending add）。实际修改：Assets/Scenes/CompactDistrict_dev.unity；Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs、DistrictDeliveryInspectionController.cs；Q1/Q1DeliveryController.cs、ProjectionistInteractionAnimation.cs、ConvenienceOwnerAnimation.cs、LaundryOwnerAnimation.cs；Assets/Resources/Localization/en.json、zh.json。本 change 的 8 份 OpenSpec 文件均保持 pending add。ProjectionistInteractionAnimation 的新增登记属于已有动画 change，本次只补暂停早退。无 delete、提交、PostOffice 修改、Build Settings 修改或 Package 升级。

- 用户运行反馈修复（2026-10-08）：正常回屋清理原先先 elder.SetActive(false)，触发 ProjectionistInteractionAnimation.OnDisable，在 hand_r 层级禁用过程中 SetParent 信件造成 Unity 错误。ReturnHomeThenClose 改为先 Release() 完成信件恢复，再隐藏老人，两步同帧无 yield；交信完成与 20 秒计时条件不变。其他 Q1 控制者退场／重置入口已为先 Release 再禁用。仅调整已 checkout 的 Q1DeliveryController.cs，未主动编译／运行测试。待用户复验：完整交信后离开门口让老人回屋，Console 不再出现该 SetParent 错误；重开再投递时信件显示正常。
