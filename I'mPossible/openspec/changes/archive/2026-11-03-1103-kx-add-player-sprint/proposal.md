## Why

玩家在街区探索或邮局自由走动时目前只有步行速度。按住 Shift 奔跑可让玩家自行加快移动，并从脚步声听出走跑变化。

## What Changes

- 现有自由移动阶段按住任一 Shift 并使用方向键可奔跑，松开恢复步速。跑步脚步更密，仍由真实移动触发。
- 覆盖 PostOffice 的 S02 起身后、简化 S06 站立自由移动，以及 Street 的完整街区和 Q1-only 演示。暂停、坐姿、检查及演出继续遵守现有控制权限。

## Capabilities

### New Capabilities

- `player-sprint` 提供共享的按住奔跑规则。

### Modified Capabilities

- `street-action-audio` 扩展街区步行音源的节奏。
- `postoffice-s1-opening` 扩展 S02 玩家脚步节奏，原移动速度作为步行基准。

## Impact

- 涉及共享站立控制器 `CompactDistrictTestPlayer`、街区 `StreetAudioFeedback`、办公室 `PostOfficeWalkMotion` 及使用这些组件的场景实例。复用现有录音与 SFX 路由。
- 对照游戏设计文档 `ImPossible_TheUndelivered_GameDesign_ZH.md` 的 S02、S06、Q1、Q2，以及开发计划 `ImPossible_TheUndelivered_DevPlan_Simple.md` 的 H3、H4、K1–K3。场景细节参考 `04a_scenes_ch1.zh-CN.md` 的 S02.3 与 `04b_scenes_ch2.zh-CN.md` 的 S06、Q1、Q2。
- 主文档均未规定跑速。游戏设计文档仍列正式 S06 接缝，开发计划记录当前已交付的简化版本。本提案以已落地的简化 S06 为验收入口，保留现有门／工作区分支、任务条件、交互距离和静默规则。S08 接入仍属后续范围。