## Context

动机、用户已确认的入口与原剧情差异见 [proposal.md](proposal.md)；行为契约见 [street-chapter-two-intro/spec.md](specs/street-chapter-two-intro/spec.md)。Unity 为 6000.3.23f1，现有素材已在 `Assets/Resources/PreviewPics/`，八张 PNG 和 `.meta` 可直接引用。

当前 `Q1DeliveryController.Start` 构建运行时对象后，独立开发入口调用 `RestartPrototype` 开新局、装备包，随后 `EnterCurrentSession` 可能马上打开未读 Q1 便条。`PlayerControlGate` 在会话重置时清空租约，因此不能只在 Start 随意挂一张图来遮住已经开始的任务。

`CompactDistrictDemoController` 提供 ESC 暂停、重载 Street 和返回 PostOffice，并仅在该场景的演示模式下显示 Q1、完成后等待 20 秒返回办公室。`DistrictDeliveryHub.LateUpdate` 每帧重新计算可见性，仅检查现有检查器和 `SharedSequencePresenter` 的播放状态。后者按单张图片／均分字幕工作，而且每段结束释放输入／HUD；直接串八次会造成段间泄漏控制与 HUD 的风险。

## Goals / Non-Goals

**Goals:**
- 在 Street 自身拥有导览生命周期，以一条持续的控制占用覆盖七图和淡入，并明确延迟玩法启动。
- 提供可审核的完整字幕、图片映射、时间轴与 Editor 手动验法，重开不受“已看过”状态影响。
- 最小接入现有 Q1 初始化、演示暂停和 Hub 可见性，保留会话状态与任务判定的权威来源。

**Non-Goals:**
- 不接 PostOffice 第一章出口，不实现原 H4 的储物柜、V06／V07 视频，不改三信任务规则。
- 不生成 MP4、重绘原图、添加动态角色、音乐、配音、字幕设置页、跳过按钮或新的场景／检查点系统。
- 不升级 Unity／Package，也不改变 Build Settings 或运行 Player 构建。

## Decisions

### 1. 采用场景拥有的静帧序列

新增 `StreetChapterTwoIntroController`、`StreetChapterTwoIntroDefinition` 和对应资源／`.meta`，计划位置为 `Assets/Scripts/CompactDistrict/`、`Assets/CompactDistrict/Intro/`。配置显式引用七个 Texture2D（按 p1、p2、p3、p5、p6、p7、p8，跳过 p4）、持续时间、字幕 key 和 1 秒最终过渡；保留图片的原路径／GUID。用 uGUI RawImage、黑色背景、CanvasGroup、TMP 字幕显示，不创建媒体编码依赖。

选择独立序列所有者而非串八次 `SharedSequencePresenter.Play`，是为了不在每段边界恢复输入／HUD，也不改变已用于 S01／H3 的均分字幕和接缝行为。借用现有输入租约与本地化服务，不复制公共会话或背包。

新 UI 作为 Street 场景中的已保存子层挂载；图片层高于普通 HUD，暂停菜单高于图片层。不以全局极高排序盖住暂停菜单。RawImage 保持完整原图比例，按视口 letterbox／pillarbox，字幕底部安全区按分辨率缩放、最多两行。中文使用项目已有 CJK 字体／回退配置，实际字形在手动验收中核对。

### 2. 确定图片、字幕及时间轴

序列 ID 使用 `STREET_CH2_INTRO`，字幕新 key 使用 `street.intro.ch2.pN`。下面是本提案的字幕基准；p4 不参与播放，原素材保留。保持现有英文默认、中文可切换规则。

| 段落 | 时间／持续 | 图片内容 | 中文字幕 | 英文字幕 |
| --- | --- | --- | --- | --- |
| p1 | 0–4.8s／4.8s | 雨中事故 | 那个星期日，Emilia 在一场意外中离开了。 | That Sunday, Emilia died in an accident. |
| p2 | 4.8–8.8s／4s | 黑屏 | 我们约好的“下次”，再也没有到来。 | The “next time” we promised never came. |
| p3 | 8.8–12.8s／4s | 葬礼 | 送别她以后，日子还在继续。 | After we said goodbye, the days went on. |
| p5 | 12.8–18.4s／5.6s | 家里的空椅子 | 回到家，对面的椅子空着。 | Back home, the chair across from me was empty. |
| p6 | 18.4–23.2s／4.8s | 手持信件 | 她留下的包里，还有几封没送到的信。 | In the bag she left behind, there were still letters to deliver. |
| p7 | 23.2–28.8s／5.6s | Emilia 手持信件的回忆 | 我想起她说：<br>“没有地址，不代表那里没有人。” | I remembered her words:<br>“No address doesn't mean there's no one there.” |
| p8 | 28.8–33.6s／4.8s | 回到手持信件 | 我把信收进她的包里。<br>这一次，今天就去。 | I put the letters into her bag.<br>This time, I would go today. |

将 `<br>` 作为编辑表中的预期换行，运行时 JSON 使用真实换行。所有字幕显示在各自整段内；段间清除前句，不用点击推进或打字效果。时间区间左闭右开，33.6 秒后字幕清除、图片／黑底用约 1 秒渐隐，34.6 秒交回控制。按用户要求跳过无字幕黑屏 p4；p2 保留字幕；p6 和 p8 虽是相同图片，也各有独立 key 和时间。

时长是可调的初始制作参数，按用户要求缩短至原来的 80%，正常目标为约 34.6 秒，不包含暂停。首版使用静音导览：暂时压低／暂停 Street 背景 AudioSource，正常结束恢复先前状态；不使用全局 `AudioListener.pause` 作为导览静音方式，以免与演示暂停冲突。不得中途恢复 Street 环境声；淡入期间可平缓恢复。具体 AudioSource 的原播放／音量状态由本地所有者保存和释放。

### 3. 在任务入口处等待导览，不只遮挡画面

状态为 `Preparing → Playing(p1,p2,p3,p5,p6,p7,p8) → Revealing → Completed`；另有 `Cancelled`／`Failed`，暂停为冻结当前状态。入口和每次重开都不检查永久“已观看”标志。

Q1 仍构建原有 runtime、完成独立新局／原来的包装备初始化。把 `EnterCurrentSession` 的玩法启动分支在导览启用时延期，等导览正常结束再执行一次；`RestartPrototype` 与重启订阅也经过该延期入口。`OnEnable` 不因为重启配置阶段而重复起播。导览在原入口最后一次新局重置之后取得租约，并于首个可见帧前准备 p1；必要时先保持一个黑色准备遮罩，确保没有一帧 Street／便条闪露。禁止用关闭整个 Player 或 Q1 根物件的方法等待，因为它们的初始化／暂停菜单依赖仍需可用。

每次播放记录场景实例、递增播放 serial 与初始化后的 session generation；重复请求、被取消的协程、旧会话的完成均不得再次交接。新局重置会清空控制租约，因此旧播放先取消，由新的有效入口在重置后重新获得租约。

正常完成只调用一次延迟的原玩法入口：便条仍按原未读状态决定是否出现，不能因看到 p6／p7 而自动写成已读。不伪造任何 Q1／Q2／Q3 完成或截图；既有独立入口是否已装备包仍由原入口决定，正式同局进入时沿用现有 S06 包／信件状态。

### 4. 输入、HUD 与暂停使用同一持续播放状态

导览获得 `PlayerControlGate` 的 `All` 占用，直至最终淡入结束；结束帧调用既有输入消费，恢复相机和光标原策略，不触碰别人的租约。暂停另有 `Free` 光标租约，结束暂停只释放暂停自己的租约，导览租约仍有效。

对 `CompactDistrictDemoController.BlocksInputFor` 或调用者添加场景内导览阻断条件，使绕开控制 Gate 的 E／数字键检查也无法触发。保留 ESC 处理在 gameplay block 判定之前，导览不吞掉 ESC。导览使用受 `Time.timeScale` 控制的累计时钟，必要时同时读取演示 `IsPaused`；不使用会在暂停时继续消耗的 unscaled 等待。

Hub 的 `UpdateVisibility` 增加场景导览正在播放／准备／淡入的条件，避免只设置一次 alpha 被 LateUpdate 改回。Q1 的准星、导航和文本层也受入口延期或显式导览条件控制。暂停菜单不计入普通 HUD 隐藏对象，播放中必须可点击重开和返回。

用户菜单重开沿用 Scene Reload，每次加载自动启动新导览；既有 F5／F6 新局开发入口同样取消旧播放、重置后从 p1 开始，以防新局之后从原图中段继续。回 PostOffice 只取消，不调用 Street 玩法入口。非演示模式不新增菜单或改变 Q1–Q3 自由顺序；同样的导览完成后按原配置进入玩法。

### 5. 缺失资源与异常降级

开始前验证七张引用、时长、七个字幕 key、目标 scene 归属、控制／显示引用。失效时记录具体资源或字段名，取消并释放本次 UI、输入、声音状态，明确以失败路径调用原入口一次，避免锁死；不发布正常完成事件。失败标记阻止同一入口每帧反复尝试。长帧跨越多个段落用绝对累计时钟计算有效段落，不产生多个完成回调。

## Risks / Trade-offs

- [Q1 Start 开新局清除导览租约] → 导览从原初始化后的显式入口开始，记录 generation，异常重置取消旧所有者。
- [Hub 每帧自动恢复或未读便条提前打开] → 改可见性条件并延迟 `EnterCurrentSession`，不能只用遮罩隐藏。
- [暂停盖在图片下或继续走时钟] → 核对 Canvas 层级、保留 ESC 路径并用 scaled clock；在 p2、p7 和淡入阶段手动暂停。
- [演示只展示 Q1，叙事提及多封信] → 保留原模式范围，字幕不承诺当前试玩必须完成三信；完整模式仍沿用原三信状态。
- [新图片明显展示事故／葬礼、短字幕空房与原 H4 不同] → proposal 明确为用户指定的独立 Street 压缩版本，保留事故因果模糊，未来正式主线另外解决重复。
- [中文或窄画幅字幕缺字／裁切] → 用已有 CJK 支持及两行安全区域，中英、16:9／4:3 均手动核对。

## Migration Plan

实施时先确认目标现有文件 checkout，保留场景中用户修改；新增配置／控制器和本地化 key，再通过 Unity Editor 保存导览 UI 和入口引用，不能手改 Unity Scene YAML。导览异常有原入口降级路径。回退时通过独立导览启用配置恢复旧入口，保留已提供的图片与原场景美术；移除接线由后续明确回退请求处理。

本次只新增规划文件。实施后按 tasks.md 给用户 Editor 手动验收与文件清单；不主动执行 Unity 编译、自动化测试或 Player 构建。
