## Why

`Assets/Resources/Sounds` 已有 8 条非 SFX 前缀音轨等待接入 Ch2／Ch3，而现有音量和播放属性分散在各场景组件。需要在既有五路 Mixer 上建立统一声音 Manager，让新音轨与此前已植入的 SFX、环境和视频声音都可集中调节，同时保留原玩法与暂停／转场规则。

## What Changes

- 按用户于 2026-11-13 确认的方案分配全部 8 条非 SFX 前缀素材：

  | 素材 | 分配与触发 | 分类 |
  | --- | --- | --- |
  | `Street.wav` | Ch2 开场结束后街道环境循环；导览／S07 不叠加 | AMBIENT |
  | `Tram.wav` | Ch2 跟随现有电车的 3D 行驶声；实际停驶时停止 | AMBIENT |
  | `Sea.wav` | Ch3 信件教学开始时启动海边环境循环，默认 2 秒从零淡入至当前配置音量 0.25；教学后持续播放，提交选择后默认 1.5 秒渐弱至静音再停止 | AMBIENT |
  | `Departure.mp3` | Ch3 港口出发广播，蓝屋 NPC 完整互动结束后等待 5 秒单次播放，不驱动选择或真实倒计时 | PA |
  | `Write.wav` | Ch3 两张成本／回家便签实际逐字书写期间 | SFX |
  | `LetterFlip.wav` | Ch2／Ch3 手动查看实体信封的有效正反面翻转 | SFX |
  | `OpenDoor.mp3` | Ch2／Ch3 实际开门；替换同事件的 `SFX_DOOR_OPEN.wav`，避免叠播 | SFX |
  | `CloseDoor.wav` | Ch2／Ch3 实际关门；静默复位不播放 | SFX |

- 新增统一 Inspector 配置与运行时 Manager，提供 Master、MUSIC／AMBIENT／SFX／VO／PA 的音量和静音，以及单声音音量、Pitch、循环、淡入淡出、2D／3D 与距离参数；保留素材与 `.meta`。文件名前缀仅决定本批新增分配清单，不决定最终总线。
- 纳入全项目既有声音，涵盖 PostOffice、Ch2、Ch3、共享示例、动态脚步／门声／VO 和视频音源。已有声音保留触发时机与默认听感，受 Master 与所属总线控制；非视频声音可按绑定项调整单声属性，视频音轨不改播放速度或自身同步。
- 保留 `SFX_PLAYER-WALK.wav`、`SFX_DOOR_KNOCK.wav` 的既有用途；旧开门 SFX 文件保留，可通过配置显式选用，但目标场景同一次开门只播放一个已选素材。
- 统一参数所有权，解决 `StreetAudioFeedback` 等脚本持续回写音量／Pitch，以及多个 Router 启动时覆盖同一 Mixer 设置的问题。跨章节沿用当前会话调音，暂停、剧情静音和用户静音互不覆盖。
- 提供可重复的场景接线／迁移步骤和用户 Editor 手动试听清单；不增加玩家设置菜单、音频中间件、存档选项或新剧情。

## Capabilities

### New Capabilities

- `global-audio-management`: 全项目声音集中配置、总线与单声属性、动态源纳管及生命周期与静音叠加规则。
- `chapter-ambient-interaction-audio`: Ch2／Ch3 八条非 SFX 前缀音轨的事件映射、空间声音及重复触发／暂停／缺配置行为。

### Modified Capabilities

- `street-action-audio`: 更新开门素材与统一调参入口，扩展配置工具和生命周期规则，保持真实动作、线索门槛和无通用说话声的合同。

## Impact

- **依据与场景映射**：已参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §3–7、`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1–5。S01–S04 既有音源纳管参考 `../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md` 对应声音章节；S05–S07、Q1／Q2 参考 `04b_scenes_ch2.zh-CN.md`；S08、S09-A／B 参考 `04c_scenes_ch3_epilogue.zh-CN.md` §1–5。S10 仅纳管现有独立预览声音，不重新接入主线。
- **冲突处理**：04b S07 的“今年最后一班／9:10／关闭特写”及 04c §2 的出口选择描述落后于主设计；遵循主设计的 V08 全视频→次日傍晚 Ch3、双便签按钮选择。04a 的早期教程／时钟／远处脚步描述不覆盖现有已批准实现；本次不恢复已关闭声音。未发现用户确认方案与当前主设计／开发计划的音频分路和沉默要求冲突。
- **脚本与资源**：主要涉及 `Assets/Scripts/Shared/Audio/`、`StreetAudioFeedback`、Ch2 门／信件／电车控制器、Ch3 蓝屋／信件／便签组件，以及 PostOffice、共享对白和视频的音源注册点。复用 `Assets/Shared/H1/H1SharedAudio.mixer`，补 Master 控制；新增集中配置资产及必要 `.meta`，不修改原录音／Importer。
- **Scene／Prefab／UI**：接线 `Ch2_Dev.unity`、`Ch3_Dev.unity`；PostOffice／共享示例按实际纳管需要最小迁移。原 Player、Listener、任务／NPC／门锚点保持；运行时生成源通过注册接入。优先不改来源 prefab；UI 仅提供 Inspector 配置，不改变玩家界面。
- **依赖与验证**：已读取 `ProjectSettings/ProjectVersion.txt`，版本为 Unity `6000.3.23f1`；不升级 Editor、Package 或构建配置。复用 `1112-kx-connect-ch2-ch3-placeholder` 已有唯一 V08 接缝，避开其他活跃 change 的玩法改动。以静态接线核对与用户 Editor 试听／回归验收交付，不要求代理运行编译、自动化测试或 Player 构建。
- **明确假设**：`Departure` 作为 PA 使用及上述映射已由用户确认；广播按用户最新要求，在蓝屋 NPC 完整互动结束后等待 5 秒播放，每次 Ch3 运行仅一次，最终响度、素材内容、循环接缝、衰减与淡变时间由 Editor 试听确认，不从文件名宣称已完成听感验收。propose 仅新增规划文件，不改工程代码或引用文档。
