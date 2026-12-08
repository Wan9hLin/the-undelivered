## 1. 录音与现行对白核对

- [x] 1.1 按运行时顺序逐句对照六个角色的 31 个 NPC 节拍、当前英文字幕、已接入 WAV 和附件候选。核对 Q2 的三个开场节拍及短反应词，记录每条的确定映射、已有版本、缺漏和跳过原因。
- [x] 1.2 按逐句表从附件准备经核对的录音。检查需剪切片段的进出点、内容完整、可听度与峰值，保留附件原始录音，确认每个输出 WAV 只包含目标发言。

## 2. Ch2_Dev 配音

- [x] 2.1 接入 Q1 洗衣店、便利店和 Henry 对应录音。检查通过当前键能加载全部已选素材，玩家询问、继续按钮、走位、接信及完成事件按原顺序运行。
- [x] 2.2 接入 Q2 Madeleine 的开场反应和后续对话。检查三个开场录音分别在其字幕和道具阶段播放，后续台词不混入玩家发言，提交任务完成仍遵守原持物条件。

## 3. Ch3_Dev 配音

- [x] 3.1 接入蓝屋住户四个节拍与售票员三个节拍。检查场景对白引用和字幕 ID 一一对应，售票交谈及时间表两条信息来源仍执行原流程。

## 4. 手动验收与交付

- [x] 4.1 在 Unity Editor 从最终场景 `Ch2_Dev_withNPCs` 和 `Ch3_Dev_withNPCs` 触发六位角色与 Bodhi 的完整对白。以可听录音对照字幕，检查洗衣店老板的英、中字幕、蓝屋按 E 后开门并由住户走出，从搬走直接接岛屿线索，以及分页、Next、暂停继续、取消重试和章节重开。确认录音走 Master／VO，换句后没有旧语音，Q1／Q2 完成与 S08 查询按原条件推进。
- [x] 4.2 交付核对结果及改动清单。按角色、对白 ID、英文原文报告缺录或不符的录音，列出未采用的附件及原因，标明受影响的音频、场景引用、配置和未验证项目。

## 5. Bodhi 配音与洗衣店字幕

- [x] 5.1 核对并导入 20 段 Bodhi 现行对白。核对 Ch2_Dev 的 12 个动态资源名和 Ch3_Dev 的 8 个场景引用，将缺少录音的蓝屋对白列入交付记录。
- [x] 5.2 按录音更新洗衣店老板指路句的英文和中文本地化条目，核对键和说话人标签。
- [x] 5.3 验证新增资产、录音和场景引用的对应关系，记录文件和复听范围。

## 6. 移除蓝屋未配音追问

- [x] 6.1 从场景和英、中字幕移除 `S08-HOUSE-03`，同步更新运行时校验和 Editor 配置顺序。静态核对 8 句原有配音、cue ID 和末句完成条件，手动验证并入 4.1。
- [x] 6.2 将删句同步至最终场景 `Ch3_Dev_withNPCs`，静态核对 8 句顺序和原 cue ID，修复交互在敲门前被对白校验拒绝的问题。
- [x] 6.3 对照两个 Dev 场景与正式 withNPCs 版本，核对 NPC 替换、任务、声音、章节交接和构建启用项，将 Ch3 蓝屋与售票员的 8 个 Bodhi 配音引用同步到正式场景。

## 实施记录 · 2026-11-19

按两个场景实际调用的对白 ID、现行英文字句和附件的本地英文转写逐句核对。Ch2_Dev 通过已有资源名接入 24 条，Ch3_Dev 通过已有场景 GUID 引用接入 7 条。下表按 ID 顺序列出已替换的文件名，附件数字对应角色目录下的 WAV 文件名。

| 角色 | 已替换 WAV 的对白 ID | 附件目录和文件号 | 跳过的文件号 |
| --- | --- | --- | --- |
| 洗衣店老板 | `DLG_Q1_LAUNDRY_` 02／06 | `Laundry_Owner` 2／4 | 1／3／5 |
| 便利店老板 | `DLG_Q1_CONVENIENCE_` 01／04 | `Store_Owner` 1／3 | 2／4／5 |
| Henry | `DLG_Q1_ELDER_` 02／04／07／10／11／12／14／16／19／20 | `Old_Man` 2／4／6／7／8／9／11／12／13／14 | 1／3／5／10 |
| Madeleine | `DLG_ROSE_BADGE_` 02／02_BADGE／02_SURPRISE／04／05／06／08／09／10／13 | `Hotel_Owner` 2／3／4／5／6／7／8／9／10／12 | 1／11 |
| 蓝屋住户 | `S08-HOUSE-` 02／04／06／08 | `Blue_House_Resident` 2／3／5／7 | 1／4／6／8 |
| 售票员 | `S08-TICKET-` 02／04／06 | `Ticket_Seller` 2／4／6 | 1／3／5／7 |

首批按 NPC 范围处理，跳过的 20 个玩家文件已在后续 Bodhi 批次接入，见下文。31 个 NPC 节拍都有对应录音。以下记录首批发现的措辞差异及两句待实听的开头。

| 对白 ID | 游戏英文字幕 | 附件核对结果 |
| --- | --- | --- |
| `DLG_Q1_LAUNDRY_06` | Well, you could try the convenience store owner next door. He can help. | Bodhi 批次已按录音更新英、中字幕。 |
| `DLG_Q1_CONVENIENCE_04` | He’s in Apartment 302, in the old building covered in ivy in the block behind here. | 开头有简短应答，302、常春藤和后面街区的地址信息一致。 |
| `DLG_Q1_ELDER_14` | I didn’t tell her because she’d worry. | 开头带 “No”。 |
| `DLG_ROSE_BADGE_02_BADGE` | Wait… this badge! | 多次识别到 “this badge”，已接入对应的徽章反应。开头的 “Wait”／“What” 待实听。 |
| `DLG_ROSE_BADGE_02_SURPRISE` | What’s it doing here? | 多次识别到 “doing here”，按紧随徽章的反应节拍接入。开头几个词待实听。 |
| `DLG_ROSE_BADGE_09` | “Now I’ve found the courage to follow my dreams. The rose really did bloom.” | 转写为 “Now I found…”，其余关键信息一致。 |
| `DLG_ROSE_BADGE_10` | That boy… he remembered all along. | 开头带 “Oh”。 |
| `S08-HOUSE-06` | No. I’m not even sure they’re still there. | 开头带 “Well”。 |
| `S08-TICKET-06` | Yes. You can buy it here. You will need to pay for the ticket yourself. | 录音使用 “you’ll need to”。 |

交付文件为 `Assets/Resources/Sounds/NPCDialogue/` 下表列的 31 个同名 WAV 以及本任务清单。使用附件对应的整句，转成与原资源一致的 44.1 kHz 单声道 PCM16，不改音高或速度。逐个核对输出哈希、时长与峰值，范围为 0.84–7.44 秒、−18.1 至 −5.1 dBFS，无削波。验证 Ch3 的 7 个场景引用和各个 WAV GUID 对应。两章场景、音频导入设置、对白脚本、字幕和 VO 路由保持原状。Perforce 核对 31 个 WAV 已开单且内容已变更。

Unity Editor 实听属于 4.1。依次触发 Ch2_Dev 的洗衣店、便利店、Henry、Madeleine，以及 Ch3_Dev 的蓝屋住户、售票员。让 Madeleine 的三句开场自然播完，核对音频与接信、取徽章及后续反应。随后任意一段验证 Next、暂停／继续和中断，观察旧声音是否停止，并核对 VO 静音开关。

## Bodhi 与洗衣店字幕补充记录 · 2026-11-19

20 个新增 WAV 及各自的导入设置位于 `Assets/Resources/Sounds/NPCDialogue/`。下表的 ID 与附件编号按顺序对应。新增录音为 44.1 kHz 单声道 PCM16，原速，时长 1–5.04 秒。

| 交谈对象 | Bodhi 对白 ID | 附件目录和文件号 |
| --- | --- | --- |
| 洗衣店老板 | `DLG_Q1_LAUNDRY_` 01／04／08 | `Laundry_Owner` 1／3／5 |
| 便利店老板 | `DLG_Q1_CONVENIENCE_` 02／05／07 | `Store_Owner` 2／4／5 |
| Henry | `DLG_Q1_ELDER_` 01／03／06／13 | `Old_Man` 1／3／5／10 |
| Madeleine | `DLG_ROSE_BADGE_` 01／11 | `Hotel_Owner` 1／11 |
| 蓝屋住户 | `S08-HOUSE-` 01／05／07／09 | `Blue_House_Resident` 1／4／6／8 |
| 售票员 | `S08-TICKET-` 01／03／05／07 | `Ticket_Seller` 1／3／5／7 |

Bodhi 的 20 段已核对接入。洗衣店的第二句玩家录音及购买船票提问带有轻微语气词，使用原录音。缺录的 `S08-HOUSE-03`（“Do you know where they moved to?”）按后续确认纳入第 6 节移除。

Ch2_Dev 使用原有资源名加载。Ch3_Dev 仅填写对应的 8 个语音引用，静态核对每个新 GUID 与对白键、7 个原 NPC 引用和蓝屋缺录句保持正确。洗衣店老板的字幕仅更新 en／zh 两个 `DLG_Q1_LAUNDRY_06` 条目，保留说话人标签。中文为“嗯，你可以问问隔壁便利店的老板。他能帮上忙。”

Perforce 已核对 20 个 WAV 与 20 个 .meta 为待新增，两份字幕和 Ch3_Dev 场景已开单。已核对音频哈希、原 31 段 NPC 资源及 Ch2_Dev 场景。Unity Editor 实听见 4.1。

## 蓝屋追问移除记录 · 2026-11-19

从 `Ch3_Dev.unity`、英文和中文字幕移除 `S08-HOUSE-03`。运行时检查与 Editor 配置工具共享八句顺序，配置工具按原键和 cue 保留对应的对白设置。静态核对场景仅移除该对白块，两份字幕各仅移除同一个键，八句保留原音频 GUID，最终 cue 仍为 `house-line-8`。Unity Editor 验收并入 4.1，检查从“他们搬走了”直接进入岛屿线索，并在读完末句后解锁后续查询。

## 最终场景蓝屋交互修复 · 2026-11-20

最终构建启用 `PostOffice`、`Ch2_Dev_withNPCs`、`Ch3_Dev_withNPCs`。最终 Ch3 场景曾带有旧九句数据，按 E 进入蓝屋处理时，共用脚本的八句校验会在敲门前终止流程。移除最终场景里的 `S08-HOUSE-03` 后，已静态核对蓝屋八句与脚本顺序和 cue 完全一致。4.1 的现场复测在最终场景进行，检查住户开门出场、末句后可继续查询。

## 正式场景与 Dev 场景对照 · 2026-11-20

- Ch2 按 Unity 对象 ID 比对。Q1／Q2 配置的差异来自新任务角色、碰撞体、动画组件与徽章持物位置。人群、任务问号和 V08 跳过按钮是正式场景的新增内容。两套场景使用同一任务控制器、对白键和开门／脚步／环境音播放路径。进第三章由运行时交接组件载入最终 Ch3。Ch2 场景对照未发现需要补同步的任务或配音内容。
- Ch3 按对白键从 Dev 同步 `S08-HOUSE-01/05/07/09` 和 `S08-TICKET-01/03/05/07` 的 8 个 Bodhi 配音引用。核对 15 个现场对白引用和 WAV GUID，场景本轮仅补这 8 个字段。新版角色、蓝屋路线、选项和结局依据正式场景现有绑定。
- 构建列表和章节交接路径均核对为 `PostOffice → Ch2_Dev_withNPCs → Ch3_Dev_withNPCs`。Unity 实机验收见 4.1，含 Q1／Q2 完成、V08 自然或跳过进入 Ch3、蓝屋按 E 开门出场及对话、售票员和岛屿查询。此次未运行 Player 构建。

## 正式场景 Play 验收 · 2026-11-20

- Unity 6000.3.23f1 中使用临时站位和模拟键鼠复测。正式 Ch2 的洗衣店、便利店、Henry、Madeleine 与 Bodhi 共 36 个配音节拍通过。洗衣店和其余任务均核对 E 入口，英、中字幕均与 “He can help.” 对应。检查 Next 与分页、Tab 暂停续播、F5 中断重开及旧音清理。Q1／Q2 送信完成后 V08 自然播完，带着两项送信结果进入正式 Ch3。
- 正式 Ch3 以 E 敲蓝屋的门，门旋转打开，住户走出。验证取消时住户退回、门复位且未记录线索，重试后八句走完。原 S08-HOUSE-03 已跳过，岛屿线索在末句后写入。售票员七句和独立时刻表入口均推进到 S08 费用便条。章节重开清除了线索、对白与便条状态。
- 两章共 51 段不同录音在各自字幕触发时匹配到正确片段，VO 音源及监听器均测得音频信号，Master／VO 路由有效。录音内容沿用本变更的逐句素材核对，本轮 Play 使用音频信号检测。场景载入有环境 BoxCollider 负缩放警告，Henry 出场有避障缩短提示，以上流程均完成。
- 退出 Play 后保留原正式 Ch2 编辑场景。正式场景和构建设置文件哈希一致。本次未运行 Player 构建。
