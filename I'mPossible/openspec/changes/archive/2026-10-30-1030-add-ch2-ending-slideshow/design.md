## Context

动机与经用户确认的演示范围见 proposal.md。当前工程使用 Unity 6000.3.23f1、uGUI／TMP、现有 JSON 本地化和 PlayerControlGate。

`Q1DeliveryController.UpdateExitTransition` 已在 `ReadyForS07` 成立、成功提示关闭且街区可用时累计 5 秒，然后持有全通道 lease、淡出约 0.6 秒并永久显示 `pending`。`DistrictDeliveryHandoff` 另负责原有单次 S07 通知，不能因添加图片再发送一次。场景的 `demoEnabled: 0` 为完整模式，`devMode: 1` 只跳过开场。

现有 `StreetChapterTwoIntroController` 支持自动计时、松开后新按左键切下一张、两行本地化字幕、画幅适配、场景音量保存／静默和取消。其 definition 强校验七张 `ch2-p1/2/3/5/6/7/8` 及专用 key，完成回调进入街区 Hub，不能直接把十张结尾塞入该资产。主规格中仍有旧点击不快进和 ESC 暂停的历史文字；实际代码与较新的街区菜单合同使用左键切图和 Tab 暂停，本 change 按当前实际行为拟定结尾，不顺带改写 intro 规格。

## Goals / Non-Goals

**Goals:** 建立与 intro 一致且独立的结尾呈现，准确持有出口控制权，最后显示黑底居中的 thank-you 文字，保留手动 Tab 菜单；逐图数据可在 Inspector 检查，十组 EN／ZH 可审核。

**Non-Goals:** 正式 S07–S10 主线的交互、V09 截图映射、第三章行为分支、第五篮、办公室新剧情、原图重绘／去字、音频制作和通用过场框架重构。本次与相机／准星 change 仅做可见性接缝检查，不代勾其未完成验收。

## Decisions

### 1. 独立结尾数据与播放器，小范围接入当前出口

建议新增 `StreetChapterTwoEndingDefinition`、`StreetChapterTwoEndingController` 与 `Assets/CompactDistrict/Ending/StreetChapterTwoEnding.asset`。直接引用十张现有 Texture2D，以显式数组保存 image、原始 aspectRatio、seconds、subtitleKey；校验恰有 102–111 十项，次序、key、正有限时长及本地化齐全。不要依赖目录枚举或导入后可能缩放过的尺寸推算原图比例。

使用独立 definition 可保留 intro 的七图合同；避免为了十图结尾扩展其特定校验、静态入口和完成回调。呈现样式及输入、取消模式参照现有 intro；仅抽取确有必要且不会扩大影响范围的样式辅助，不进行公共播放器重构。

保存独立的结尾 Canvas／Content、RawImage、AspectRatioFitter、TMP 与字幕背景，Overlay order 100、暂停 order 200，所有图文不捕获 UI raycast；按 intro 现有 CanvasScaler、字体、材质、参考字号、颜色、安全区和两行布局复制。实施前从场景实际对象读取这些值，不猜造新样式。读取原图尺寸并按 FitInParent 保留完整图片，黑边适配。使用现有中文 fallback 和字体管理路径；字幕不得因 maxVisibleLines 而被截掉第三行，需实测并以合理断行／现有适配修正。

### 2. 原出口负责门槛与淡出，结尾负责图片及终态

状态链：`Idle → Waiting（既有 Q1）→ Fading（既有 Q1）→ Playing 102…111 → Completed 黑底 thank-you`，Tab 可手动打开／关闭现有 Pause。另有 `Cancelled` 与 `Failed`。Q1-only Demo 完全走原分支；DevMode 不能成为结尾跳过条件。

淡出结束后由 Q1 发起结尾一次。新播放器取得 lease 并确认首帧 102 已就绪后，再撤掉旧黑幕、移交旧出口 lease；过渡帧不闪露街区、不出现输入空窗。Q1 记录本局已交接，不能在新播放器开始后重新显示黑幕或累计第二次等待；取消／重开清理该本局记录。原 `FLAG_DISTRICT_EXIT_NOTIFIED`／S07 事件保持，只扩展 pending 的呈现消费者，不把“图片已看完”当作正式 S08／S09／S10 完成。

结尾沿用 gate 阻断全部世界通道，隐藏旧字幕／准星／Hub／导航等，注意有些 HUD 更新或读信入口依赖 intro 特定静态阻断；必要时把结尾的只读阻断状态加入其现有呈现可用条件，而不是伪装 intro 正在播放。Q1 黑幕拥有者和新 controller 的生命周期须各自明确，避免两个同排序黑幕互盖。

### 3. 十图文案与默认时长

表内 `<br>` 表示本地化字符串中的实际换行 `\n`；key 完整前缀为 `street.ending.ch2.`。英文与中文均为本次新增拟稿，语气承接 intro；中文姓名沿用现有 Latin 命名。默认秒数以两种语言的阅读量设定，合计 **63 秒**。加上出口原有 5 秒等待及约 0.6 秒淡出，自动观看约 **68.6 秒**，不含任务成功提示和暂停。

| 图片／key 后缀 | 画面与剧情节点 | 秒 | ZH | EN |
| --- | --- | ---: | --- | --- |
| 102／p102 | 手持蓝屋信抵达码头；承接 S07 的最后信件 | 6 | 包里只剩下最后一封信。<br>我带着它，来到去往蓝屋的码头。 | One letter remained in the bag.<br>I took it to the ferry for the blue house. |
| 103／p103 | Noah 向站务员问路；S08 NOTICE | 6 | 一个女孩攥着信，向站务员问路。<br>他没能帮上忙。 | A girl clutched a letter and asked a station worker for directions.<br>He couldn't help her. |
| 104／p104 | Noah 转向 Bodhi；S08 LISTEN 开始 | 5 | 她叫 Noah，想去南站。<br>“六号电车。”我回答。 | Her name was Noah. She needed to reach the south bus terminal.<br>“The number six tram,” I said. |
| 105／p105 | 母亲／巴士／时间气泡与信封；S08 听完真实需要 | 8 | “可今天停运了。妈妈的巴士快走了。<br>这封信，我必须亲手交给她。” | “But it isn't running today. Mom's bus leaves soon.<br>I have to give her this letter myself.” |
| 106／p106 | 手表与本季最后渡轮告示；S08 船的代价 | 6 | 广播催促着登船。<br>这是今年去往防波堤的最后一班船。 | The boarding announcement called me back.<br>This was the year's last ferry to the breakwater. |
| 107／p107 | 蓝屋信与女孩同画面；S08 “去吧” | 6 | “去吧。你的船。”<br>女孩还站在原地，抱着那封信。 | “Go. Your ferry.”<br>She stood there, still holding her letter. |
| 108／p108 | 原图内嵌选择卡；本演示固定叙述停下 | 5 | 我看了看手里的信，又看了看她。<br>这一次，我停了下来。 | I looked at my letter, then back at her.<br>This time, I stopped. |
| 109／p109 | 陪女孩沿街去车站；S08 A 路汇入 S09 | 6 | “我知道路。”<br>我陪她朝南站走去。 | “I know the way.”<br>I walked with her to the south bus terminal. |
| 110／p110 | 车旁母女会合；S09 亲手交信 | 6 | 她赶上了妈妈的巴士，<br>把信亲手交到了她手里。 | She reached her mother before the bus left<br>and put the letter into her hands herself. |
| 111／p111 | 感谢与错过渡轮的对话；S09 回答 | 9 | 她问我，为什么愿意帮她。<br>“因为你就在这里。” | She asked why I had helped her.<br>“Because you're here.” |

111 原图已含感谢、道歉与“It's okay!”气泡；叠加字幕承接其后的 S09“为什么帮我”对白，不把画面外新事件加入叙述。没有蓝屋信送达或第五篮画面，不追加“好结局”或成长旁白。111 结束后按用户追加要求显示纯黑 thank-you 片尾，不额外解释剧情。S10 的“停手听人说话”仅作为语气依据，不假定尾声已经发生。

原图的 108 英文按钮文字与 111 气泡属于图片，ZH 模式只翻译新增字幕，不承诺翻译像素内容。字幕底部背景延续 intro，对 108 选项和 111 气泡的遮挡需在实际画幅检查；优先确保新增字幕与原图重要内容都可读，通过已有安全区内的合理布局适配，不裁图或重绘。

### 4. 左键、暂停和完成菜单的所有权

Playing 中用 scaled deltaTime；每张切换后取消 clickArmed，先检测松开再接受新的 leftButton 按下。切图帧消费 gate 输入；暂停、Tab／Esc 同帧或其他阻断所有者期间不切图。108 使用同一全屏切图规则，不解析画中按钮。WASD／E／数字键不会推进图片或世界。

`CompactDistrictDemoController` 的公开菜单入口仍供 Failed 恢复使用；正常 Completed 不再自动请求 Pause。完成时保留结尾 lease、黑色背景和静音，隐藏 Picture、Subtitle 与字幕底板；在 content 下创建并复用单个独立 TMP 片尾文字，内容固定为用户指定的英文 `Thank you for playing!`，白色、全屏区域中央对齐、默认参考字号 60（Inspector 的 Thank You Font Size 可调），窄窗口可自动缩小，非交互。Tab 手动开／关现有菜单，关菜单后仍是 thank-you 黑屏。取消时隐藏片尾文字，下次 ShowCard 恢复图片与字幕，语言切换只在 Playing 刷新逐图字幕。111 后没有恢复 Hub 或世界的 reveal。

### 5. 异常和取消

按用户最新追加要求，Completed 致谢屏继续处理左键退出：ShowThankYou 清除 clickArmed，必须在致谢屏看到左键松开后再接收新的按下；菜单暂停、输入消费或其他 lease 期间不接受退出，恢复帧也不接受残留点击。用 quitRequested 防止重复请求，Editor 分支只停止 Play，Player 分支调用 Application.Quit；Cancel 重置此状态，不主动关闭当前用户的 Editor 会话。

用场景、session generation 和播放 serial 检查每次回调；RunResetting、OnDisable、离场取消无正常完成回调。仅恢复自身保存且仍拥有的音频／控制状态，不解除暂停菜单或其他呈现持有的 lease。结束期间场景音源静默（参照 intro 逐源保存音量），不创建新 AudioSource，也不使用会污染其他场景的永久 AudioListener 状态。

预校验图片／key／UI／owner 后开始播放。错误保留已获得的真实任务结果，不显示正常完成；给出明确资源诊断，撤去无效结尾显示，调用可用的原有菜单入口，必要时显示旧黑幕作为错误背景。即使新结尾 controller 缺失，Q1 的发起端也必须能直接打开现有菜单，不依赖已经失效的 controller 执行恢复；不为防守性处理扩展新菜单系统。菜单根本引用亦缺失时清理本段和出口占用，恢复安全的现有街区状态并报错，避免永久输入锁。

## Risks / Trade-offs

- [静态画面有选择按钮，但没有分支] → 用户已确认作为演示结尾；108 按普通卡片自动播放，任何左键均只切一张，不创建透明按钮。
- [夕阳画面、106 的 9:00 与正式早晨时间线冲突] → 原图保留，字幕不添加 8:32／8:55／9:00 的精确时间；本段不计作正式 K4／K5／H5 验收，主设计不回写。
- [保留两行字体时英文长句可能换成三行] → 场景内按 intro 实际布局验收全部 EN／ZH；调整合理换行与同体系适配，不能用隐藏第三行掩盖问题。
- [Q1 出口、intro、暂停与新播放器分别持有状态] → 按明确交接持有 lease，消费交接帧，独立 serial／generation 失效保护，并手测淡出／切图／结束／重开四种边界。
- [源图较大] → 仅引用已有导入 Texture2D，不复制图片、改全局导入设置或加载额外高清副本；后续实际性能问题再单独调整。
- [需要修改尚未 checkout 的文件] → 2026-10-30 只读查询显示 `CompactDistrictDemoController.cs` 尚无 action；Q1、en／zh 和 dev scene 已为 edit。apply 时重新核对所有既有目标及 tasks.md；未 checkout 的目标先列清单等待用户处理或明确 checkout 授权，不能强制覆盖。此次 propose 仅新增规划文件，不要求这些实施目标现在 checkout。

## Migration Plan

实施前重读当前代码与场景，核对既有本地修改和 checkout；新增定义／播放器／文案后，通过 Editor／Unity CLI 保存专用 Canvas 和十图资产绑定，重新检查场景中的引用、重复对象与所有权。仅在完整模式出口启用新结尾；保留 Q1-only 分支及 intro 配置。回滚采用经审核的代码／场景恢复及停用结尾接入，不删除 PreviewPics 或覆盖用户当前其他修改；不在本次 propose 执行回滚、sync 或 revert。

交付中逐项给出静态检查与用户 Editor 观察结果，列出未验证项，不主动编译、自动测试或构建。正式 K4／K5／H5 与 V09 映射继续独立推进。
