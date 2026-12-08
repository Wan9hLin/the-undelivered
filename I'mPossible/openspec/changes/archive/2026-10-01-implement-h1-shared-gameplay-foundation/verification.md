# H1 实施与验证记录

日期：2026-10-01。Change：`implement-h1-shared-gameplay-foundation`。Unity：`6000.3.23f1`。

## 1. 授权与结果

Henry 授权本次脚本编译、H1 新资源创建及 H1／S01 Editor 集成测试，并明确要求复用 Kx 已提交接口、保留其逻辑、不等待 Kx 反馈。以下结果是代理在连接的 Editor 中取得的组件集成结果，不写作 Henry 或 Kx 本人手动验收。不运行 Player 构建，不提交或归档。

| 检查 | 最终结果 | 持久证据（相对项目根） |
| --- | --- | --- |
| 脚本编译 | completed；failed=false，compilationFailed=false，errors=[] | `Docs/H1Validation/compile-status.json` |
| H1 主示例 | 63 项断言通过，COMPLETE | `Docs/H1Validation/h1-results.txt`、`h1-tests.cs` |
| H1 点击／HUD／Collider 补充 | 8 项断言通过，COMPLETE | `Docs/H1Validation/h1-supplement.txt`、`h1-supplement.cs` |
| S01 实际组件回归 | 62 项断言通过，COMPLETE；包含事件顺序 | `Docs/H1Validation/s1-results.txt`、`s1-tests.cs` |
| S01 几何／安全边界补充 | 11 项断言通过，COMPLETE | `Docs/H1Validation/s1-boundaries.txt`、`s1-boundaries.cs` |
| 原 K1 控制／标牌／锚点 | 10 项断言通过，COMPLETE | `Docs/H1Validation/k1-results.txt`、`k1-tests.cs` |
| 原 S1RunStateTests | EditMode 5/5 Passed，Failed=0，0.24 秒 | `Docs/H1Validation/editmode-status.json` |
| Kx 保护基线 | 15 条 SHA-256 检查全部相同，归一化后覆盖 14 个文件 | `Docs/H1Validation/protected-baseline.json`、`protected-final.json` |

主示例与补充共 71 项、S01 共 73 项、K1 共 10 项组件断言；它们不是 Unity Test Framework 中 154 个独立测试用例。EditMode 5 个用例另计。探针原文件最初运行于 `Library/CodexH1Validation/`，已将最终版本及成功日志复制到 `Docs/H1Validation/` 供复查；脚本不放在 Assets，不参与产品编译。

## 2. 任务 6.1–6.7 的实际覆盖

| 任务 | 操作及观察到的结果 |
| --- | --- |
| 6.1 检查与控制 | 3m／5° 与遮挡过滤正常；轻微强调与关闭强调正常；实体、固定代理和静帧可显示；约 1 秒最短时间不能绕过；鼠标点击与 Esc 关闭只完成一次，恢复模型、控制与光标；实体取消恢复原 Transform。 |
| 6.2 自动对白／范围 | 默认 1.5 秒、显式 3 秒停顿保留，转头不停止；真实 Trigger 开始和退出触发中断，一次性返回不重开；字幕约 0.3 秒清除；中断立即重播及新局没有旧清理／完成回调；多 Collider 去重。 |
| 6.3 状态／标记 | Kx 与 H1 同名标志双向读写同一值，同值不重复通知；类型／ID／越界诊断；条件标记多所有者隐藏，恢复重读当前条件；实际切到 Continuation 保留代次和值，重复重开恢复默认。 |
| 6.4 演出／竞态 | 占位和静帧锁输入、隐藏 HUD；相机与 HUD 恢复；取消与完成分开；检查／视频占用重叠及两个 Presenter 共用 HUD 不提前释放；长帧越过淡出窗口仍先执行 BeforeReveal，且仅一次。 |
| 6.5 文本／音频 | 检查、对白及视频中 EN／ZH 即时刷新，不重启计时；既有中文回退、未知英文 key 诊断正常；五个 Mixer 组独立控制，MUSIC 静音，未分配／生成 AudioClip。 |
| 6.6 S01 | V00 18 秒直接切入；五封真实入篮动画后完成教程；第五封动画结束前 flag=false，结束后只通知一次；八封 ID／盖章材质、错篮、实体阅读与已读 E 资格保留；快速三封、空等及 20 秒检查／0／1／2 封拖拽安全退出通过；8:43 保留桌面，自动纸鹤／V01；V01 10 秒、1.5 秒淡出，遮挡下准备先于露出；自动三封材质／篮对应、飞入和终点／Restart 正常。 |
| 6.7 K1 | 在本地 CompactDistrict #2 中完成原 Q1 入口笔记检查后验证 WASD、非零俯角水平旋转、80° 俯仰限制、Esc 释放／点击重锁、EN／ZH 标牌及原 Spawn／三个门口锚点。没有加入 H1 SampleDriver、SharedPlayerAdapter 或开发 HUD。 |

S01 四种翻面补充直接向原 `SetInspectionRotation` 施加左右拖动对应的角度，测量模型左右边缘相对相机的深度；正面／背面均为左拖左侧后退、右拖右侧后退。此项验证几何与保留的原代码，不声称 Henry 本次重新做了四种真实鼠标手感验收。最终翻面手感的 Henry 验收记录仍为此前已归档 S01 change。

S01 事件顺序：`RunStarted → V00 Started → V00 Completed → TutorialCompleted → V01 Started → V01 Completed → OpeningCompleted`。重复终点调用不再通知；完成监听器中 Restart 不推进旧教程。

## 3. 复测中修正与探针环境

- 新增 InteractionZone：CharacterController 被 ResetPose 禁用并移动时，PhysX 不总能产生退出通知。补充仅移除已确认不重叠 Collider 的退出清理，复测真实退出及多 Collider 均通过；Kx Player 保持不变。
- 新增演出层：多个 Presenter 共用 HUD 时用引用计数持有隐藏状态，最后所有者结束才恢复；两个 Presenter 的补充测试通过。
- S01 桥接：视频完成回调可能立即 Restart；增加代次检查，旧调用不继续推进新局；补充测试通过。
- 测试使用临时 InputSettings 副本和 GameView 焦点，避免后台 Editor 丢弃模拟输入。最终完成后退出 Play，并打开原 PostOffice 编辑场景；没有写入 InputSettings、正式场景或 Build Settings。
- K1 早期移动探针未通过的原因是原 Q1 入口笔记仍持有输入锁。沿用它已有的最短展示与关闭回调释放后，原控制通过。没有跳过或更改 Q1 逻辑。
- 未知 ID／类型／英文 key 的诊断为测试预期。失败的中间探针用于修复或调整环境，不作为通过证据；上表仅引用最终 COMPLETE 日志。

## 4. Kx 保护及版本范围

已核对提交 331473 的共用 API。Kx 的 Q1、Player、WorldInteractionQuery、ObjectInspectionPresenter、InspectionInputAdapter、DialogueSequencePlayer、SubtitlePresenter、GameSessionState 和 MemoryCaptureService 不作修改。S01 仅扩展 Henry 的生命周期／输入门与占位呈现；原八封内容、材质、翻面、拖拽、章和篮业务保留。

`CompactDistrict.unity` 当前 haveRev=2、headRev=4；本次保持本地 #2 的开始基线，没有 sync 或保存该场景。Q1DeliveryController 与 GameSessionState 为 haveRev=headRev=1。运行时观察到原 Q1 Controller 与入口笔记；本次仅验证上述 K1 行为及 API 兼容，没有跑完整正式 Q1 投递／截图，也没有声称 #4 场景已 Play 验收。DevPlan K2 保留未勾选。

原 PostOffice 场景及 meta 与 depot 相同，CompactDistrictTestPlayer 仍为 checkout 但内容相同；未自动 revert 用户的开单状态。保护 SHA 列表保留一次重复的 Player 项，报告按 14 个唯一文件计。

## 5. 可运行入口、故事对应与未验收项

- `Assets/Scenes/H1SharedGameplaySample.unity`：脚本与 UI 已挂好，打开 Play；WASD／鼠标，靠近信箱后点击，约 1 秒后点击或 Esc 返回；F1 工具启动对白／视频／静帧、语言切换、重开及跨场景。
- `Assets/Scenes/H1SharedGameplayContinuation.unity`：同局读取与明确新局；由主示例 F1 工具切入不需要改 Build Settings。
- `Assets/Scenes/PostOffice.unity`：S1SharedBridge／共用 Presenter 在 Awake 绑定，无需手动挂脚本或修改信件引用；保持原 S01 路线。
- 交接说明：`Docs/H1SharedGameplayHandoff.md` 包含实际 Hierarchy、字段与默认值、最小 C#／Inspector 接入和每项验证。

| 共用能力 | GameDesign 消费流程 |
| --- | --- |
| 检查／控制 | Q1 信箱、S06 笔记；S01 保持专用翻信 |
| 进入／退出／停留及可中断对白 | Q2 留听／离开、S08 节点；示例不实现正式 NPC 分支 |
| 条件 UI／方向标记 | Q1 搜索撤除与门标记、Q2 继续听隐藏目标 |
| 同局状态／新局 | S01 教程实际事件、后续 S06／Q1–Q3／S08／S10 交接 |
| 占位／静帧 | S01 V00／V01 实际接入；后续 V02–V10 的呈现入口 |
| 文本／空音频 | 全局 EN／ZH 和 MUSIC／AMBIENT／SFX／VO／PA 路由 |

正式声音／VO、正式 VideoPlayer 片源接入、NPC 演出、完整 KO、本局之外的存档／截图恢复、V09 组合、Player 构建与完整 Q1 任务均未在 H1 验收。`replacementClip` 是配置预留，当前实现只播放占位／静帧。H3 的 S02–S04 串场独立实施，前置 H2 已满足；无需等待 Kx 反馈。

本 change 新文件执行 P4 Add，已有修改保持 Edit；提交由 Henry 审核执行。完成 apply 后仍为 active change，不自动同步主规格或归档。
