## Why

Street 当前可直接进入送信演示，玩家缺少 Emilia 去世以及 Bodhi 为什么接手她的信件的上下文。从用户提供的八张图片中使用七张（跳过无字幕黑屏 p4），在 Street 场景内、玩法开始前自动讲述这段故事，让送信有明确的叙事动机，并在重开 Street 时重新建立上下文。

## What Changes

- 在 `Assets/Scenes/CompactDistrict_dev.unity` 中新增第二章静帧导览，按 `Assets/Resources/PreviewPics/` 中 p1、p2、p3、p5、p6、p7、p8 的文件名数字顺序播放，跳过 ch2-p4；不采用附件上传顺序。顺序为事故、带字幕黑屏、葬礼、空房、手持信件、Emilia 回忆、再次手持信件。
- 自动播放图片和字幕，完成后才开放 Street 移动、环顾、交互与任务界面；每次重开 Street 从 p1 重播。本次不建立 PostOffice 到 Street 的场景连接。
- 字幕采用 Bodhi 第一人称回忆，明确死亡、失去“下次”、留下的信和今天出发；p7 是过去的记忆，不能被读成 Emilia 复活。改变表现为开始行动，后续 Q1–Q3 仍承担观察、倾听和尊重的练习。
- 提供可审核的中英文字幕与逐张时长。按用户调整，各图时长缩短至原来的 80%，七段共 33.6 秒，最后淡入 Street 约 1 秒；不新增音乐或配音，保留 p2 的字幕黑屏；自动播放默认无快进或跳过。图片时长和跳过 p4 是用户明确要求；静音、无快进按钮仍为实现默认值。
- 播放时保留现有 ESC 暂停／重开／回 PostOffice 入口；暂停冻结导览计时，恢复续播。结束、取消和重开分别处理，防止残留遮罩、输入占用或旧回调。

## Capabilities

### New Capabilities

- `street-chapter-two-intro`: Street 内七图自动叙事、字幕、玩法入口阻断、暂停恢复、重开重播和单次交接。

### Modified Capabilities

无。复用现有输入占用、会话与 JSON 本地化契约；Street 独有入口行为由新 capability 描述，不修改通用静帧接口的既有要求。

## Impact

- 预计新增 Street 导览配置／控制器及 `.meta`，在已 checkout 的 Street 场景内配置全屏图片与字幕。按实际接线最小修改 `CompactDistrictDemoController`、`Q1DeliveryController` 等入口／运行时 UI；新增字幕 key 到 `Localization/en.json`、`zh.json`，图片原件复用。
- Unity 已核对为 **6000.3.23f1**。使用现有 uGUI／TMP、`PlayerControlGate`、`SharedGameSession` 和 `LocalizationManager`；不引入 Package、不制作新的图片、视频文件或音轨，也不改 Build Settings、PostOffice Scene、街区几何／NPC Prefab。
- 当前 `CompactDistrictDemoController` 将演示限定 Q1，并在 Q1 完成后等 20 秒返回 PostOffice；此行为保留。非演示模式下既有 Q1–Q3 自由顺序、三信 Hub、便条查看与拒收回包规则同样保留。
- 来源：`../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 S05、S06、Q1–Q3；`../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` H4、K2／K3 和 S06 交接；`../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` §S05、S06、Q1–Q3。
- **与原设计的差异**：原 S05 使用医院死讯 V06、不展示事故，空房 V07 为 25 秒无字幕／旁白；S06 在邮局开储物柜取包。本次用户指定的事故与葬礼图片，以及家中取信、带字幕的短空房段落，构成 Street 独立入口的压缩叙事版本；不声称已实现原 H4，也不删除／重写原 S05–S06 规划。导览不交代事故原因，不把死亡归因于蓝屋约定或 Bodhi 的选择，不确认葬礼中任何人的身份；未来主线连接需要另行避免 S05–S06 重复讲述。
- 本次 propose 只新增规划文件。实施阶段交付 Editor 手动验收步骤和文件清单，不把 Unity 编译、自动化测试或 Player 构建列为必需任务。
