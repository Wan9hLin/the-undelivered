## Context

动机见 [proposal.md](proposal.md)。项目版本为 Unity 6000.3.23f1，沿用现有街区、会话与字幕架构。

- `DistrictDeliveryHub.ClickEntryNext` 在校验有效点击后由 Waiting 进入 Docking；默认停靠约 0.6 秒后才调用 `entryFinished`。现有回调不能准确代表用户指定的计时起点。
- `Q1DeliveryController.EnterCurrentSession`／`ResumeCurrentSession` 负责导览和 Hub 交接；`EnterSearchOrDoor` 会多次重置 `searchElapsed`，该时间仅服务既有轻微导航提示。
- 洗衣店自动就位后才播放实际对白，完整对白完成才写 `GameSessionState.Q1TalkedLaundry`。该完成标志不能单独表示“已经开始讲过话”。
- 已有 `SubtitlePresenter`、`DialogueSequencePlayer`、街区暂停判断、Q1／Q2 输入占用以及 session generation／入口序号。共用字幕支持独白不带 Next，且旧 owner 的清理不得擦除新 owner。
- 设计符合 GameDesign §4 S06／Q1、DevPlan §1–3 K2 和 04b S06／Q1 必要路线；本功能只提供第一站建议，不改变八句问路、便利店、有效坏信箱及公寓入口门槛。

## Goals / Non-Goals

**Goals:**

- 将点击起点、未暂停计时、提醒消费和实际交谈分开，保证长时间停留、取消对话和重开后的行为可解释。
- 用街区已有字幕和输入所有权实现可让出的独白，避免增加一套 UI 或轮询查找场景对象。

**Non-Goals:**

- 不引入持久化存档／通用提醒框架，不更改全局对白推进策略或正式 S05／S06 同局接缝。
- 不改原 60 秒洗衣店轻微标记、搜索计时、任务顺序、截图、NPC 动画与场景美术。

## Decisions

### 1. 在有效点击分支发出单次章节开始通知

在 Hub 的合法 `ClickEntryNext` 分支，从 Waiting 切换至 Docking 后同步通知 Q1 所属的当前入口。采用具名事件，由 Q1 在当前绑定周期订阅／解除；Q1 结合 `entrySerial`、`sessionGeneration`、场景和入口存活状态验证通知并只启动一次。

这保留原按钮防持键、暂停、消费帧和无效点击检查。正常 docking 结束调用 `CancelEntry` 只是 Hub 收尾，不能误当作章节取消并清掉已经启动的计时。缺失 Hub 或失败回退没有合法点击时不启动提醒。

备选：使用 `FinishEntry` 会晚约 0.6 秒；场景加载、导览结束或 `Start` 会把等待计入；直接观察 `IsEntryBusy` 无法区分正常点击与取消／异常。因此使用明确的有效点击通知。

### 2. Q1 持有入口范围的小状态，不复用搜索计时

在 Q1 内维护未启动、计时中、待显示、已消费／抑制等少量状态、累计时长及 `laundryConversationStarted`。阈值默认 240 秒、显示时长默认 6 秒，作为可调序列化参数；`elapsed > threshold` 才进入待显示。

有效 Next 后使用 `Time.deltaTime` 累加，先检查现有 `CompactDistrictDemoController.PausedFor` 和 `Time.timeScale`。计时更新放在读信、Q2／Q1 普通繁忙和 Hub 动画的提前返回之前，暂停及生命周期失效则不推进。不使用限制为 0.1 秒的帧时长或搜索阶段累计，以免长帧、读信和状态往返丢失时间。

提醒状态随当前 CH2 入口存活，不加入业务线索表，也不要求修改存档。`EnterSearchOrDoor`、查看 1／2 和 Q2 执行不清零；新入口、重开、禁用或章节退出统一使旧 token 失效。

备选：复用 `searchElapsed` 会因正常问路收尾／重试清零；只在 Searching 累计会漏掉读信与 Q2；真实墙钟会把暂停计入。

### 3. 区分首句出现和整段问路完成

在当前洗衣店对白真正呈现首句的局部路径记录 `laundryConversationStarted`，优先复用 Q1 现有文本呈现回调并检查洗衣店 attempt／generation。不能在 E 输入或 `BeginConversation` 自动就位开始时提前记下，也不提前写 `Q1TalkedLaundry`。

实际首句出现后终止本轮尚未显示的提醒；即使对白随后取消也保留该抑制记录。已有 `Q1TalkedLaundry` 或 `Q1Complete` 同样抑制提醒。进入和实际显示前都复查，并让洗衣店交谈在同帧竞争中优先。

备选：只检查完整问路标志会在交谈已开始后错误提醒；首次按 E 就抑制会把自动就位失败当成已经讲过话。原完整问路提交条件保持。

### 4. 超时只排一个请求，空闲时复用独白呈现

待显示状态每帧判断现有忙碌条件：导览／Hub、暂停、Q1／Q2 对话和演出、读信、截图预览、完成提示、章节退出与外部控制占用。繁忙只延后，恢复空闲后先复查交谈／完成／入口有效性。Q2 用时计入，但 Q2 的任何字幕与动作均不被取消或推进。

用已有独白路径显示一个 `DialogueLine`，明确不传 NPC Next 输入，不获取移动／环顾控制租约，不修改镜头。为此次提醒使用独立 request owner，并在首次实际显示时标记已消费；显示途中开始正常交互则只取消自己的提醒，已消费状态防止补播。局部清理保留 presenter 的 owner／revision 检查，不以全局 ClearAll 擦除新剧情。

备选：超时立即播放会打断 Q2；独立覆盖 Canvas 会制造字幕叠层、字体和生命周期维护；使用 NPC 对话路径的 Next 模式会增加本需求没有要求的交互。

### 5. 文本与呈现参数沿用现有本地化

新增 `DLG_Q1_LAUNDRY_REMINDER` 到 `zh.json`／`en.json`，沿用 Me 色彩与独白字体。中文可见文本严格为 `Me：或许我应该找central theater附近，那个站在Laundry外面的女士问问看。`；英文建议为 `Me: Maybe I should ask the lady standing outside the laundry near the Central Theatre.`，作为等义翻译而非新增剧情。

默认 6 秒按未暂停时间自动结束，语言切换只刷新文本，不重开时间或改变一次性状态。沿用既有英文回退和独白排版，手动检查完整中文、英文与常用画幅可读性。

### 6. 统一取消与入口隔离

接入现有重开／session reset、场景退出、S07、OnDisable／OnDestroy 清理：使入口 token 无效，停止自有播放及待显示状态，解除 Hub 通知订阅。回调检查 generation、入口序号和场景后再写状态；避免旧计时在新 Hub 或 PostOffice 显示。

若对象重新启用，通过新的合法 Hub 入口重新绑定；不能因 `OnEnable` 自动开始计时。新游戏清除既有业务状态后，本提醒仍等待新的有效 Next。

## Risks / Trade-offs

- [每帧更新的现有提前返回漏算时间] → 把计时与呈现资格分开，计时在普通繁忙提前返回前推进，暂停检查仍优先；手动覆盖读信和 Q2 跨阈值。
- [同帧 E 交谈与提醒竞争] → 本帧正式交互优先，首句呈现即抑制；提醒显示前再次检查当前控制占用。
- [提醒旧延迟清理误擦新对白] → 使用现有 owner／revision 清理并在中断时使局部 token 失效，不更改共用字幕契约。
- [默认时长不适合目标画幅／语言] → 保持可调 6 秒并在 Editor 中检查；中文用户原句保持，英文可在不改变剧情含义前提下润色。
- [原 60 秒标记提示早于新字幕] → 两者并存；本 change 只增加 240 秒独白，不擅自替换既有提示。

## Migration Plan

实现优先仅修改 Hub／Q1 两份脚本和两份语言 JSON，使用代码现有引用接线；需要保存默认参数时才调整 `CompactDistrict_dev.unity`。不新增资源、共用状态 ID 或 Package。交付实际文件清单与 Unity Editor 手动验收说明；如需撤销功能，移除本地通知订阅、提醒状态／播放及对应新文本，既有路线继续使用原实现。
