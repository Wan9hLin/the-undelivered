# Proposal

## Why

Henry 的 S01／H2 已完成。2026-10-01 复查提交 331473，Kx 已实现共用检查、对白、字幕、会话标志及截图服务，并在 Q1 接入。H1 复用这些接口，补齐控制所有权、类型扩展、条件显示、演出、空音频总线及独立示例，为 Henry 后续 H3 提供基础。Henry 明确要求保留 Kx 的逻辑、不等待 Kx 反馈。

## What Changes

- 复用 Kx 的 `WorldInteractionQuery`、`ObjectInspectionPresenter`、`DialogueSequencePlayer`、`SubtitlePresenter`、`GameSessionState` 及 Player 已有外部控制入口；通过新增适配层补齐 H1，不修改 Kx 脚本、Q1 逻辑或 CompactDistrict 场景。
- 提供自动对白与外部中断：默认行间停顿约 1.5 秒，场景可指定长停顿；移开视线仍继续，离开已启用的范围才中断，字幕约 0.3 秒后清除；完成与中断分别通知。
- 提供按既有 `FLAG_*` 等 ID 读写的本局状态、变化通知、段落切换和新局清理；接入 S01 教程完成及 Restart 事件，跨场景继续同一局时保留状态。
- 提供条件 UI／方向标记的显示、暂时隐藏和恢复接口，示范检查后解锁目标、继续听对白时隐藏标记；不添加选择按钮、倒计时、距离或善恶评价。
- 提供可配置编号与时长的全屏视频占位、静帧展示、播放结束回调、遮挡下准备及输入／UI 恢复；S01 接入后继续遵循已归档主规格的时序与交互。
- 建立 MUSIC／AMBIENT／SFX／VO／PA 五路空音频总线及接入接口，MUSIC 默认静音；按 Henry 已有要求，当前不接入或播放临时音效、VO 或视频声轨。
- 交付独立白模 `H1SharedGameplaySample` 和状态延续小场景，展示移动／检查、自动对白、中断、条件标记、视频／静帧、跨场景状态与新局重置；提供逐物件挂脚本、参数、调用方式、预期画面及对应故事流程的接入文档。

## Capabilities

### New Capabilities

- `shared-gameplay-foundation`: 可复用的输入控制、通用检查、对白、运行状态、条件 UI、视频／静帧和空音频总线契约。
- `h1-handoff-sample`: 面向 Henry／Kx 的独立示例、S01 桥接验证与可复现接入说明。

### Modified Capabilities

无既有产品行为要求变更。继续满足 `postoffice-s1-opening`、`json-localized-text` 和 `compact-district-graybox` 主规格；K1 原街区的正式任务接入归 K2。

## Impact

- **脚本／API**：新增 H1 适配组件和示例组件，仅扩展 Henry 的 S01 生命周期与占位呈现。Kx 的库、Player 和 Q1 作为受保护基线；已有七个会话标志直接读写其存储，新增类型状态由 H1 扩展，统一使用已有会话代次和新局入口。
- **场景／资源／Prefab**：新增独立示例场景、简单 cube／plane／capsule 占位与示例配置、共用播放器／UI 配置及含五组的 AudioMixer。PostOffice 的共用服务绑定如需保存，列入 apply 审核清单；样例使用专属配置，正式街区资产接入由 Kx 的后续 change 承接。
- **文本／依赖**：示例文本使用现有 EN／ZH JSON 与稳定的 `DLG_H1_SAMPLE_*`／`OST_H1_SAMPLE_*` 开发示例 key；复用现有中文字体。Unity 为 `6000.3.23f1`，沿用现有 Input System、uGUI／TMP 和 URP；不需要新增 Package 或对话插件。
- **验证／交付**：以实现、独立示例及 S01 回归为交付标准，真实记录未验收项。Henry 已取消 Kx 反馈门槛；记录接口兼容检查与该决定，不代签 Kx 验收。实施结束按真实状态回写 DevPlan，K2 等正式任务不自动勾选。

### 设计依据与故事对应

权威依据为 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 的 §2 H1 交接与 §3 H1／H6 分工，以及 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` 的 §7 共用规则。已查阅 `../docs/undelivered-design-bible/05_systems.zh-CN.md` 的检查、对白、标记、视频与状态章节，以及 `11_tech_notes.zh-CN.md` 的现有技术边界。

| 能力消费者 | 查阅章节 | 本 change 的边界 |
| --- | --- | --- |
| S01；后续 S02／S04 | `04a_scenes_ch1.zh-CN.md`：S01、S02、S04 | 实际桥接现有 S01；H3 使用接口，后续故事串场另做 |
| 后续 S06／Q1／Q2／Q3／S07 | `04b_scenes_ch2.zh-CN.md`：Q1 检查、Q2 退出／停留与标记；其余消费者见 GameDesign 对应章节 | 以检查／中断示例验证接口；正式门口、交信、挎包及截图由 H4／K2–K4 接入 |
| 后续 S08／S10 | `04c_scenes_ch3_epilogue.zh-CN.md`：S08 范围与状态、S10 转椅及复用 | 提供可配置进入／退出／停留和状态接口；不交付最终选择、自动视线或第五篮流程 |

### 冲突、假设与待确认

- 补充规范仍描述右键翻信、错篮也接受、无限重复信和点击触发纸鹤；这些已由 Henry 的明确交互决定及 S01 主规格替代。H1 桥接保留左键拖动翻面、正确篮才入、八封无重复及自动纸鹤接缝；S01 翻面／E 提示是已批准的检查例外，不作为其他场景常驻教程。
- 通用物件检查按 GameDesign 的“近距离且视线对准”启用，默认约 3m 与中心约 ±5°；S01 已有检查门槛独立保留。此默认值是可配置的实现起点。
- `11` 中 VO 中断可淡出 0.1 秒的建议与 GameDesign／`05` 的立即停止不同，本方案采用立即停止、字幕约 0.3 秒清除；当前无声音素材，先交付生命周期接口。
- 截图仅内存与跨重启检查点存在已知冲突，持久化存档、截图捕获／V09 组合、完整 KO 文本和发布配置按 DevPlan 留在 H6／相应场景任务；H1 提供本局状态及静帧展示，不宣称已解决跨重启恢复。
- 示例是开发用途，使用简单模型和明确示例文本；正式对白、NPC 表演、视频制作、Sound Design 与三章主线接通均不计作本 change 已交付。
