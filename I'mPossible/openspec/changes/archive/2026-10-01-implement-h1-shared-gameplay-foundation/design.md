# Design

## Context

动机与范围见 `proposal.md`，行为契约见本 change 的两份 specs。Unity `6000.3.23f1`，现有工程采用 Input System `1.20.0`、URP `17.3.0`、uGUI `2.0.0`／TMP。

| 已有实现 | 可复用部分 | H1 缺口 |
| --- | --- | --- |
| `S1OpeningController`／`S1RunState` | 完整分信、坐姿环顾、实体翻信、V00／V01 占位、重开 | 服务与阶段事件主要为私有实现，缺少跨场景接入契约 |
| `CompactDistrictTestPlayer` | CharacterController 步行、水平鼠标转向、±80° 俯仰 | 检查／视频占用控制和光标恢复需受外部统一管理 |
| `LocalizationManager`／`LocalizedTMPText` | EN 默认、ZH 回退、运行时刷新、JSON 校验 | 示例文本及动态对白／视频绑定；现有 manifest 仅 EN／ZH |
| 三份现有主规格 | S01、K1 与本地化验收基线 | 本 change 的两个新能力尚无实现 |

2026-10-01 复查提交 331473：Kx 已交付 WorldInteractionQuery、ObjectInspectionPresenter、InspectionInputAdapter、DialogueSequencePlayer、SubtitlePresenter、GameSessionState 和 MemoryCaptureService。以下新增 H1 组件均调用这些现有接口；Kx 文件和正式街区场景不作修改。尚需补齐的是控制所有权、类型扩展、条件显示、演出、空音频总线与独立示例。

## Goals / Non-Goals

**Goals:**

- 组件可由 Inspector 引用或少量 C# 调用接入，Kx 使用检查／对白时不依赖 S01 控制器。
- 生命周期由明确的开始、完成、中断／取消和重置事件表达；相同事件只消费一次。
- 保持既有场景控制器的职责，逐项把输入占用、呈现和状态通知接到共用服务。
- 用独立样例验证相机／输入恢复、取消竞态和跨场景状态，再由 S01 回归验证实际复用。

**Non-Goals:**

- H3 主线、NPC 表演、S08 选择、S10 第五篮、正式视频及声音内容不在本 change 实现。
- 不建设独立存档系统、截图捕获／V09 编排、第二套本地化或新的对话插件；H6 与后续场景有明确分工。
- 不把 H1 示例当作 K2 正式任务接入，或因样例跑通就勾选双方联调。

## Decisions

### 1. 使用小型场景服务与事件，复用现有移动和分信

新增代码归 `ImPossible.Shared`，按状态、交互、对白、呈现、音频与 Samples 分组。使用 MonoBehaviour／可序列化配置和普通 C# 事件；需要 Inspector 接线的边界提供 UnityEvent 适配，不建立任意字符串全局消息总线。

站立示例通过 SharedPlayerAdapter 调用 CompactDistrictTestPlayer 已有 SetInspectionInputSuppressed／SetCursorLocked，不修改该脚本。其现有入口同时抑制移动与环顾，检查／视频请求覆盖两者；独立通道提供 UnityEvent 供其他控制器接线。S01 坐姿算法与信件业务仍在原组件中，只连接输入门、阶段事件和呈现。

### 2. 输入占用以所有权释放，避免一个面板解锁全部操作

`PlayerControlGate` 管理移动、环顾、物件点击与光标策略。调用方通过占用句柄请求禁用所需通道，关闭或取消时仅释放自己的句柄；每个通道按所有未释放请求计算是否可用。底层 Player 适配器负责实际禁用输入，业务计时不随输入锁意外暂停。

`SharedInteractionController` 消费打开／关闭检查的点击与 Esc，使同一输入不同时开关特写、触发站立控制器的重新锁光标或穿透视频。进入／退出时记录并恢复原控制模式、相机位置／朝向／FOV 与光标焦点。新局、禁用对象和场景卸载统一取消相关句柄。备选是多个脚本直接设置 `enabled`，它无法正确恢复重叠占用，故不采用。

### 3. 通用检查与范围触发由配置驱动，S01 信件走专用路径

`InspectableTarget` 配置 ID、视觉根、实体／静帧内容、文本 key、距离、角度、强调开关与最短展示时间；中心检测先确认距离、视线及遮挡。通用高亮使用当前渲染器可用的颜色属性，退出后还原，避免引入后处理或额外 Shader。视觉子对象是可替换内容，交互根保留 Collider 和组件。

特写复用 Kx ObjectInspectionPresenter；固定物件显示视觉代理，实体检查保存并恢复 Transform。最短展示时间未达到时沿用已有关闭排队语义，约 1 秒后才关闭并提交完成事件。取消不算完成。S01 使用自己的左键翻面、速率上限及按 ID 保存的检查记录。

`InteractionZone` 配置 `TRG_*`、指定 Player、进入／退出／连续停留、一次性及启用状态；以 Player 根去重多 Collider。停留采用时间累计，退出时清零；不使用 NPC 是否处于镜头中心作条件。场景决定何时启用可中断阶段、退出后如何回应，共用组件不自动决定 Q2 或 S08 的剧情分支。

### 4. 对白和呈现采用有代次的可取消运行

SharedDialogueDefinition 引用 Kx DialogueLine 数组，SharedDialogueAdapter 调用既有 DialogueSequencePlayer／SubtitlePresenter。保留其 DLG key、显示时间、默认 1.5 秒／显式 3 秒停顿、可选 VO、cue 与本地化刷新行为，不建设第二套对白播放器。

适配层提供 Play、Interrupt、CancelForReset，Started／Completed／Interrupted 及 cue。普通中断沿用现有播放器立即停止 VO、约 0.3 秒清字幕及所有者防护；重开取消清除本适配器字幕，不提交完成。新局订阅统一宿主，防止旧运行推进。

字幕、检查内容和视频字幕由不同 Presenter 管理。同一字幕通道只允许一个所有者，视频遮挡期间一般 HUD 隐藏。范围检查不依赖相机朝向，移开视线继续播放。备选为逐句按钮或完整 Ink／Yarn 集成；现有顺序对白与外部中断需求由轻量服务即可满足，无需新增依赖。

### 5. 本局状态独立于 Unity 场景和场景业务状态

SharedGameSession 保留 DontDestroyOnLoad 宿主，RunGeneration 使用 GameSessionState.Generation，BeginNewRun 调用其 BeginNewGame。SharedStateStore 对其七个已注册 bool 直接委托读写和变化事件；其他 bool／有限 int／路线只存扩展值，收到已有 SessionReset 后清除。由此 Kx 和 H1 对同名标志只有一个值，已有截图清理及会话逻辑保留。普通切段不重置；错误 ID／类型不静默插入。

事件为 `StateChanged(id)`、`SegmentEntered(sceneId, segmentId)`、`RunReset`。同值写入不再次通知；订阅者启用时先读取当前值，禁用时解除订阅。状态模块只保存值与发通知，不自动用统计标志阻止剧情，不代替 S1RunState 的处理信件判定。

`S1SharedBridge` 在现有新局、第五封有效入篮后的教程完成、V00／V01 开始结束和 S01 终点边界接入。教程完成写 `FLAG_S01_TUTORIAL_DONE`，由真实动画完成边界产生一次；Restart 建立新共用状态。普通段落切换不会调用新局；未来 S10 接入需使用其场景驱动而不是再次启用 S01 开局控制器。

备选为直接把所有字段放入 S1SessionMemory，后续 Kx 需要引用办公室业务程序集，且无法区分全局本局状态与单封信记录，故不采用。跨重启保存与截图结构留 H6，不写 PlayerPrefs 存档。

### 6. 条件 UI 分开管理“目标有效”和“当前被隐藏”

`ConditionalWorldMarker`／`ConditionalUIBinding` 读取注册状态并监听变化；临时隐藏使用所有者句柄，恢复时重新评估目标是否仍有效，避免恢复已取消的旧目标。示例分别演示搜索区域、门上小标记与下一目标：检查完成后前者收起；继续听期间后一目标隐藏；段落结束后按当前状态恢复。

仅提供显示控制接口，Q1–Q3 的正式任务完成、目标建立和清理仍由 Kx 场景驱动调用。办公室、Noah 和第五篮没有默认标记或自动高亮。备选是只缓存 `activeSelf`，会在播放期间状态改变时恢复错误显示，故不采用。

### 7. 复用 S01 占位呈现逻辑，配置接缝与准备回调

提取现有全屏占位的布局、字幕与计时到 `SharedSequencePresenter`，保留 S01 对 V00／V01 的原参数及回调顺序。配置包含编号、时长、入口／出口相机锚点、直接切换或淡出、淡出秒数、字幕行和可选静帧纹理。正式片源字段可留空；本 change 不引入视频编码决策或声轨。

`Play` 返回本次运行句柄；`BeforeReveal` 在开始淡出或移除遮挡前执行一次，即使长帧越过窗口也先补做；`Completed` 与 `Cancelled` 分开。结束与取消恢复该句柄持有的输入和 UI；取消不执行正常的剧情推进。S01 的 V00 18 秒直接切入、V01 10 秒及淡出前纸鹤／自动信就位继续使用原参数与 `onBeforeReveal`。

静帧只展示传入纹理和配置时长，示例可使用新建简单图片；CAP 捕获、V09 选择映射及跨重启图片恢复不在此实现。备选为复制 S01 占位逻辑到每个场景；独立副本难以保证取消和回调顺序，故提取共同呈现部分。

### 8. 单个 Mixer 提供五路空总线，当前无声音内容

使用 Unity 自带 AudioMixer，Master 下建立 MUSIC／AMBIENT／SFX／VO／PA 五组，暴露各组音量／静音控制，MUSIC 初值为静音。`SharedAudioRouter` 提供路由和停止某个 VO 请求的接口；没有引用时正常跳过声音，不能因缺素材卡住对白。当前样例及 S01 不分配或自动生成音频素材；资源完成后由 Sound Design change 接入。

不安装 FMOD／Wwise。该结构满足 DevPlan H1 的分组要求，并支持后续静默场景独立关闭 MUSIC；未来对白 VO 停止不连带停止环境声或广播。

### 9. 两个独立样例入口和交接文档

`Assets/Scenes/H1SharedGameplaySample.unity` 使用 plane、cube 信箱／门、capsule NPC 占位及两个范围。通路依次提供检查、对白停留／离开、目标隐藏恢复、占位／静帧与状态延续；对象名称、调试观察器与说明牌明确标为 H1 开发示例。示例 key 为 `DLG_H1_SAMPLE_*`／`OST_H1_SAMPLE_*`，仅新增 EN／ZH 条目，保留既有本地化回退及 K1 标牌。

`H1SharedGameplayContinuation.unity` 只读显示同一局状态并提供开发新局入口。Editor 示例驱动可按明确 SceneAsset 路径在 Play 中切换，不要求添加到正式构建场景或执行构建；运行时正式加载适配入口由后续场景配置。开发驱动与观察工具放在 Samples／Editor 范围，正式场景不自动创建开发 HUD。

Docs/H1SharedGameplayHandoff.md 包含实际接口、Hierarchy、引用、最小接入、操作与故事映射。Henry 于 2026-10-01 明确取消 Kx 反馈门槛；交付记录写明该决定和保护基线的兼容检查，Kx 验收状态保持未声称。H1 样例不代替正式门口动画或剧情全文。

## Risks / Trade-offs

- [提取视频呈现改变已验收 S01 接缝] → 保持调用参数与准备回调，只调整呈现所有者；用原快速／20 秒、V01 与 Restart 路线人工回归。
- [检查关闭与 Player 的 Esc／点击锁光标同时触发] → 控制门统一消费输入，旧光标处理在占用期间暂停，关闭后恢复原模式。
- [多个系统互相抢字幕或解锁控制] → 使用运行代次、明确通道和所有权句柄；手动复核中断立即新播、检查叠加视频、播放中重开。
- [队友修改街区 Player 或增加已有服务] → apply 前重新盘点与 checkout 核对；公开接口按兼容方式增补，CompactDistrict 场景运行验收保持独立。
- [H1 规模较宽、样例通过被误当正式主线完成] → tasks 分成小任务与消费者映射，正式 H3／K2–K5 仍使用自己的完成条件。
- [正式文本、KO、VO 尚未完整交付] → 采用明确样例文字与 EN／ZH 既有服务，登记缺素材；不编造故事译文或无声演示的 VO 验收结果。

## Migration Plan

1. 在 apply 中复查盘点，记录已有实现与桥接点；先完成共用服务及独立样例。
2. 分别接入 S01 阶段事件与占位呈现，核对原参数、已有交互与材质映射。
3. 按 tasks 复核样例和 S01，记录真实结果；不等待 Kx 回复，不将接口检查写成 Kx 亲自验收。
4. 汇总接口与剩余正式素材／H6 项后回写 DevPlan。propose 阶段不修改项目文档。
5. 若接入造成回归，由用户在 Perforce 回退本 change 受影响脚本／场景并移除新增服务绑定；原 S01 归档与主规格保留为行为基线。不能仅关闭某一桥接而把未通过的对应任务标为完成。

## Open Questions

正式美术、对白时长、VO、片源编码与完整 KO 文本的交付时间待团队确定；均不阻塞当前无声 H1 示例。截图和检查点跨重启方案仍由 H6 确认，本 change 不作持久化决策。
