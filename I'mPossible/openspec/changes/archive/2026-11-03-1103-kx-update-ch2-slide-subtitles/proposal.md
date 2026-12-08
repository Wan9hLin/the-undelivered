## Why

第二章街区演示的开场和结尾目前可用画面任意位置的鼠标点击切图，容易误跳字幕。两段改用已有的 NPC 风格字幕面板，让玩家从字幕区域的 Next 按钮主动推进。

## What Changes

- 在开场七图与结尾十图使用 `Assets/Prefabs/UI_IntroSubtitlePanel.prefab` 显示当前字幕。
- 每次有效点击 Next 推进一张。取消两段播放期间的全屏左键切图，保留原有自动播放计时。最后一张的 Next 进入原有收尾流程。
- 沿用现有逐图文案、语言设置和图片顺序。按钮只在可推进的播放阶段可用。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `street-chapter-two-intro` 更新字幕布局来源和手动推进规则。
- `street-chapter-two-ending` 更新字幕布局、手动推进和末图完成的输入规则。

## Impact

影响 `CompactDistrict_dev` 的开场和结尾 UI、两段播放控制器及相关场景装配工具。字幕面板复用项目现有 Canvas、TMP 和 UI 事件。图片与本地化资源继续使用当前配置。

对照《ImPossible_TheUndelivered_GameDesign_ZH》S05–S07、《ImPossible_TheUndelivered_DevPlan_Simple》H4、K3、K4 及 `04b_scenes_ch2.zh-CN.md` 的 S05、S06、S07，本次范围是街区演示的图片呈现。S05 的正式 V07 静默段与 S07 的 V08、包内检查衔接属于各自的主线范围。NPC 对白的推进合同与两段幻灯片的按钮操作各自独立。所查阅文档对本次演示 UI 调整无冲突；intro 主规格的旧输入描述和 ending 主规格的全屏左键规则随本 change 更新。

按“取消鼠标点击切 slide”的范围保留自动计时，以及 Hub 确认和致谢屏退出各自的点击行为。
