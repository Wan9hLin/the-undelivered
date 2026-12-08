# 第三章双结局接线与联合验收

实施日期：2026-11-11。Unity：6000.3.23f1。Change：`1109-kx-ch3-dual-endings`；联合前置：`1109-kx-ch3-final-choice`。

## 本轮结果与可运行入口

用户等待 Editor 编译后，从 `Assets/Scenes/Ch3_Dev.unity` 进入 Play，按现有路径完成蓝屋线索、任选 TimeSign／售票员查询、连续两张便签。最终短按左按钮：FERRY → WorthDeliver；短按右按钮：HOME → Later。先完成 Ch3 默认 0.6 秒淡黑，再调用 `PostOfficeS10Entry.LoadPostOfficeAtS10(ending, request.SessionGeneration)`。Ch3 不再先播放独立 V10_A／V10_B。

原始局和 SharedStateStore 对象、全局 RunGeneration、已提交 S08_FINAL_CHOICE 均沿用。正式参数覆盖目标 Editor 预览。目标演出仍由 Henry 的 PostOffice H5 管理，不改写其道具、分信、对白、镜头或片尾。

本轮只写入实现并作静态检查，未运行 Unity 编译、Play、自动化测试或构建。下列手动检查全部待用户执行；Henry 第19批的历史实测不能替代本次 Ch3 完整链路验收。

## 组件、引用与安装

无需改写 Ch3_Dev 场景文件或手动补接 Inspector。现有 `Chapter3FerryCostNote.OnEnable` 在同一对象获取／创建 `Chapter3FinalChoice`，然后获取／创建 `Chapter3PostOfficeEndingReceiver` 并 Bind。运行时组件与 UI 不保存进场景。

| 项目 | 默认引用／设置 | 用途 |
|---|---|---|
| FerryCostNote.installPostOfficeEndingReceiver | true | 正常 Play 自动安装正式接收器 |
| FinalChoice.notes | 同对象 FerryCostNote | 原内容快照及本章代次 |
| Receiver.choice | 同对象 FinalChoice | 仅订阅 EndingRequested |
| Receiver.rejectLoadInEditor | false，仅 Editor | 在 Play 中模拟请求拒绝，测试恢复 UI；不调用 Henry API，不计作真实入口拒绝验证 |
| Transfer | 首次有效请求时动态创建 | 独立黑幕、租约、一次加载、到达核对与失败恢复 |

若只想复查任务5 DEV 占位，在 Play 开始后、选择前禁用 Receiver；如果从 Edit Mode 配置 `installPostOfficeEndingReceiver=false`，现有手工挂载的 Receiver 也应保持禁用。正常运行不需此操作。回退本批接线时移除／禁用 Receiver 即可，FinalChoice 保留原占位。

Receiver 的 RequestCount、Diagnostic 和 Transfer 的 Active、LoadAccepted、LoadRequestCount、Diagnostic 为只读调试接口。正常交接在 Console 输出一次 `Ch3 PostOffice load accepted: FERRY -> WorthDeliver` 或 `HOME -> Later`，再输出 `Ch3 PostOffice arrival: Verified RuntimeArrival/...`。前一条仅表示请求接受；后一条仅表示目标启动及选择保持，均不等于整段结局已经完成。

## 一次加载与黑幕所有权

1. 只有 `EndingRequested` 驱动加载。`ChoiceCommitted` 保留为选择记录事件，没有第二条加载订阅。UNSET 和未知值拒绝映射；不使用默认 Later 的旧 API 重载，不先 TryRequestEntry 再调用带加载的 API，不调用 BeginNewRun。
2. 先创建排序 7000 的独立全黑 Canvas，再 TryClaimPresentation 取得现有租约，随后才隐藏选择 Canvas。临时 Transfer 是独立 DontDestroyOnLoad 根对象，不将原 Ch3 场景对象持久化。正常加载中没有玩家文案、进度条或额外选择。
3. 黑幕先经过一个渲染帧，再检查请求身份、本章代次、原 Session 与 SessionGeneration。API 调用前源场景仍可 Tab 暂停／重开：暂停隐藏本覆盖，让章节菜单可用；重开取消旧交接，不发出旧请求。
4. API 被接受后 Unity 的场景加载不能取消。源 Foundation 暂时锁住 Tab／Pause／Restart，世界输入租约保持，直到正常卸载或同步拒绝；避免加载等待中执行本章重开。调用不等待任何新点击、不重复发请求。
5. 正常卸载只回收 Ch3 租约、源事件、UI、音频／角色演出；临时黑幕继续覆盖到目标的 Start 之后。检查原 Session／State 对象和全局代次、RuntimeArrival、EndingVariant、S10 已激活、所选呈现组件及两套组的互斥显隐、S08_FINAL_CHOICE 保持；通过后销毁 Transfer，由 H5 入场黑幕接管。
6. 新全局局若发生在请求接受前，取消交接；若发生在不可取消的加载期间，标记旧目的地无效，在 sceneLoaded 阻止其 Start，再在遮挡下回到 Ch3，执行本章重开，不再用旧请求派发结局。Unity 的目标 Awake 先于 sceneLoaded；此恢复不能撤销目标 Awake 已经执行的逻辑。这是加载 API 的边界，用户不应在已接受的加载中通过外部调试器再次 BeginNewRun；正常游戏路径已锁住源菜单。

## 状态清除修正

此前 Foundation.OnDisable 与显式 Restart 共用 ChapterResetting，导致 FinalChoice 以及 BlueHouse 的清理可能把共享分支／线索清掉。本轮改为：

- 普通取消、禁用与离场只取消本地演出和回调，保留 S08_FINAL_CHOICE、BlueHouseChecked、IslandClueHeard。
- Foundation.RestartChapter 明确清除上述本章状态；全局新局仍由 SharedStateStore.Reset 清除。新 Ch3 代次通过原 BeginChapter3FinalChoice 初始化选择。
- 失败后回到 Ch3 时，在新源场景启动后显式 RestartChapter，重置本章内容与姿态，不开启新全局局、不清 Ch2 任务，也不清 Henry 的 consumed-generation 防重。

## 失败、诊断与恢复

请求返回 null／抛异常：保留分支和原输入租约，解开源菜单的加载锁，显示双语失败原因类别及“重开第三章”按钮，Console 保留详细原因。没有自动切 Later，也没有自动重试。Tab 菜单仍可用。

已到 PostOffice 但 H5 缺失、未从 RuntimeArrival 开始、参数不符或道具呈现配置无效：保留黑幕，获取目标控制门的恢复租约，只开放恢复按钮。按钮重新加载源 Ch3 后执行本章重开。若目标缺少 EventSystem，临时提供恢复用 EventSystem，并在恢复场景激活前销毁，避免与源场景重复。

若源 Ch3 也不可加载，显示单独恢复失败提示并保留按钮；不会伪造返回成功。底层 AsyncOperation 不提供完整的异步错误状态／取消接口：本轮捕获公开 API 的拒绝与异常、检查实际到达及 H5 启动；没有故意损坏场景列表验证底层挂起或平台级 IO 故障，也不承诺中止一个永久不完成的 Unity 加载。

Henry 同一全局局仅消费一次 S10。已经消费后只重开 Ch3 不会刷新该代次，下一次正式请求应拒绝。正常双分支验收要分别用新 Play／新全局局，不得清 Henry 私有状态绕过。

## 实际文件范围与 Perforce

以下以 I'mPossible 为根：

| 文件 | 本轮操作 |
|---|---|
| Assets/Scripts/Chapter3/Chapter3PostOfficeEndingReceiver.cs 与 .meta | 新增；事件订阅、显式两分支映射、Editor 拒绝注入 |
| Assets/Scripts/Chapter3/Chapter3PostOfficeTransfer.cs 与 .meta | 新增；覆盖、单次 API 请求、实际到达检查与恢复 |
| Assets/Scripts/Chapter3/Chapter3FerryCostNote.cs | 修改；运行时接收器安装及明确引用 |
| Assets/Scripts/Chapter3/Chapter3FinalChoice.cs | 修改；离场保留状态、兼容 VideoId 不再用于当前占位／提交日志 |
| Assets/Scripts/Chapter3/Chapter3Foundation.cs | 修改；显式重开清状态，已接受加载的源菜单保护 |
| Assets/Scripts/Chapter3/Chapter3BlueHouseInvestigation.cs | 修改；离场只清本地演出，持久线索由显式重开清除 |
| Assets/Resources/Localization/en.json、zh.json | 修改；失败／恢复文字、更新 DEV 端点 |
| openspec/changes/1109-kx-ch3-dual-endings/tasks.md | 修改；只标记实现与交付，不勾手动验收 |
| ../docs/Chapter3_DualEndings_Handoff.md | 新增；本交接与联合验收 |
| ../docs/Chapter3_FinalChoice_Handoff.md | 更新；替换过期独立视频路线并链接本次交接 |

Scene／Prefab／Henry H5 源码／美术／媒体／Package／ProjectSettings 实际改动：无。接收器绑定复用已有场景运行入口，未覆盖作者摆放。已有文件修改前已核对 Perforce：Foundation、FerryCostNote、BlueHouse 和 tasks 为 pending add，双语 JSON 为 edit；FinalChoice 与交接文档仍未跟踪。本轮新增文件未 p4 add，用户审核后 Mark for Add；未自动 checkout、改开单、提交或归档。

## 联合手动验收清单

| 场景 | 操作 | 可观察的成功标准 | 当前结果 |
|---|---|---|---|
| FinalChoice 2.1–2.3 | 两张完成后等待一分钟；长按、双击、左右交替点击；EN／ZH 与 1920×1080、1440×1080、2560×1080；比较／淡黑中 Tab 与重开 | 无自动选择；十条完整且同等可读；每局首次有效点击只提交一次；菜单不穿透；重开清本章状态 | 待用户执行 |
| Dual 2.1：两分支 | 两个新 Play 分别走左／右；尽可能分别覆盖 TimeSign 与售票员来源 | 一次 load accepted 和一次 arrival verified；目标 EntrySource=RuntimeArrival，EndingVariant 分别 WorthDeliver／Later；没有 V00／独立 V10／DEV 占位 | 待用户执行 |
| Dual 2.2：预览及同局 | 目标 Editor Preview Ending 预先设为相反值，分别执行正式跳转；记录源／目标 RunGeneration、Session 与 State 实例、已有 Ch2 进度、S08_FINAL_CHOICE 与线索 | 正式参数优先；全局会话及进度保持；所选分支仍为 FERRY／HOME | 待用户执行 |
| Dual 2.3：输入与生命周期 | 快速重复点击；比较／淡黑中暂停及重开；API 接受前暂停／重开；有条件时注入旧请求及重复事件；已经消费的同局再次请求 | 无第二次加载或串分支；旧请求无效；接受后源菜单暂锁且无世界输入；失败／退出没有残留覆盖与租约 | 待用户执行 |
| Dual 2.4：失败恢复 | Play 内在选择前将 Receiver.rejectLoadInEditor 设 true，选择后观察；重开前将其恢复 false。此为模拟拒绝，不是真实 Henry 拒绝测试。另在受控、可恢复的用户测试配置中令目标 H5 必需配置缺失，再执行正式加载，测试后恢复原配置 | 分支保留、明确失败文字和可用重开入口；恢复后可以重新走本章；目标缺配置不黑屏无提示。真实配置故障与模拟结果分开记录 | 待用户执行 |
| Dual 2.5：邮局后续 | 两路到达后检查所选便条／信堆、两封实际入篮、暂停和既有结束流程 | 两套互斥，只出现对应作者道具；原自动分信／同事／结束演出保持；不以 API 接受代替结局完成 | 待用户执行 |

## 静态检查与未验证事项

本轮静态检查通过：唯一 EndingRequested 订阅、显式 FERRY／HOME 映射、捕获的 SessionGeneration 参数、单次请求锁、领取前独立覆盖、取消／重开与普通卸载的状态边界、目标启动判断、双语 JSON 键及新增 meta GUID。final-choice 与 dual-endings 的 OpenSpec 严格校验均通过。未把静态检查写为 Unity 编译或运行时通过。

与 Henry 的本轮联合实测：未进行。其 `Docs/H5PostOfficeEpilogue.md` 第20节报告的历史独立双参数加载及13组专项结果仅供接口参考。本轮没有改动或重验其内部演出。当前源码可确认两参数切换两套便条／信堆与入篮信；原叙事中的跨夜寻找、实际投递、回信／照片与积极影响、片尾素材及专用 tick／VO 的覆盖程度仍需素材负责人和用户实看确认，不由本轮入口接线补认。
