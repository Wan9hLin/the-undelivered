# V04 Dinner 故事板

## 2026-11-13：S02 Stay 出口先遮挡后清理

对应 `1113-henry-refine-postoffice-chapter-one-gameplay`，只修复留下分支结束到 V04 的可见接缝。

静态核对找到三处提前变化：`PostOfficeS02Controller.HideText` 清空消息并关闭面板；`PostOfficeS02PhoneMessage.Enter → ResetOwned` 复位并隐藏手机／阅读卡；`PostOfficeAmbientWorkers.OnPhase` 隐藏两位坐姿同事。它们原先都在进入 V04 的阶段通知内执行，早于视频控制器的渐黑完成。桌面 `CancelDeskSession` 与相机就座原本已在渐黑之后，继续保留。玩家模式在进入 V04 时只关闭选择移动；时钟不在此处恢复灯光，S04 的独立手机／站姿同事复位不负责当前 S02 呈现。

正常交接顺序现为：

1. Stay 原工作到时，阶段票据失效并锁住新交互，保留当前手机、仍可见阅读呈现及坐姿同事。
2. 原前景遮罩约 0.6 秒渐黑；保留原层级提升，必须盖住阅读 UI。
3. 遮罩完整不透明后，视频控制器发布本次票据的 `OfficePresentationReleased`，消费者只释放属于这次交接的呈现；再按原路径取消桌面、切换座位相机。
4. 原黑底约 0.25 秒后播放一次 V04。原视频／回退、开发跳过、V04 遮挡下准备 S04 与 Monday 入场保持。

取消或禁用视频转场也会释放其旧票据；各消费者仍保留自身取消／禁用／Restart 清理，不能等待已取消的渐黑。新局和旧票据不匹配时，旧通知不清理新局。未读手机、拿起／阅读／放回到时都不延长 Stay，也不要求关闭。

全黑的最后一帧、或黑底停留的最后一帧若刚好进入暂停，清理与视频启动也要等恢复后再执行。本轮复现了“alpha 已为1但下一帧暂停仍清理”的边界，并增加两处恢复等待；正常未暂停时不增加帧或改变时长。

本批实际改动：H3 的 `PostOfficeS02Controller.cs`、`PostOfficeS02PhoneMessage.cs`、`PostOfficeChapterVideoController.cs`，S1 的 `PostOfficeAmbientWorkers.cs`，本说明及该 change 的任务记录。没有修改场景、模型、片源、声音素材、字体、Package 或 Build Settings。

验收入口：从 V02 返回后主动起身再点击工作区坐回，以及初始坐姿等待默认 Stay；在工作结束前分别忽略、关闭、拿起、阅读或放回手机，并转向桌面／同事／侧后方。逐帧应看到全黑前无退出导致的突然消失或复位，全黑后才清理，之后一次 V04。另检查渐黑中 Esc 暂停／恢复、点击／转头、Restart／取消／禁用、长帧，以及 Follow → V03 → V04 和 Monday。运行结果与未覆盖项在本 change 的 tasks 回写；仅凭上述静态检查不能认定可见帧验收通过。

本轮已授权 Unity 编译与专项 Play：六组自然 Stay 的535个可见渐黑帧无提前复位／隐藏；手机未读、阅读、关闭、拿起中和放回中均覆盖，初始坐姿15秒默认Stay也正常。中断／过期回调／长帧／输入／黑底暂停／Follow自然及跳过／V04缺源与回退处理共166项检查通过，V03末帧在88个可见渐黑帧中保持；自然V04和回退均可交给准备好的Monday。具体方法、补充视角、工具日志与局限见该change任务记录及实际 `Library/CodexS02BlackTransition_20261113/`；不据此宣称从V00完整人工游玩、真实损坏媒体解码或Player构建验收。

最终代码另补145°背向、上抬20°视角：122个可见渐黑帧、3,555次断言通过，累计657个可见帧。已退出Play并恢复FromBeginning、后台运行关闭及原AutoTick设置；场景和共享字体SHA-256未变，未保存场景、构建或提交。




2026-10-30 第14批接缝：出门→V03、留下工作→V04，默认先0.6秒渐黑、黑底停留0.25秒再开始原完整视频。正式V03自然结束／开发跳过时保留当前末帧并渐黑，再停留0.25秒接V04，不闪回邮局。参数在H3 Chapter Flow的PostOfficeChapterVideoController → Video entry transitions调整；V04→S04的Monday准备保持。暂停冻结、中断清理；本批不修改片源、场景摆放或旧回退节奏。


2026-10-30 当前优先级：正式Assets/PostOffice/Video/V04.mp4已交付，本批在refine-postoffice-chapter-one-experience中优先接入，实际约14.833秒及自身音轨。下文55秒静图／英文字幕保留为缺源／解码失败的回退和历史制作记录，正式播放时不叠加。两路仍汇入V04，退出前在遮挡下准备四封桌面并交给Monday入场。新接入与复查见ChapterOneFormalVideos.md；不据短片长宣称原15句对白、完整55秒稿或V07同机位素材已验收。

所属 change：`refine-postoffice-experience`。对应 GameDesign S03 Dinner／V04 → S04 How Time Passes；Follow 完成 V03、Stay 完成工作与消息后，都汇入同一晚餐。H3 其余任务保持暂缓。

## 画面与字幕节奏

总长 **55 秒**，自动播放，无需点击。图与字幕共用原序列时钟，53～55 秒渐隐；片尾沿用原 S04 桌面准备与有效完成事件。

| 图片 | 时间（秒） | 画面／阅读内容 |
| --- | --- | --- |
| 01 | 0～4 | 房间与共餐环境，留无对白停顿 |
| 02 | 4～7 | 抢饺子，Bodhi “That's mine.” |
| 03 | 7～12 | “It was unattended.”／“That's theft.”／“Report me.” |
| 04 | 12～14 | 递酱，无对白 |
| 05 | 14～17 | 从包中拿旧信，无对白 |
| 06 | 17～25 | 信封地址，然后 “That's the address?”／“If we knew where the blue house was.” |
| 07 | 25～42 | “Do you?” 至 “After this review cycle.”，最长旧码头工人台词留约 5.8 秒 |
| 08 | 42～48 | 下周日约定与 “Promise.” |
| 09 | 48～50 | 写便条，无对白 |
| 10 | 50～55 | 收进包，下方读便条；末两秒渐隐 |

十五句英文对白原文带说话者；图 06 下方地址为 `The blue house past the old breakwater`，图 10 便条为 `Sunday. Drag Bodhi along if I have to.`。两道具窗口不与对白重叠，原图上的纸面为空白，因此采用下方文字阅读区。动作、制作注释、页码及后续 S04 标题不作字幕。

## 挂载与后续调整

- 现有 `PostOfficeChapterVideoController` 的 Optional V04 storyboard 三项已由配置工具绑定：新时间轨、RawImage、viewport。无需手动挂脚本或创建对象。
- 图片来自 `Assets/PostalOfficeART/Storyboard/V04/01.png`～`10.png`，保持原文件与 Importer。显示使用源文件宽高等比适配，不使用导入后可能改变的比例。
- 在 `Assets/PostOffice/H3/V04Storyboard.asset` 调整十图窗口；窗口须连续覆盖 0～55 秒。在 `V04Captions.asset` 调整十五句及两道具窗口；英文值在 `en.json` 的 `DLG_S03_01`～`15` 和 `OST_S03_ENVELOPE`／`NOTE`。
- Editor 菜单 `ImPossible > PostOffice > Configure V04 storyboard` 可恢复本批节奏及布局，重复执行复用原对象。使用前须确认 PostOffice、V04Captions 及已受控时间轨已 `p4 edit`；不要覆盖自行改好的节奏。
- 缺少轨道、图片或显示引用时安全保留原 55 秒文字占位，不改变分支或伪造完成。Restart、取消、禁用清空本次纹理与字幕，并还原共用呈现元素。

## Henry 手动查看

1. 打开 PostOffice，在 Play 从 S02 分别选择跟随与留下；两路均应进入本晚餐，只有跟随先播 V03。开发预览也可进入 V04 观察画面，预览不代表自然完整主线。
2. 连续看完 55 秒：十图顺序正确，英文对白、地址和便条在下方可读，无旧编号／进度／道具方框；最长台词不溢出，图片不拉伸。
3. 最后两秒末图与便条渐隐，然后进入 S04 星期工作；原八封信已就绪，纸鹤仍在桌边，不在 V04 结束提前出现街区试玩卡。
4. 首／中／末图期间 Restart，旧图及字幕应立即清理，新局不被旧完成推进；再进入 V03／V04 仍正常。

本轮授权编译与专项 Play 的实际结果在 tasks 和本地 `Library/CodexV04StoryboardValidation/verification.md` 记录。未构建 Player；最终声音响度／循环接缝仍由原任务 6.2 人工试听。

2026-10-09：编译通过，自然 V04 **55.003 秒**；主体 71 项有效检查及现有 Inspector 预览 8 项复核通过。十图、十五对白、地址／便条、16:9／16:10 可读布局、53～55 秒渐隐、两路入口、S04 桌面准备及清理／回退均已核对。首轮辅助脚本直接跳阶段触发准备校验，已保留诊断并改用现有 Inspector 的时钟快进复核；另有一次 CLI 超时，结果文件确认运行已完成。最终 Editor 已退出 Play，设置恢复，场景未标记脏。

## 素材制作衔接

本轮只使用十张交付静图；没有新录音或配音，也不补画未交付的工作文件镜头。V07 Empty house 需要复用 V04 的机位、光照和道具摆放，保留饺子、酱、杯、外套、单只袜子而移除 Emilia；这是后续素材制作要求，本次没有制作 V07 或验证其对应关系。
