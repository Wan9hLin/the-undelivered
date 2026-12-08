# Street 第二章图片导览

Change：`add-street-chapter-two-intro`。Unity：6000.3.23f1。

## 故事与入口

Street 独立演示的 S05–S06 压缩叙事：Emilia 意外去世，约定的“下次”无法实现；Bodhi 回到空房，发现未投递的信，回想 Emilia 的话，决定今天带信出发。事故原因保持模糊。这采用用户指定的事故、葬礼与家中画面，与原 H4 医院 V06、25 秒 V07 留白和储物柜接手邮包有差异。本次没有实现原 H4 或 PostOffice→Street 正式主线连接，也不代表 Bodhi 已完成全部成长。

## 修改前盘点（2026-10-08）

- Street 场景已打开且无未保存改动；Q1 在 TestPlayer 上启用。Start 构建原 runtime；独立入口 RestartPrototype 开新局、装备包、设便条起始状态、复位玩家，然后进入任务。正式入口 EnterDistrictFromS06 沿用 S06 状态。F5 重开，F6 切换便条起始状态并重开。
- 原 Demo 的 Q1／Player／Hub／PauseContent／两个菜单按钮引用有效，按钮原事件为 RestartStreet／GoToPostOffice。原演示只展示 Q1，Q1 两张有效截图和完成 flag 齐备后等 20 秒返回 PostOffice。
- 原 Hub Canvas 排序 25，运行时 Q1 文字 45、检查器 65，暂停 Canvas 排序 200。场景有一个 EventSystem，无已保存 AudioSource；Q1 runtime 会创建敲门音源。
- Scene、Q1、Hub、en.json／zh.json 已 checkout；DemoController 已 pending add，包含既有本地实现。完整修改前文件与物件快照保存在本机 `%TEMP%/StreetChapterTwoIntro-20261008/`。其他活跃 change 的 NPC 动画、模型与门碰撞不属于本次修改。DistrictDoorTask 经用户已有 edit 授权 checkout，仅补接输入阻断。

## 字幕与时间轴

配置显式引用 p1、p2、p3、p5、p6、p7、p8，按文件编号播放。跳过无字幕黑屏 ch2-p4；p2 保留字幕，p6／p8 保留独立段落。

| 图片 | 区间 | 字幕 key | 中文 |
| --- | --- | --- | --- |
| p1 雨中事故 | 0–4.8 秒 | street.intro.ch2.p1 | 那个星期日，Emilia 在一场意外中离开了。 |
| p2 黑屏 | 4.8–8.8 秒 | street.intro.ch2.p2 | 我们约好的“下次”，再也没有到来。 |
| p3 葬礼 | 8.8–12.8 秒 | street.intro.ch2.p3 | 送别她以后，日子还在继续。 |
| p5 空房 | 12.8–18.4 秒 | street.intro.ch2.p5 | 回到家，对面的椅子空着。 |
| p6 持信 | 18.4–23.2 秒 | street.intro.ch2.p6 | 她留下的包里，还有几封没送到的信。 |
| p7 回忆 | 23.2–28.8 秒 | street.intro.ch2.p7 | 我想起她说：<br>“没有地址，不代表那里没有人。” |
| p8 持信 | 28.8–33.6 秒 | street.intro.ch2.p8 | 我把信收进她的包里。<br>这一次，今天就去。 |

33.6–34.6 秒清除字幕并渐隐图片和黑底；整段持续占用输入。当前语言沿用游戏设置，T 可切中英并即时更新当前字幕。英文见 en.json，中文见 zh.json；p7／p8 使用 JSON 换行。普通点击／按键不推进。

## 实际文件与职责

- 已新增 `Assets/Scripts/CompactDistrict/StreetChapterTwoIntroDefinition.cs`：七图、时长、字幕 key、淡入配置验证。
- 已新增 `Assets/Scripts/CompactDistrict/StreetChapterTwoIntroController.cs`：单一时间轴、控制租约、场景音量恢复、语言刷新、generation／serial 防旧回调。两份脚本 `.meta` 已由 Unity 自动导入生成。
- 已新增 `Assets/CompactDistrict/Intro/StreetChapterTwoIntro.asset` 和所需目录／资源 `.meta`：七图顺序、4.8／4／4／5.6／4.8／5.6／4.8 秒、1 秒淡入的显式配置，总长 34.6 秒。
- 已通过 Unity Editor 保存 `Assets/Scenes/CompactDistrict_dev.unity`：导览 Canvas、黑底、图片、字幕与 Q1 入口引用；原演示任务卡保存为仅 Q1。
- 修改 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`：初始化后延期玩法入口、每次重开重播、隐藏文字和导航、完成／失败恢复只回接原入口一次。
- 修改 `Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs`：集中输入判定包含导览，独立菜单判定保留 ESC 和开发重开。
- 修改 `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs`：逐帧隐藏任务卡。
- 修改 `Assets/Scripts/CompactDistrict/DistrictDoorTask.cs`：Q2／Q3 绕过 Gate 的检查器／门状态更新也等待导览。原检查器的 Demo 判定自动覆盖导览，无需改其文件。
- 修改 `Assets/Resources/Localization/en.json`、`zh.json`：各新增七个 key，原有文本保持。
- 新增本文，更新 change 的 tasks.md。八张原图及 `.meta` 原样复用。

## 生命周期与回退

有效入口 Preparing→Playing→Revealing→Completed；验证失败使用 Failed 回接原玩法。场景离开、会话重置、Q1／导览对象禁用取消旧播放，不回接旧入口。每次重开重新取得控制租约，无永久“已观看”flag。原便条、信箱、截图和三信完成状态仍由既有任务处理。

导览仅保存／恢复本场景 AudioSource.volume，含后创建／未激活音源；不改变全局 AudioListener.pause。原菜单维持独立暂停租约和光标；时钟使用 deltaTime，暂停冻结，恢复仍有导览占用。作者回退开关为 Intro Enabled，关闭后直接恢复原玩法；正常交付开启。

## Unity Editor 手动验收（待用户执行）

1. 打开 Street 按 Play：第一帧 p1，p1→p2→p3→p5→p6→p7→p8 播放，p3 后直接进入 p5；33.6 秒后淡入，约 34.6 秒回接原便条／玩法。无便条、Hub、导航或对白提前闪露。
2. 期间 WASD、鼠标、E、1／2／3、点击不能操作玩法或推进图片。T 切中英不重置当前段；核对 16:9、4:3 完整图片及最多两行字幕。
3. p2、p7、淡入中 ESC 等十秒再恢复：菜单在导览上方，计时冻结，恢复续播且仍阻断玩法。
4. 导览中与玩法中分别重开 Street，均重播 p1。导览中返回 PostOffice，再进 Street：无遮罩／静音／暂停残留。
5. 临时清空一张图或必要 UI／Owner 引用再 Play：日志指出字段，释放遮罩与输入锁、回接原入口；恢复配置。F5／F6 重开验证旧完成不解除新导览。
6. 完成原 Q1 信箱／投递，仍只展示 Q1、等原 20 秒返回。完整三信模式另验自由顺序；未测则记录未验证。

没有主动执行 Play、自动化测试或 Player 构建。静态与非 Play 场景检查不替代上述验收；tasks 5.1–5.3 待用户实测后勾选。

## 配置与验证记录

中英 JSON 可解析，分别新增七个 key；与修改前快照逐条对比，原有文本全部保持。源码对照核对了单次交接、generation／serial 失效、独立租约释放、退出帧阻断和 HUD 仅恢复自身隐藏状态；没有启动编译或 Play。

用户自行切回 Unity 后，新脚本已自动导入；代理未触发项目编译。八图配置和新脚本 `.meta` 已交付，各图片 GUID 独立，重复画面未去重。

### 2026-10-09 收尾记录

- Perforce 登录恢复。导览脚本、资源、图片与场景主体已在当前 depot 版本；收尾前重新核对 Scene 和 tasks 状态，并沿用用户 edit 授权 checkout。
- 场景已有 `StreetChapterTwoIntroCanvas`（排序 100），`IntroContent/BlackBackground`、`Picture`、`SubtitlePanel/Subtitle`；暂停 Canvas 排序 200，原 Hub 排序 25。导览启用，七项引用均有效，Q1 的 Chapter Two Intro 指向同一控制器。
- 八图路径为 `Assets/Resources/PreviewPics/ch2-p1.png`–`ch2-p8.png`，各独立引用，默认 45 秒图片加 1 秒淡入，配置验证未发现缺失。p4 无 key，p7／p8 有明确换行。
- 原始 PNG 尺寸均为 1672×941；既有 NPOT 导入生成 2048×1024 纹理。配置存储原图比例 1.77683318，RawImage 按此比例 FitInParent，保持完整画面与黑边。没有修改原图或导入设置。
- 字幕引用 `Assets/Fonts/NotoSansSC-S1-Dynamic.asset`，底部面板有内边距与对比底色。TMP 的 maxVisibleLines 不随场景序列化，控制器在每次字幕刷新时设置为 2；重新加载后也沿用此限制。实际字形／换行仍待 Play 验收。
- 原 Demo 的退出 Play 清理会暂时展开三张任务卡；本次通过 Editor 将保存状态恢复为 DemoEnabled 对应的仅 Q1。Q1 卡片仍由原 VerticalLayoutGroup 驱动，非 Play 实际尺寸为 350×86；Unity 保存时将其受驱动的坐标／尺寸序列化为默认值，未改变 LayoutGroup 或卡片布局设置。未改原 Demo 的任务范围、20 秒延迟或菜单事件。
- 场景保存完成且没有未保存改动。本次收尾以当前已提交版本为基准核对记录，不回退用户后来提交的内容；街道几何、NPC 与门碰撞未被收尾修改。
- 语言表可解析，本次七个中英文 key 按 design 核对。实施开始时已确认原文本保持；当前其他剧情文本已有后续更新，本次不修改或回退。
- 未主动运行项目编译、Play、自动化测试或 Player 构建。曾观察到用户自行进入 Play，随后为保存最终配置退出；没有据此把完整手动验收标为通过。
- 实施项已完成，OpenSpec 5.1–5.3 三项手动验收仍未勾选，change 不归档。本文仍是未跟踪的新文件，需用户审核后 Mark for Add；本次只获 edit 授权，未代为提交。

本次剩余待提交修改：Street 场景保存状态、导览控制器两行限制、change 的 tasks.md；新增交接文件为本文。其余主体文件已经位于当前 Perforce 版本。

### 2026-10-09 节奏调整

- 按用户要求从播放配置移除 ch2-p4，保留原图文件。七图顺序为 p1、p2、p3、p5、p6、p7、p8。
- 每图停留时长改为原来的 80%：4.8、4、4、5.6、4.8、5.6、4.8 秒，共 33.6 秒；最终过渡保持 1 秒，总长 34.6 秒。
- 配置类型校验改为七图及其原文件编号／字幕 key；控制器仍按配置累计时间播放，无需修改。Inspector 的 Element 0–6 依次对应上述七图。
- 已通过 Unity Editor 保存配置，未主动刷新／编译或运行 Play；待用户等待脚本自动导入后验证正常播放及重开重播。先前收尾记录中的八图／46 秒为历史版本。
