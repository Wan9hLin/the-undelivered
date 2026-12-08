# Shared Audio Manager

Change: `1113-kx-ch2-ch3-audio-manager`。Unity：`6000.3.23f1`。

> 2026-11-13 范围修正：PostOffice 的声音由 Henry 维护。本次 Ch2/Ch3 音频改动已撤回对 PostOffice 脚本的声音修改，保留 Henry 的 CL 339664。已移除 Profile 中 11 个 PostOffice 音源绑定及其专用 cue，配置工具不再扫描 PostOffice 场景或视频目录。共享路由和对白在 PostOffice 使用原有播放、音量与静音行为。下文涉及 PostOffice 的迁移盘点属于回退前记录，不再代表当前接管范围。

## 配置入口

Edit 模式执行 `Tools > ImPossible > Audio > Configure Shared Audio and Chapters`。
工具预检目标文件已 checkout、原场景没有未保存修改、现有 Mixer 分组与章节引用唯一，然后建立／复用 `Assets/Resources/Audio/SharedAudioProfile.asset`。
既有 Ch2 Street Sounds 菜单转入此入口；Ch3 foundation 在已有 Profile 时保留声音接线。
重复执行只补充缺少的 cue／静态源绑定，不用旧组件参数覆盖已保存调音。

Profile 是可保存的默认值。Play 后层级中的 `Shared Audio Manager (Runtime)` 显示运行时副本；在其 Inspector 调整不会自动保存回 Profile。
同一 Play 会话的章节重开和场景切换沿用当前设置，退出 Play 后重新读取保存的默认值。
视频条目保留原传输、速度和空间行为，Inspector 禁用不适用字段。

Master 和 MUSIC／AMBIENT／SFX／VO／PA 使用 dB（-80 到 +20）；各 cue 音量为 0–1。
MUSIC 默认静音。单声音量、静音、基础 Pitch、空间混合／距离即时应用；Clip／Loop 在下一次起音应用。
走跑节奏继续乘原移动倍率。淡变在暂停时冻结；重开、取消、卸载立即清理所属播放。

## Cue 与场景

| Cue | 素材／用途 | 总线／行为 |
| --- | --- | --- |
| `player.walk` | Sounds/SFX_PLAYER-WALK.wav | Ch2／Ch3 SFX，原实际贴地位移规则 |
| `door.knock` | Sounds/SFX_DOOR_KNOCK.wav | SFX，对应门位置 3D，重复敲门防叠播 |
| `door.open` | Sounds/OpenDoor.mp3 | SFX，真实开门起点；原 SFX_DOOR_OPEN.wav 保留但不并播 |
| `door.close` | Sounds/CloseDoor.wav | SFX，真实关门起点；静默复位无声 |
| `letter.flip` | Sounds/LetterFlip.wav | Ch2／Ch3 SFX，松手接受另一面时一次 |
| `ch2.street` | Sounds/Street.wav | AMBIENT，导览／教程完成后开始 |
| `ch2.tram` | Sounds/Tram.wav | AMBIENT，现有 TramMotion 的 3D 实际行驶声 |
| `ch3.sea` | Sounds/Sea.wav | AMBIENT，信件教学开始时从零淡入，Fade In 默认 2 秒、Volume 当前 0.25；选择提交后按 Fade Out 默认 1.5 秒渐弱至零并停止 |
| `ch3.departure` | Sounds/Departure.mp3 | PA，蓝屋 NPC 完整互动结束后等待 5 秒，本轮一次，不提交线索或选择 |
| `ch3.write` | Sounds/Write.wav | SFX，仅便签真实新增文字期间 |
| `postoffice.room` | 原 AMB_S01_OFFICE_ROOM.wav，默认 0.35 | AMBIENT，保留阶段环境倍率和淡变 |
| `postoffice.distant` | 当前空素材／原源禁用，默认 0.5 | AMBIENT，不恢复背景远处脚步 |
| `postoffice.LetterPickup` | 原 SFX_LETTER_PICKUP.wav，0.85 | SFX，原动作事件 |
| `postoffice.LetterFlip` | 原 SFX_LETTER_FLIP.wav，1 | SFX，原动作事件 |
| `postoffice.LetterDrop` | 原 SFX_LETTER_DROP.wav，1 | SFX，原动作事件 |
| `postoffice.StampImpact` | 原 SFX_STAMP_IMPACT.wav，0.8 | SFX，原动作事件 |
| `postoffice.StampWrong` | 原 SFX_STAMP_WRONG.wav，0.9 | SFX，原动作事件 |
| `postoffice.BasketDrop` | 原 SFX_BASKET_DROP.wav，0.65 | SFX，原动作事件 |
| `postoffice.playerwalk` | 原邮局 SFX_PLAYER-WALK.wav，0.65 | SFX，保留原移动和冲刺倍率 |
| `postoffice.clock` | 01_Clock_Hands_Rotating.wav，0.65 | SFX，原时间流逝事件 |
| `postoffice.vibration.s02`／`.s04` | 02_Old_Mobile_Phone_Vibrating.wav，0.7 | SFX，两段手机独立 cue |
| `postoffice.phonepickup` | 03_Picking_Up_the_Phone.wav，0.9 | SFX，原拾取事件 |
| `postoffice.rain` | 05_Rain_and_Thunder...wav，1 | AMBIENT，保留原周三开始时间／seek |
| `postoffice.s10.tick` | 旧独立 S10 当前未交付 tickClip | 保留原分类／参数，不创建替代声音 |
| `voice.shared` | 共享／对白／S10 已有 VO 播放入口 | VO，Clip 由原对白指定；当前未交付声音仍无声 |
| `video.<片名>.<音轨序号>` | 已有 PostOffice 视频与 V08 | 原 VO 分类，整体音量／静音；不拆分片内混音 |
| `source.<场景>.<层级>.<序号>` | 无专用语义 ID 的既有静态源 | 保留基线 Clip／分类／音量／空间参数，不主动起音 |

原 Sounds 音频、原 PostOffice 录音和全部 Importer 保留；不新增 Street 通用说话声、音乐或任务完成音。

## 迁移盘点与参数所有权

实施前通过只读 Editor 盘点 PostOffice、Ch2_Dev、Ch3_Dev 和两份 H1 示例，共 14 个既有静态源；两份 H1 示例没有已分配声音。
本地基线为 `Library/CodexAudioManager_20261113/baseline.json`，保存每个源的场景、层级、Clip、分组、启用、Loop、音量、Pitch、空间与距离，以及组件旧字段。
Ch3 的 Audios 和 Ch3Foundation 均有既存脚步源；保留原引用，不把盘点前就存在的未使用源算成本次新增或擅自删除。

| 原播放／写入点 | 新登记和控制 |
| --- | --- |
| SharedAudioRouter.Start 的五路默认值 | Router 委托唯一 Manager，不重复写启动设置 |
| StreetAudioFeedback 的 LateUpdate／ReportWalk／PlayDoor | 以 cue 配置控制源，调用方只报告动作及速率倍率 |
| S1AudioFeedback 的共源 PlayOneShot | 按 S1AudioCue 登记独立场景子源；视频／禁用／重开停止本 owner 的声音 |
| S1 环境每帧 source.volume | 报告阶段 envelope 倍率，最终音量由 Manager 写入 |
| PostOfficeChapterOneAudio 的 pickup／rain／SyncLoop | 各自稳定 cue，在原开始事件登记，不回写本地旧音量 |
| PostOfficeWalkMotion.pitch | 报告速率倍率，基础 Pitch 在目录中 |
| DialogueSequencePlayer／SharedAudioRouter.PlayVoice／S10 PresentLine | 在原起音前登记 voice.shared，保持原字幕与 transport |
| S1VideoPlayback／V08 创建的外部音源 | 起音前登记视频轨 ID，传输继续归 VideoPlayer |
| Ch2 Intro／Ending 的 volume 缓存恢复 | 按 owner 的场景抑制；结束释放时使用当前调音 |
| V08 的世界源 mute 缓存恢复 | 世界范围抑制，排除视频轨，释放不恢复旧 mute |
| PostOfficePauseMenu 的每帧／恢复旧 volume | 保留原 Listener／时间／视频暂停，移除旧音量回填 |
| PostOffice S1／H3／H4 视频的临时 mute | 按源＋owner 的抑制，不覆盖用户新静音 |
| 旧独立 S10Ending 的其他源静音 | 按源＋owner 的抑制，保留原暂停／续播行为 |

静态源在 sceneLoaded／首次运行登记一次，动态源创建时登记；Manager 只遍历自己的有效登记，不逐帧扫描全场景。
注册记录和抑制按 scene／owner 释放；所有声音仍位于原场景对象下，持久 Manager 不承载世界声音。
Q1 缺反馈时不再创建未路由合成敲门回退。

## 八轨事件接缝

- Ch2 由 Q1 的非剧情忙碌状态和 Hub 教程完成判定首次探索就绪，Street 开始；S07／V08 或旧独立预览阻断后停声。
- Ch3 由 Foundation.IsLetterInstructionActive 对应的信件教学开始启动 Sea，按 Fade In（默认 2 秒）从零渐强至配置音量（当前 0.25）；教学结束后同一循环继续，不重复起音。关闭教学的开发入口仍从首次可探索时启动。Departure 改为监听蓝屋 InteractionCompleted：对白结束、NPC 回屋、关门并交还控制后等待 5 秒有效游戏时间，才播放本轮一次广播；取消互动不安排，重复完成不重置计时，暂停冻结等待。普通读信／对白／便签不重复广播。ChapterResetting／禁用清理旧等待并允许下一轮，ChoiceCommitted 取消待播广播并停止广播／车辆源，海声使用集中配置的 Fade Out（默认 1.5 秒）平滑退出；提交后的 LateUpdate 不再强制停声或重新起音。
- Ch3 最终选择立即锁定，原画面淡黑完成后等待本场景海声淡出结束，才交给既有结局接缝；避免短淡黑或快速加载使海声提前截断。暂停冻结淡出，重开／禁用仍立即清理；未播放海声时不额外等待。
- Tram 仅在新的物理 tick 检查有效巡逻状态与真实位移，避免没有 FixedUpdate 的渲染帧造成停开音抖动。
- LetterFlip 在两章原 BeginSnap 中复用原 SnapTarget；回原面不发声，翻面和吸附合计一次，不改变原阈值／动画。
- Write 由 NoteView 的有效 writing 状态开始；本条文字完成、Clear／Disable 时停止，原章节暂停冻结源。重复 cue 与语言刷新不重新启动。
- Ch2 便利店／公寓和 Ch3 蓝屋原开门调用使用新素材；真实 RotateDoor 关门起点单独播放 CloseDoor；取消时的直接姿态复位没有新 cue。

## 验证边界与手动验收

本 change 不主动发起 Unity 编译、EditMode／PlayMode 自动化测试或任何 Player 构建。静态接线、Editor 资源配置与试听是不同的验证项目。
待用户执行的完整步骤见 change 的 `tasks.md` §6，未实际执行的项目保持未勾选。

优先检查：Master／分类／单声调音是否持续生效；电车位置及停车；开关门是否各一次；双向翻信与小拖；两张便签只有写字时有声；暂停期间调音后的恢复；V08 自然结束和开发跳过到 Ch3；原邮局声音与 V07 沉默；缺素材／分组时局部静音；循环接缝与最终响度。

缺素材或 cue 时应只静音相应声音，缺分类输出只静音该分类，并给出单次定位提示；不使用未受控的直出声音。
当前新声音的响度、Departure 内容、循环接缝和最终空间听感均需人工试听确认。

回退应依照实际改动清单恢复迁移前绑定／Router／Mixer；可先禁用 ChapterAudioAmbience 隔离新八轨。原素材和 GUID 保留。Perforce 提交由用户审核执行。

## 当前实施交接状态

2026-11-13：实现和资源接线已完成，用户 Editor 手动验收待执行。用户完成正常自动导入后，新 Manager 与 Editor 工具类型已加载；代理未发起项目编译、自动化测试或 Player 构建。

共享 Profile 已保存 40 个 cue、18 个静态源绑定，MUSIC 默认静音；Mixer 已暴露 MASTER_Volume 及原五路参数。Ch2／Ch3 现有场景分别保存单个 ChapterAudioAmbience，原 Listener 各一个，缺失脚本计数为零。
Ch3 的最终选择原由 FerryCostNote 在运行时创建；本轮将同一个 Chapter3FinalChoice 显式保存到原 Ch3FerryCostNote 对象并绑定原 notes，既有运行代码识别后复用，不创建第二套选择或结局流程。

| 场景 | 环境组件 | 新声音子对象 | 其他引用 |
| --- | --- | --- | --- |
| Ch2_Dev | Audios / ChapterAudioAmbience | Audios/AMBIENT Chapter；TramMotion/AMBIENT Tram | 原 Q1Controller、Hub、TramMotion；动态门声与翻信在原动作代码登记 |
| Ch3_Dev | Ch3Foundation / ChapterAudioAmbience | Ch3Foundation/AMBIENT Chapter；Ch3Foundation/PA Departure | 原 Foundation、Ch3FerryCostNote 的 Choice；写字源在 NoteView 实际写字时创建 |

静态与配置核对结果：

- 配置验证 Issues 为空；所有已有／新增静态 AudioSource 都有目录绑定；新八轨 Clip／总线路由正确。
- 重复运行完整配置前后，Profile、Ch2、Ch3 和 Mixer 文件哈希保持；cue／绑定／源数量不增长。
- 临时把 door.open 的音量／Pitch 改为 0.42／1.1 后重跑配置，作者参数保留，核对后恢复原 0.65／1。
- 对照本轮开始的场景快照，Ch2 的 141 个、Ch3 的 68 个既有 Transform 的位置、旋转、缩放及父引用保持；两章各新增两个音源子对象。原声音资源／Importer 在重复配置前后哈希保持。
- 没有代理启动的 PlayMode／EditMode 测试或构建；用户此前自行进入的 Play 已退出以保存资源，不把那段运行记作本 change 验收。

本地证据：`Library/CodexAudioManager_20261113/baseline.json`、`configured-snapshot.json`、`scene-bindings.json`、`change-files.json`；`before/` 保留本轮开始时目标文件快照，仅用于审核本轮增量，不覆盖原有本地修改。

尚未验证：运行时实际听感、Loop 接缝、动态属性持续生效、暂停与取消边界、跨章视频音画／声音切换、原邮局完整玩法回归，以及缺素材／缺路由的实际运行表现。任务 §6 八项均由用户手动执行，未执行时保持未勾选。

## 本轮实际改动文件

以下仅列本 change 新增或相对本轮开始确实修改的文件；不将工作区其他既有 pending add／edit 冒列为本次改动。无删除，提交由用户审核执行。

### 新增

- `Assets/Editor/Shared/SharedAudioCueDrawer.cs`
- `Assets/Editor/Shared/SharedAudioCueDrawer.cs.meta`
- `Assets/Editor/Shared/SharedAudioSetup.cs`
- `Assets/Editor/Shared/SharedAudioSetup.cs.meta`
- `Assets/Resources/Audio.meta`
- `Assets/Resources/Audio/SharedAudioProfile.asset`
- `Assets/Resources/Audio/SharedAudioProfile.asset.meta`
- `Assets/Scripts/Shared/Audio/ChapterAudioAmbience.cs`
- `Assets/Scripts/Shared/Audio/ChapterAudioAmbience.cs.meta`
- `Assets/Scripts/Shared/Audio/SharedAudioManager.cs`
- `Assets/Scripts/Shared/Audio/SharedAudioManager.cs.meta`
- `Assets/Scripts/Shared/Audio/SharedAudioOneShot.cs`
- `Assets/Scripts/Shared/Audio/SharedAudioOneShot.cs.meta`
- `Assets/Scripts/Shared/Audio/SharedAudioProfile.cs`
- `Assets/Scripts/Shared/Audio/SharedAudioProfile.cs.meta`
- `Docs/SharedAudioManager.md`

### 修改

- `Assets/Scripts/Chapter3/Chapter3Foundation.cs`
- `Assets/Scripts/Chapter3/Chapter3FinalChoice.cs`
- `openspec/changes/1113-kx-ch2-ch3-audio-manager/proposal.md`
- `openspec/changes/1113-kx-ch2-ch3-audio-manager/design.md`
- `openspec/changes/1113-kx-ch2-ch3-audio-manager/specs/chapter-ambient-interaction-audio/spec.md`
- `Assets/Editor/Chapter3/Chapter3FoundationSetup.cs`
- `Assets/Editor/CompactDistrict/StreetAudioSceneSetup.cs`
- `Assets/Scenes/Ch2_Dev.unity`
- `Assets/Scenes/Ch3_Dev.unity`
- `Assets/Scripts/Chapter3/Chapter3BlueHouseInvestigation.cs`
- `Assets/Scripts/Chapter3/Chapter3LetterInspection.cs`
- `Assets/Scripts/Chapter3/Chapter3NoteView.cs`
- `Assets/Scripts/CompactDistrict/DistrictStampedLetterInspectionController.cs`
- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`
- `Assets/Scripts/CompactDistrict/StreetAudioFeedback.cs`
- `Assets/Scripts/CompactDistrict/StreetChapterThreeHandoffController.cs`
- `Assets/Scripts/CompactDistrict/StreetChapterTwoEndingController.cs`
- `Assets/Scripts/CompactDistrict/StreetChapterTwoIntroController.cs`
- `Assets/Scripts/PostOffice/Common/PostOfficePauseMenu.cs`
- `Assets/Scripts/PostOffice/H3/PostOfficeChapterOneAudio.cs`
- `Assets/Scripts/PostOffice/H3/PostOfficeChapterVideoController.cs`
- `Assets/Scripts/PostOffice/H3/PostOfficeWalkMotion.cs`
- `Assets/Scripts/PostOffice/H4/PostOfficeS05V06Bridge.cs`
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Coworker.cs`
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Ending.cs`
- `Assets/Scripts/PostOffice/S1/S1AudioFeedback.cs`
- `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`
- `Assets/Scripts/PostOffice/S1/S1VideoPlayback.cs`
- `Assets/Scripts/Shared/Audio/SharedAudioRouter.cs`
- `Assets/Scripts/Shared/Dialogue/DialogueSequencePlayer.cs`
- `Assets/Shared/H1/H1SharedAudio.mixer`
- `openspec/changes/1113-kx-ch2-ch3-audio-manager/tasks.md`
