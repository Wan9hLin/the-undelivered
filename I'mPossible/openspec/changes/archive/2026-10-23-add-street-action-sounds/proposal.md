## Why

用户已经在 `Assets/Resources/Sounds` 提供玩家步行、敲门和开门录音；用户最新要求移除先前追加的通用说话声。将三段动作录音接到实际动作上，让独立 Street 演示有一致、可调的声音反馈；Q1 现有临时合成敲门声同时替换为录音。

## What Changes

- 目标为用户已确认的 `Assets/Scenes/CompactDistrict_dev.unity`（请求中的 street_dev）。按命名接入 `SFX_PLAYER-WALK.wav`、`SFX_DOOR_KNOCK.wav`、`SFX_DOOR_OPEN.wav`，使用原资源引用。
- 玩家实际贴地行走时播放步行录音，停止、撞墙无位移、移动输入被占用、物件特写、暂停及开场图片播放期间停止；恢复行走后重新播放，不因重置出生点产生脚步。
- 在 Q1 便利店与公寓入口的有效敲门动作播放门位置的敲门录音，替换已有合成声。未检查信箱时，公寓入口保留“敲门但不开门”的原行为；重复输入不叠加录音，也不绕过交信条件。
- 便利店与公寓入口开始实际开门时各播放一次开门录音。洗衣店当前仅开始与老板交谈，没有敲门／转门动作，因此不在对话开始时凭空播放这两种声音。
- Street 不添加通用说话声。移除 TextingSound 的场景音源、引用和逐句播放接线，保留原 MP3 资源及字幕、对白时长和演出。
- 三段声音统一接入现有五路 Mixer 的 SFX，提供 Inspector 音量和门声衰减参数；重开、取消、组件禁用和返回 PostOffice 时清理本功能声音，保持导览静音与现有暂停恢复。

## Capabilities

### New Capabilities

- `street-action-audio`: Street 玩家步行、Q1 实际敲门／开门的映射，SFX 路由、重复触发约束和生命周期清理。

### Modified Capabilities

无。现有 Q1 线索／投递、街区演示控制、导览、输入占用和五路音频接口的要求保持，声音行为由新 capability 定义。

## Impact

- 新增街区动作音频反馈组件、幂等场景配置工具及 `.meta`；修改 `CompactDistrictTestPlayer.cs` 的实际位移反馈与 `Q1DeliveryController.cs` 的门动作接线，保存目标场景三段录音绑定。撤回本轮对 `DialogueSequencePlayer.cs` 与 `DistrictDoorTask.cs` 的说话通知／注册改动。复用 `SharedAudioRouter` 与 H1 Mixer，无新 Package、Prefab、音频资源、UI、本地化键或构建配置。
- 已读取 `ProjectSettings/ProjectVersion.txt`：Unity **6000.3.23f1**。沿用当前 CharacterController、AudioSource、输入 Gate、会话 generation 和暂停管理；不改变移动速度、门旋转、NPC 动画、对白节奏或截图时机。
- 场景当前为 `demoEnabled: true` 的 Q1 演示，Q1 完成后原 20 秒回 PostOffice 行为保留；场景中未找到 Q2／Q3 Controller 绑定，本次不扩展任务或生成其门／角色。已存在的其他 Street 对白保持原行为，其门动作音频留给对应场景接入。
- 来源：`../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 S06 街区入口、Q1，以及 §7 声音分路；`../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` H1 音频总线、K1／K2 街区与 Q1、§4 声音与沉默；`../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` §S06“声音的”、§Q1.1、§Q1.2 与“声音的”。这些章节支持街区无音乐、真实门动作反馈与现有线索门槛。
- **文档差异与素材缺口**：GameDesign 和 design bible 仍写 Q1→Q2→Q3 固定顺序，DevPlan 和已同步 `free-order-district-deliveries` 主规格改为自由顺序；本次不改变现有顺序与 demo 范围。设计要求的街区人声／鸟声／河声和关门声不在本批三段素材内，不用开门声充当关门声，也不宣称完成全部 Street Sound Design。
- **假设与待听感验收**：命名只确认用途；步行录音按一段可循环行走序列接入，单次敲门播放完整录音，开门在转动起点播放一次。已读 WAV 头：步行约 1.958 秒、敲门 0.250 秒、开门约 0.958 秒，均为 48 kHz／16-bit／双声道；循环接缝、节奏、起音和相对响度须由用户在 Editor 听感调整，propose 不声称已试听通过。
- **最新范围调整**：根据用户要求移除通用说话反馈；不删除 TextingSound.mp3，不修改 PostOffice 原声音配置。
- 本轮仅创建规划文件并标记 Perforce Add，不修改场景或脚本。实施交付文件清单与 Editor 手动验收步骤，编译、自动化测试及 Player 构建不列为必需步骤。
