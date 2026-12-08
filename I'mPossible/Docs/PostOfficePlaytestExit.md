# Temporary PostOffice → street playtest entrance

## 用途与故事位置

Henry 为 2026-10-09 试玩要求的临时入口。首次实施见 `refine-postoffice-experience` 第 19 项；**第 21 项将触发点从 S02 结尾移到 V05 完整结束后**，以下为当前配置。

S01 → S02 傍晚工作 → V02 → 原门／椅动作选择 → 跟随 V03 完整结束，或留下工作／消息完整结束 → S03／V04 → S04 星期与留言 → V05 完整结束 → 英文结束卡 → 点击 **Continue to the street demo** → `CompactDistrict_dev`。

对应 GameDesign S02→S03→S04／V05。正式设计在 V05 后仍有最终盖章／黑幕，再经过 S05／S06 到街区；本次试玩按 Henry 指定停在 V05 后，临时连接到 S06 出口之后的街区投递展示，不代表正式主线已接通或暂停 H3 的验收已完成。

## 挂载与配置

- 场景：`Assets/Scenes/PostOffice.unity`。
- 对象：`H3 Chapter Flow/Playtest S02 to Street`。
- 对象保留首次挂载的旧名称；实际入口由有效 V05 完成票据判断，已不在 S02 触发。
- 组件：`Post Office Playtest Exit`。
- 本次场景实例勾选 **Enable Temporary Exit**；代码中新建实例默认关闭。
- Chapter／Control Gate 引用现有章节与玩家控制门，District Scene Name 为 `CompactDistrict_dev`。
- 结束卡在需要时生成；沿用现有字体，包含英文标题、说明和单个按钮。显示期间旧场景输入被锁定，鼠标释放供点击。
- 构建场景列表保持 PostOffice 为首场景，追加启用 `Assets/Scenes/CompactDistrict_dev.unity`。

按钮先核对有效 V05 票据与目标可加载性，调用现有 `DistrictDeliverySession.EnterFromS06()` 提供背包与信件，再以 Single 模式直接加载街区。无需改动 Kx 的场景／脚本；不依赖仅开发模式执行的街区独立重开。加载不可用时保留英文错误及重试入口。

V05 原时长保持 30 秒。其结束回调只准备遮罩，自动盖章延后到实际进入 FinalStamp 才开始；结束卡等待期间不会在背后盖章或进入黑幕。本次复用现有挂载、开关、英文卡片与构建条目，无需重新挂脚本或保存场景。

## 测试后关闭

1. 退出 Play，打开 PostOffice。
2. 选中 `H3 Chapter Flow/Playtest S02 to Street`。
3. 取消 **Enable Temporary Exit**，保存场景。受控场景若已提交，需要先 checkout。
4. 再次完成任一 S02 路线，继续 S03／V04、S04 和 V05，应直接开始原最终盖章，再进入黑幕，没有结束卡。

运行时在结束卡等待期间取消同一开关，也会释放结束卡并启动原一次最终盖章／黑幕。S02→S03 的两路续接始终正常。保留街区构建条目不会自行触发跳转。以后若彻底删除临时脚本、组件及章节出口挂钩，另按 Perforce 删除流程处理。

## 手动验证

1. 从 PostOffice Play 进入原 S02，分别完成跟随／留下路线，确认两路均继续 S03／V04，原工作与消息不截短，此时不出现结束卡。
2. 继续 S04 的五天和留言，等待 V05 完整播完；视频期间不出现结束卡，结束后才显示 **Post office demo complete** 和原英文按钮。
3. 不点击按钮等待数秒：保持结束卡，没有后台最终盖章；点击后单次进入 CompactDistrict_dev，可继续使用原街区交互，旧邮局 UI 和声音不残留。
4. 结束卡上 Restart，旧卡应消失，新局不能被旧回调／按钮跳转。目标不可用时保留可重试入口。
5. 在结束卡等待时关开关，以及在进入 V05 前就关开关：两种情况都正常启动一次最终盖章，再进入原黑幕结尾。

本轮不构建 Player；当前触发点的验证结果见 change 的 tasks 第 21 项，首次 S02 截止点的历史证据仍在第 19 项。最终试玩画面和街区完整内容由 Henry 审核。

## 2026-10-08 首次实施结果（旧 S02 截止点）

已自动挂载并保存，场景实例开关当前开启。Unity 6000.3.23f1 编译通过；留下工作／消息约 15.005 秒、跟随 V03 约 20.004 秒自然结束后出现同一结束卡。两条路线分别用真实鼠标按钮进入街区，原 Q1 便条可关闭并恢复街区控制，旧邮局音源与 UI 随场景卸载。另在运行时关闭街区 standaloneDevelopment 验证既有正式入口：背包／信件就绪且共享局数不重置；这仍是 Editor 集成验证，不代表已验证 Player 包。

关闭开关的两路 S03 恢复、等待卡关闭开关、Restart／旧票据和按钮、取消／禁用清理均通过。最终已退出 Play，PostOffice 未标记脏，临时输入设备与卡已清理；43 份 Kx／共用源码与街区场景哈希未变。未改 Kx 内容或 H3 任务，未提交 P4。测试记录的准备方式、修正后的有效证据及局限详见本地 `Library/CodexPostOfficePlaytestValidation/verification.md`。

## V05 截止点实施与验证

2026-10-08，三个既有脚本已调整，Unity 已编译并加载新实现，**75 项功能检查全部通过**。留下工作与消息实测 15.009 秒后进入 V04，S04 星期／留言及收尾约 38.254 秒后进入 V05；V05 自身按自然时间完整播放 30.004 秒后才显示结束卡。等待超过最终盖章时长没有后台盖章或自动切场景。

跟随路线完成也正常进入 V04／S04。等待卡上关闭开关，以及开关自始关闭，都能恢复一次最终盖章与原黑幕；Restart／旧票据和旧按钮、取消／禁用自身卡片、目标不可用重试、重复完成单套 UI 均通过。真实鼠标点击按钮成功单次进入 CompactDistrict_dev，原背包／信件就绪，Q1 便条可关闭并恢复街区控制，旧邮局 UI 与音源清理。

测试准备跳过完整 V00／S01 长流程，V02／V03／V04 和重复边界使用原开发快进或有效阶段准备；不将这些准备写成完整主线自然游玩。自然计时证据覆盖本轮首次留下工作、S04 星期／留言及 V05。结束卡和街区截图已查看。

测试辅助脚本在街区加载后恢复 InputSettings 时遇到原实例被场景卸载销毁的问题；75 项功能检查此前已完成。已单独恢复后台／时间设置并退出 Play，复核动态输入、原输入设备、PostOffice 未标记脏，临时设备和卡片均为 0。86 份保护文件及场景字节与本轮起点一致；本轮没有保存场景、构建 Player 或提交 P4。

另发现 **S04 窗外雨粒子已有配置报错**：`Particle Velocity curves must all be in the same mode`。原 FX_Rain／FX_RainDrops 的 x／z 为 TwoConstants、y 为 Constant，原配置工具仅改过 y；该场景和工具本轮未修改。错误单独记录，不将跳转功能通过等同于整个 S04 Console 无错误，雨粒子修复留待单独处理。

原始结果、清理修复说明与截图见本地 `Library/CodexV05PlaytestExitValidation/verification.md`。当前 change 为 54/55，仅原 6.2 声音响度／循环接缝人工试听待确认。
