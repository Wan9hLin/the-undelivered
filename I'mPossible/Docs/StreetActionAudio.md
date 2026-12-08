# Street 动作声音

目标场景：`Assets/Scenes/CompactDistrict_dev.unity`。对应 OpenSpec：`add-street-action-sounds`。

## 已接入内容

| 资源 | 播放时段 | 输出 |
| --- | --- | --- |
| `Assets/Resources/Sounds/SFX_PLAYER-WALK.wav` | 玩家贴地、实际水平行走时循环；停步、撞墙无位移、检查、暂停、导览和出生点重置时停止 | SFX，2D |
| `Assets/Resources/Sounds/SFX_DOOR_KNOCK.wav` | 便利店／公寓有效敲门时完整播放一次；同一门未播完不叠加 | SFX，门位置 3D |
| `Assets/Resources/Sounds/SFX_DOOR_OPEN.wav` | 便利店／已解锁公寓门真正开始转动时播放一次；保留原等待与动画时长 | SFX，门位置 3D |

用户最新要求去掉说话声：Street 的通用说话音源、MP3 引用与逐句接线已移除，所有 NPC／Bodhi 对白保留原字幕和演出。TextingSound.mp3 原文件和 PostOffice 原声音配置保留。

所有声音只驱动听觉反馈，不推进任务、不改变字幕显示时间、门旋转、角色动作或回忆截图时机。三段 WAV 均沿用原文件／GUID／Importer，复用 H1 五路 Mixer。洗衣店现有动作是开始对话，所以不添加门动作声音；本批没有关门或街区环境录音。

## 场景挂载和调参

场景新增根对象 **Street Audio**，挂 `StreetAudioFeedback` 和现有 `SharedAudioRouter`；TestPlayer 的玩家组件和 Q1 Controller 都绑定此反馈。根对象下保存一个源：**SFX Player Walk**；**VO Street Talking** 已删除。两扇门的独立 3D 源在有效动作时由反馈组件创建，重开和禁用只停止自身声音。没有新增 AudioListener，原 Camera Listener 保留。

在 Street Audio 的 Inspector 调整：

| 参数 | 初始值 | 用途 |
| --- | --- | --- |
| Walk Volume | 0.45 | 玩家脚步响度 |
| Knock Volume | 0.70 | 敲门响度 |
| Open Volume | 0.65 | 开门响度 |
| Walk Pitch | 1.00 | 步行录音播放速度 |
| Minimum Walk Speed | 0.08 | 过滤地面／碰撞产生的极小水平抖动，单位 m/s |
| Door Min Distance | 1.00 | 门声近距离范围，单位米 |
| Door Max Distance | 12.00 | 门声距离参数，单位米 |

SFX 总线统一控制三个动作音效；本功能不创建 VO 音源。默认 Play On Awake 和 Ignore Listener Pause 均关闭。暂停时脚步 Stop，当前有效门声随原 Listener pause 冻结，继续从暂停位置恢复。对白播放器恢复原实现，语言切换保持原行为。缺单段音频只静音对应反馈，缺 SFX 输出只静音动作反馈，Console 给出一次可定位提示。

## 可重复配置入口

在 Edit 模式打开并审核保存 Street 场景，确认其 p4 checkout，再执行：

`Tools → ImPossible → CompactDistrict → Configure Street Sounds`

工具复用原组件、音源和 Mixer，并保留已调整的音量／pitch／距离；重复运行不生成第二份反馈、Router、源或 Listener。工具拒绝 Play 模式、其他场景、未 checkout 的场景、未保存的现有修改和重复反馈组件。门、NPC、Collider、Hub、导览和 demo 设置保持。

## 手动试听验收

1. 完整播放开场导览，静止与只转头；再前后／侧向／斜向长走、松键、反复停走。导览与静止无音频，行走只有一路脚步，停步即停止；确认约 1.958 秒录音的循环接缝与速度合适。
2. 朝墙持续按方向键、沿墙滑行；检查便条、信箱、信件和已绑定告示牌时按方向键。完全无位移和特写时无脚步，实际滑行可响，关闭检查后控制正常。
3. 未确认信箱时敲公寓门，只响敲门而不开门。再确认信箱并走完整交信；便利店同样检查敲门后等待与开门起点。反复按 E、超距和遮挡均不重复启动。原 NPC、字幕、两张 CAP、交信与完成状态保持。
4. 分别触发信箱 Bodhi 自语、洗衣店、便利店和放映员全部对白。确认没有通用说话声，原字幕时长、停顿、cue、动画、交信和回忆截图正常。
5. 在脚步、敲门等待、开门期间 ESC 暂停／继续，再分别离开取消、切换语言、重开、禁用反馈／Q1和返回邮局。暂停无新声音，恢复不重复起音；取消立即停止，旧局声音不带入导览或 PostOffice。
6. 分别调 SFX 总线与反馈参数，临时清空录音或对应输出后恢复；验证分路独立、门声位置和衰减、缺配置仍能正常操作。退出 Play 后恢复临时设置，再保存最终调参。

任务勾选以实际验收为准；静态接线检查不替代听感、循环接缝或完整玩法验收。

## 改动文件与当前验证范围

新增：

- `Assets/Scripts/CompactDistrict/StreetAudioFeedback.cs` 及 `.meta`
- `Assets/Editor/CompactDistrict/StreetAudioSceneSetup.cs` 及 `.meta`
- `Docs/StreetActionAudio.md`（Docs 位于 Assets 外，与现有说明文档一致，不需要 Unity `.meta`）

修改：

- `Assets/Scripts/CompactDistrict/CompactDistrictTestPlayer.cs`
- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`
- `Assets/Scenes/CompactDistrict_dev.unity`
- `openspec/changes/add-street-action-sounds/tasks.md`

已通过 live Editor 移除说话音源并保存目标场景，核对三段动作引用保留。共享 DialogueSequencePlayer 与 DistrictDoorTask 已撤回本轮说话接线，与接线前本地基线一致；配置工具不再绑定 MP3 或创建说话音源。10 个声音原件／Importer／Mixer 保护文件的哈希保持。代理未主动发起项目编译、PlayMode／EditMode 自动测试或 Player 构建，实际听感及人工验收尚未标记通过。重复配置结果记录在 tasks.md。

Q1 文件同时保留其他工作对 demo 完成后保持老人站位的现有修改，这部分不属于声音接线。Perforce checkout／新增状态由命令行核对，用户亲自审核和提交。
