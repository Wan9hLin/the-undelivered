## MODIFIED Requirements

### Requirement: 三段录音按实际动作映射
系统 SHALL 在当前 `Ch2_Dev` 街区使用 `Assets/Resources/Sounds/SFX_PLAYER-WALK.wav` 对应玩家步行、`SFX_DOOR_KNOCK.wav` 对应敲门、`OpenDoor.mp3` 对应开门。原 `SFX_DOOR_OPEN.wav` 文件 SHALL 保留，仅允许在集中配置中显式选用为开门替代素材，同次开门不叠播两个素材。动作声音 SHALL 由实际动作触发，不在进入场景、看向目标、弹出提示或任务完成时自动播放。系统 SHALL 保留原音频文件，不将本批三种动作素材当作关门、环境、NPC 脚步或任务庆祝音效；新增环境与关门音轨遵循 `chapter-ambient-interaction-audio`。

#### Scenario: 进入街区后静止
- **WHEN** 玩家完成开场图片播放后站在出生点，没有移动或门交互
- **THEN** 三种动作录音均不播放，允许已配置的 Street 环境循环，街区不新增音乐或任务完成提示音

#### Scenario: 洗衣店对话
- **WHEN** 玩家对准现有洗衣店目标并开始与老板交谈，但没有实际敲门或开门动作
- **THEN** 不播放敲门和开门录音，原对话与动画继续

### Requirement: 统一音效路由与可调空间听感
系统 SHALL 将步行、敲门与已选开门素材接入统一声音 Manager 的 SFX 控制，使 Master／SFX 静音与音量同时影响脚步和门声。玩家自身脚步 SHALL 使用稳定的第一人称声音，门声 SHALL 位于对应门位置并随距离衰减。系统 SHALL 在集中配置中提供各录音音量、步行基础播放速度及门声距离参数，保留冲刺的原节奏倍率，场景旧参数不再覆盖集中调音；用户未调整的 MUSIC、AMBIENT、VO、PA 设置 SHALL 保持。

#### Scenario: SFX 静音与恢复
- **WHEN** 用户在 Editor 将 SFX 静音，再恢复并调整该路音量
- **THEN** 脚步与门声一起受控，其他音频路由与音量不被动作反馈组件重写

#### Scenario: 门声空间位置
- **WHEN** 玩家分别在便利店和公寓门前触发动作并随后走远
- **THEN** 门声来自实际操作的门，随距离衰减，不跟随玩家或跳到另一扇门的位置

### Requirement: Street 不添加通用说话声
系统 SHALL 不为 Street 对白播放 TextingSound.mp3，并保持已移除的通用说话音源与逐句接线不被恢复，保留原 MP3 资源、字幕、对白时长、cue 和任务行为；配置工具 SHALL 不重新添加说话音源。PostOffice 原声音用途与触发 SHALL 保持，其调参由统一 Manager 纳管。

#### Scenario: NPC 与 Bodhi 对白
- **WHEN** 玩家触发信箱自语、洗衣店、便利店和放映员对白
- **THEN** 不播放新增的通用说话声，字幕及演出按原流程继续，脚步和有效门动作仍可产生对应音效

#### Scenario: 重复配置
- **WHEN** 用户重新执行适配当前 Ch2_Dev 的 Street 声音配置工具
- **THEN** 配置复用集中声音目录及对应场景绑定，允许本 change 新增环境／交互音轨，不创建 VO Street Talking 音源或引用 TextingSound.mp3，也不覆盖已有调参

### Requirement: 暂停恢复和生命周期清理
系统 SHALL 在 Street 开场图片播放期间保持本功能动作反馈静音；暂停时不新触发门声并停止脚步，已有有效门声 SHALL 随现有暂停机制冻结，继续后只恢复仍有效的播放位置，不重播或追补事件。重开、返回 PostOffice、声音组件禁用／销毁或对应交互取消 SHALL 停止其持有的对应声音并清除旧播放状态，同时保留同运行会话的 Manager 调音。缺失单段录音 SHALL 只静音对应反馈；缺失 SFX 路由 SHALL 静音动作声音，并给出可定位的配置提示，正常玩法 SHALL 继续，禁止未路由的声音回退。

#### Scenario: 导览与暂停期间
- **WHEN** 玩家在导览、行走或开门期间暂停，再点击继续
- **THEN** 导览与暂停期间无新的脚步／门声，门声仅在原有效动作处续播，脚步须重新有效行走才开始

#### Scenario: 重开与返回邮局
- **WHEN** 玩家在行走或门声播放时重开 Street 或返回 PostOffice
- **THEN** 旧局音源停止，新局导览保持本功能动作静音，PostOffice 不带入街区脚步或门声，同会话调音保留

#### Scenario: 单段录音或路由缺失
- **WHEN** 某段录音引用为空，或音效路由缺失
- **THEN** 相应声音按缺失范围静音并显示明确配置提示，玩家仍可移动、查线索与交信，不抛出阻止任务的异常
