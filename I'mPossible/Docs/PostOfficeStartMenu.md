# PostOffice 开始页

使用 `PostOfficeStartMenu`（章一控制器同对象）提供普通进入 PostOffice 时的开始页。背景引用现有 `Assets/PostalOfficeART/Storyboard/V03/01.png`，含信件、篮子、印章与纸鹤；等比填满并居中裁切。标题和两个英文按钮沿用现有 Alegreya 字体，不添加音乐。

- **Play**：从 V00 创建一次全新游戏，清理前次 S10／分信状态；不会再次走 Editor 的直达预览。菜单等待时不播放 V00、不推进分信，也不播放场景声音。
- **Quit**：Player 中退出程序；Unity Editor 中只停止 Play，不关闭 Editor。
- **S10 返回**：Later／WorthDeliver 共用。原 12 秒回拉、3 秒渐黑、0.8 秒感谢文字淡入保持；完全显示后默认停留 3 秒，再回同一开始页。组件的 `Thank You Hold Seconds` 可调整等待时间。暂停时等待冻结；取消、禁用或 Restart 取消待返回，不重复发完成通知。

开发直达保持：`PostOfficeChapterOneController > Editor Play Start` 为 **FromBeginning** 时查看菜单，为 S04／S10 时直接进入开发预览。带结局参数的正式 S10 到达请求也绕过首次菜单，保留原同局状态。S10 结束返回菜单之后，Play 始终从 V00 开新局。

配置菜单：`ImPossible > PostOffice > Configure Start Menu`。需要先 checkout 场景，并在 Edit Mode 执行；工具复用现有组件、只更新必要引用后保存，不修改作者摆放、字体资源、Kx 或 Build Settings。重复执行不增加组件／UI／EventSystem。界面在运行时创建并使用现有 EventSystem。

手动验收：FromBeginning 进入 Play 后等待，确认没有视频或分信在后台运行；点 Play 应进入一次 V00。两种 S10 完全结束后等待感谢文字与约 3 秒，确认回菜单，再点 Play 可从头游玩。检查 16:9／16:10 下两按钮可读可点，最后点 Quit 应只退出 Editor Play。保留原 S04／S10 预览和正式带参数加载方式。

2026-11-11专项验收：Unity 6000.3.23f1编译0错误／0警告，十组最终Play共48784次逐帧断言通过。普通进入等待无视频、分信或场景声音；真实InputSystem鼠标点击Play只开一次V00，Quit退出Editor Play。Later自然完整尾声测得12.0035秒回拉＋3.0029秒渐黑，致谢约0.8032秒淡入后完整显示3.0038秒再回菜单；WorthDeliver以3倍游戏时间复验，停留3.0046游戏秒。16:9／16:10截图已目视核对，两种结局返回后再次Play都从V00开新局。暂停、取消、禁用、Restart、S04直达及两种正式带参数加载保持通过；定向清理探针与自然完整流程分别记录。未构建Player，Player退出分支只核对代码，不宣称实包验证。

原S10／Later开发起点、4K视图及运行设置已恢复；要直接查看开始页，请将Editor Play Start切为FromBeginning。保留并保存了作者开工时未保存的场景调整；场景与开工副本仅差新增菜单组件及引用，3333个原Transform／11路音源配置保持。证据：`Library/CodexPostOfficeStartMenu_20261111/verification.md`。

P4例外（Henry已确认）：保存场景时TMP自动写入`Assets/Fonts/NotoSansSC-S1-Dynamic.asset`的动态字形／图集缓存。文件开工前已有本地差异，且被`felixc2@felixc2_ETC-FELIXC_3048`独占；本次不将其纳入change提交，保留本地和Library备份，不覆盖、不强行解锁。字体选型、字号和布局未因此改变，433份其他保护文件保持。开始页相关文件均已开单，提交由Henry审核执行。

本批交付文件：

2026-11-12补充：同一配置菜单现在也为PostOffice挂载暂停组件。游戏中Esc打开Paused页面，Resume或再次Esc恢复，Quit退出程序／Editor Play；开始页本身不叠加暂停。原S10自动返回和Play新局规则保持。具体状态保存、测试与文件清单见[PostOfficePauseMenu.md](PostOfficePauseMenu.md)。

- 新增 `Assets/Scripts/PostOffice/Common/PostOfficeStartMenu.cs`、`Assets/Editor/PostOffice/PostOfficeStartMenuSetup.cs` 及各自 `.meta`，以及本说明 `Docs/PostOfficeStartMenu.md`。
- 修改 `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`、`Assets/Scripts/PostOffice/H3/PostOfficeChapterOneController.cs`、`Assets/Scripts/PostOffice/H5/PostOfficeS10Ending.cs`：菜单等待、普通启动接入及致谢完成边界。
- 修改 `Assets/Scenes/PostOffice.unity`：新增菜单组件与引用，并保留保存作者原场景调整；修改 `Docs/H5PostOfficeEpilogue.md` 记录新收尾。
- 更新 `openspec/changes/refine-postoffice-chapter-one-experience/` 的 `proposal.md`、`design.md`、`tasks.md` 及 `specs/postoffice-chapter-one-flow/spec.md`、`specs/postoffice-s10-epilogue/spec.md`。原68项历史保留，当前71/71。

上述修改已核对Edit／既有Add，新增五份文件已Add；独占字体缓存明确排除。详细开单记录在实际Library的`CodexPostOfficeStartMenu_20261111/perforce-final.txt`。
