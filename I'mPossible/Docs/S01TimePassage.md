# S01 时间流逝：桌钟与阳光

## 体验与对应流程

对应 GameDesign **S01.5 自动分信**：时间依次 9:16 → 10:48 → 12:03；玩家可以环顾，双手继续工作。桌钟开场为 8:43，每次自动时间出现时，钟针顺时针快进，阳光与实时阴影小幅移动。进入 S02 时钟面同步傍晚 5:47，原 S02 灯光接管。

`S1OpeningController` 的时间标签与 `DeskTimeChanged(int minutesAfterMidnight)` 通知使用同一组分钟值。以后 Sound Designer 的时间变化声音可以接这个通知；本次没有新增声音。按指导文档，秒针声首次出现在 S10。

## 场景与挂载

- 原场景：`Assets/Scenes/PostOffice.unity`。
- 组件：`H3 Chapter Flow/Clock` 上的 `S1TimePassage`。
- 时针／分针：`QuartzClock_FBX/HourArm`、`MinuteArm`；围绕原枢轴旋转。
- 阳光：原 `Directional Light`，与 S02 `eveningSun` 使用同一实例。
- 原钟体、玻璃、AlarmArm、静态秒针、墙钟、模型与材质不变。
- 如需重新挂载，在场景已 checkout 后、退出 Play，再使用菜单 `Tools → ImPossible → PostOffice → Configure S01 Time Passage`。工具只绑定本功能，不重建碰撞或其他办公室内容；重复执行不会添加第二个组件。

## 可调参数

| 参数 | 默认值 | 含义 |
|---|---|---|
| Transition Seconds | 1.2 | 每次跳时的过渡秒数，限制 0.1–1.6，放在原 1.7 秒盖章前等待中 |
| Daylight Yaw Offsets | 3 / 7 / 11 | 三个时间相对开场阳光的方位角，单位度 |
| Daylight Elevation Offsets | 3 / 6.5 / 10 | 三个时间相对开场阳光的高度角，单位度 |
| Hand Axis | X | 当前钟模型的指针转轴 |
| Hour / Minute Zero Euler | 0 / 0 | 当前模型十二点方向校准 |
| Negative Is Clockwise | 开启 | 当前 FBX 的负 X 旋转对应顺时针 |

阳光以 Play 开始时的美术姿态为起点，只改方向；色温、颜色、亮度和台灯保持当前值。原光源子层级中的体积光自然跟随父对象变化。先调整相对角度，再从玩家位置检查影子位移及读信清晰度。

钟针按连续分钟值计算，10:48 跨小时仍向前转，12:03 跨十二点不倒转。小时角包含分钟偏角。暂停使用游戏时间；Restart 恢复 8:43，取消旧过渡，S02 之后不再由本组件写入阳光。

## Unity 手动验收

1. 进入 PostOffice Play，核对桌钟为 8:43，场景保留原光照风格。
2. 玩到 V01 后的原三封自动分信。9:16、10:48、12:03 出现时观察钟针向前快进约 1.2 秒，时针／分针到位后与文字一致；桌面、窗框附近的光影逐次略微移动。
3. 每段仍在原节奏自动盖章、入篮；右键环顾仍有效，时间变化不增加点击或镜头接管。
4. 进入 S02，5:47 文字出现时桌钟应为傍晚 5:47，原傍晚灯光正常，稍等后不会跳回上午。
5. 跳时期间 Restart，再次检查 8:43 与原光照；旧过渡不能修改新局。停止 Play 后，Editor 中原钟体及美术摆放保持。

本功能没有修改 Kx 逻辑、视频时长、分信分类、相机默认角度或原声音。Player 构建与本轮挂载／专项 Play 验收分别进行。
