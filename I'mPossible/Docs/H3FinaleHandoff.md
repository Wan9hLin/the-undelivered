# H3 第六批：V05 与第一章出口交接

本页对应 `implement-h3-postoffice-chapter-one` 的 7.1–7.2、8.1–8.3，故事为 GameDesign S04.2–S04.3。正式 `PostOffice` 场景已经创建并保存本批资源；**不要在当前场景重复运行创建菜单或另挂一套控制器**。本批已编译并完成 Editor 静态核对，尚未进入 Play；OpenSpec 9.1–9.5 仍等待实际运行验收。

## 玩家流程与时间

| 阶段 | 当前实现 | GameDesign 对应 |
| --- | --- | --- |
| S04 周五结束 | 约 38 秒后旧交互关闭，星期控制器持有黑色桥接，V05 全屏层出现的同一阶段事件内释放桥接 | S04.1 → S04.2 |
| V05 | `V05 / VIDEO PLACEHOLDER` 全屏持续 30 秒；独立绝对时间轨呈现 `DLG_S04_01–11`。12–15 秒的时钟、桌面、Emilia 各 1 秒记录为视频制作节拍，不控制 Unity 相机或生成 Emilia 人物 | S04.2 周六夜间谈话、蓝屋约定与电话 |
| V05 最后一帧 | H1 `BeforeReveal` 在占位层仍盖住画面时恢复白天办公室／关闭门、设 `FinalStampView`，并创建原 S01 的单封自动盖章桌面；V05 释放时 `fadeOutSeconds=0`，直接显示已准备好的桌面 | S04.2 → S04.3 直接切回 |
| 最后落印 | 原 S01 `StampOnce` 用 `S1-L01` 的正确 CLOSE 章和 L01S 盖章贴图，约 3 秒，只盖一封；不让玩家点击重复盖章，也不入篮或补下一封 | S04.3 最后一次正确盖章 |
| 章节出口 | 约 1 秒黑屏后进入 `Completed` 并由 `PostOfficeChapterOneController.ChapterCompleted` 一次通知后续 H4；黑色边界和输入占用保留，须由 H4 在接管下段后显式调用 `PostOfficeFinaleController.ReleaseCompletedBoundary()` | 第一章结束，供 H4 接续 |

当前没有章节标题卡、`QUEST COMPLETE`、V06 自动播放、音效、VO 或正式影片播放。`V05.asset` 是可替换的占位定义；项目当前 `SharedSequencePresenter` 只显示占位／静帧，填 `replacementClip` 本身不会播放视频。正式影片制作时应遵循 `../../docs/undelivered-design-bible/07_video_shotlist.zh-CN.md` 的 V05 镜头与 12–15 秒节拍，并保证最后一帧的桌、门和镜头与 `FinalStampView` 匹配。

## 文字与本地化来源（8.1）

- `Assets/Resources/Localization/en.json`、`zh.json` 仅追加 `DLG_S04_01` 至 `DLG_S04_11`，其中文内容逐条来自 `../../docs/undelivered-design-bible/06_dialogue_and_text.zh-CN.md`；英文是相应译文。既有 S04 星期／留言／手机文字仍沿用第五批的 `OST_S04_MON–FRI`、`DLG_S04_VM`、`OST_S04_VM_UI`，没有重写信件内容、Kx 文本或既有 key 值。
- `Assets/PostOffice/H3/V05Captions.asset` 依 V05 绝对秒数绑定 11 个对白 key：3–9 秒前四句，9–12 秒第五句，15–26 秒第六至十一句。0–3、12–15、26–30 秒没有新增对白。`SHOT_CLOCK` 12–13、`SHOT_DESK` 13–14、`SHOT_EMILIA` 14–15 是给影片的制作标记，不是本地化 key，也不驱动场景人物。
- `PostOfficeFinaleController` 每帧以 H1 视频时钟取当前 key；切换 EN／ZH 时只刷新当前字幕，不重新播放或改时间。语言默认／回退继续使用已有 `LocalizationManager`。
- 比对记录 `H3Foundation/v05-localization-review.json`：EN 117→128、ZH 116→127，旧值全部保持，新增 key 各 11 个且无重复；这是文件核对，换语言的实际画面仍待 9.4。

## 正式场景挂载与资源（8.2）

| 物件／资源 | 当前保存的引用与参数 |
| --- | --- |
| `H3 Chapter Flow` | 原 `PostOfficeChapterOneController`、`PostOfficeWeekController`、`PostOfficeS02Controller`、`PostOfficePlayerModeAdapter` 保留；新增一个 `PostOfficeFinaleController`。其 Chapter、Week、Evening、Modes、Opening、Control Gate、Presenter、V05、Captions、Caption、Cover 共 11 个对象引用已绑定。 |
| `Assets/PostOffice/H3/V05.asset` | `SharedSequenceDefinition`，ID=`V05`，`duration=30`，`fadeOutSeconds=0`，标题为占位编号。 |
| `Assets/PostOffice/H3/V05Captions.asset` | `PostOfficeCaptionTimeline`，11 段绝对时间字幕、3 个影片节拍标记。 |
| `H3 Chapter Flow/Presentation/Video Cover/S04 V05 Absolute Subtitle` | 原 H1 全屏视频层的独立 TMP 字幕；沿用原 `videoFont`。不接管 H1 的标题／字幕对象，没有碰撞体或点击响应。 |
| `H3 Chapter Flow/Presentation/S04 Final Blackout` | 全屏黑 `Image`，初始不激活，非 raycast target；位于 Presentation Canvas 最上层，用于切回准备和完成边界。没有碰撞体。 |
| `Anchors/DoorView`、`FinalStampView` | V05 入口与最终桌面出口。`FinalStampView` 仍是原坐姿桌面位置，最终盖章时 `PostOfficePlayerModeAdapter.Sit` 交还坐姿。 |
| 原 `S1 Opening` 与信章篮 | `BeginAutomaticDesk(CreateFinalStampWork())` 复用原章运动／触纸贴图，不复制材质或模型；本批没有改变原 S01 根的交互参数。 |

本批**没有新增 3D Visual、Collider 或 Trigger**，所以没有 V05 专属碰撞参数。整章已有步行碰撞是地板／边界／家具代理；`Standing Player` 的 CharacterController 为 Height 1.8、Radius .28、Center (0,.9,0)、Step Offset .25、Skin Width .04。已有 `TRG_S02_DOOR` 是 SphereCollider radius 2、isTrigger=true、kinematic Rigidbody、`InteractionZone` oneShot；椅子点击通过原 `Walk Collisions/Office_Chair` 的实心 Collider，3 米、中心 ±5°。这些现有参数的完整对应和坐站操作见 `H3PostOfficeChapterOne.md` 第三批交接。第五批的同事／手机占位在 `Visual` 子对象下、无碰撞；本批无须再创建模型。

如果从**尚未配置 V05** 的 PostOffice 副本重建：先退出 Play、用 P4 checkout 目标 `PostOffice.unity`，打开该场景，确保前五批 H3 根及引用已建好，然后运行菜单 `ImPossible > PostOffice > H3 > Configure V05 and final chapter stamp`（`Assets/Editor/PostOffice/H3FinaleSceneSetup.cs`）。菜单检查场景身份、非 Play、Windows ReadOnly／P4 `IsOpenForEdit`、前置引用及现有 V05 资源；发现已配置就拒绝覆盖。正式场景已保存，**不需要 Henry 再手动挂脚本或创建 GameObject**。没有改变 Build Settings、Kx 场景或 Kx 逻辑。

## Editor 开发入口（8.3）

在 Play Mode 选 `H3 Chapter Flow`，`PostOfficeChapterOneController` 的 Inspector 底部有 `H3 Development (Inspector only)`：当前 Phase／Branch／Generation、S02／V03–04／S04／V05 时钟、最终桌面准备／盖章标志、黑屏计时和跟随／注视／留言 flag。正常游戏画面没有此面板，也没有分信计数、选择提示或倒计时 HUD。

只有在**连续模式并已真实完成原 S01**后，`Preview Choice after real S01` 才从 S02 Evening／V02 走有效阶段到 Choice；`Preview S04 via Stay after real S01` 经有效 Stay、V04 到周一；`Fast-forward current video to its end` 仅对正在播放的 V02–V05 使用 H1 时钟，因此仍执行 `BeforeReveal`。不可从未完成教程跳段。`Explicit Restart from S01 / V00` 是显式新局入口，调用原 S01 `NewGame`，使旧 generation 的演出与桌面回调失效。所有按钮仅在 Unity Editor Inspector 中，运行构建不会出现。

## Henry 分项手动验证

1. **7.1／S04.2：**在连续模式从真实 S01 走到 S04，等完整周五留言约 38 秒。V05 占位自动开始；Inspector 时钟从 0 到 30 秒，底部依次显示 11 句字幕。12–15 秒只检查制作标记，当前占位不会真的拍时钟／桌面／Emilia。30 秒时应直接回已就位的桌面／信封，不出现额外办公室渐隐、空桌或可见重摆。
2. **7.2／S04.3：**继续观察约 3 秒一次 CLOSE 章飞向 L01 信，触纸后由 L01 换 L01S；点击不再盖第二次，信不会入篮、也不会补另一封。接约 1 秒黑屏，Chapter Phase=`Completed`；可用 Inspector 观察阶段。H4 尚未接线，所以黑画面保持是当前边界预期，不会显示 V06 或章节卡。
3. **8.1／S04 文本：**在 V05 播放中切 EN／ZH，当前字幕语言改变但视频秒数不回零，台词顺序不变；同样在 S04 留言时验证底部和手机文案。检查原八封信内容／贴图和 Kx 文本不变。
4. **8.3／开发流：**新局真实过 S01 后选 Chapter Controller，用 Inspector 按 Choice、S04 预览按钮，查看时钟、flag 与分支；V05 可按快进，验证仍切到准备好的末次盖章。落印或 V05 中按显式 Restart，应回 V00、原桌面／纸鹤／信材质和输入状态，不受旧阶段完成回调影响。

上述是**用户接下来在 Unity 的验收步骤**，不是本批已运行结果。`H3Foundation/finale-scene-review.json` 是非 Play 的已保存场景、11/11 引用、时长／字幕／节拍、唯一 Camera／AudioListener 和编译核对；`finale-protected-review.json` 仅 `PostOffice.unity` 为预期变化，受保护的 Kx／Shared／原 S01 路径保持基线；既有 `CompactDistrict.unity` 在本批开始前和现在都缺失，未对它做操作。9.1–9.5 的实际路线、时间、重开和原 S01 回归仍未验收。
