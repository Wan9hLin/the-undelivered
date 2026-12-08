## Why

Ch2 完整双任务出口需要通过 S07／V08 进入已有 Ch3。2026-11-12 先实现 10 秒占位；用户于 2026-11-13 提供 `Assets/Resources/Video/V08.mp4` 并要求替换占位，现改为播放该资源后进入 Ch3，保留 Enter 开发跳过接口。

## What Changes

- 完整模式真实完成 Q1 与 RoseBadge、结束最后成功提示后，沿用现有 5 秒有效等待与约 0.6 秒淡黑，改为播放 S07／V08 视频。
- 默认加载 `Assets/Resources/Video/V08.mp4` 的 VideoClip，完整播放实际视频与音轨，保持画幅；暂停同时冻结画面和声音。取消原 10 秒占位计时，不再显示 Placeholder。
- 视频自然结束自动加载 `Assets/Scenes/Ch3_Dev.unity`，从现有 Player 位置交还控制；不插入取信、翻面、关闭特写或确认继续门槛。资源丢失或解码失败进入可恢复诊断，不静默回退占位。
- 留出可配置开发跳过接口：`allowDevelopmentSkip` 默认关闭，只有主动开启后才允许在 Editor／Development Build 的准备／播放时新按 Enter 跳过，走与自然结束相同的单次交接；普通发行运行不启用。画面始终不显示跳过提示，后续换正式视频可复用该结束／跳过入口。
- 正式切场景绑定同一局会话，保留 Ch2 完成、包与信件身份，仅初始化本次 Ch3 局部状态；保留 Ch3 独立开发入口。
- 正式出口不再播放旧十图／致谢；旧资源与显式独立预览保留，Q1-only 收尾和只跳 Ch2 开场的开发选项保持各自行为。

### 依据、边界与既有 change

- [游戏设计 §4 S07、§5 S08](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)：视频中展示蓝屋信与“星期天。必要时把 Bodhi 拖去。”便签，结束后进入次日傍晚 Ch3，岛屿线索在蓝屋住户对话后获得。
- [开发计划 K3／K4、素材占位约定](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)：双任务真实完成后进入 S07；素材未到允许明确占位，正式媒体与流程分别验收。
- S07 对照 [04b · S07](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)；S08 入口对照 [04c §1／§2](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。04b 的手动关闭特写、明早 9:10／今年最后一班及旧回忆映射已被最新主设计与 04c 接缝覆盖，本次不恢复。
- 2026-11-13 用户要求实际视频覆盖此前的 10 秒占位决定；自然结束依据播放器结束事件，片长由素材决定。本次接入不表示视频叙事、首末帧或最终音轨已通过验收。Enter 是开发接口，不改变正式完成门槛。
- 本 change 从活跃的 `1109-kx-ch3-chapter-handoff` 中落实 Ch2 → Ch3 的最小接缝，明确占位时长与跳过行为；不以该较大 change 为前置，不另建第二套 S07 接收器。旧 change 保留全链路至 PostOffice 的联合验收、正式素材等剩余范围；本次不修改、归档或自动勾选其产物。后续实施旧 change 时须复用本次接缝，不能重复订阅／加载。
- 范围终点是进入 Ch3 且可探索／重看蓝屋信；不重写蓝屋调查、便签选择、PostOffice 双结局或 S06 → Ch2 入口。

## Capabilities

### New Capabilities

- `ch2-ch3-placeholder-transfer`：指定 V08 视频播放、Enter 开发跳过、同局单次场景交接及取消／失败处理。

### Modified Capabilities

- `street-chapter-two-ending`：完整双任务正式出口由旧十图改为 S07／V08 → Ch3，旧十图的播放合同限定为显式独立开发预览。

## Impact

- 脚本：预计修改 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs` 的出口分派；按需调整 `StreetChapterTwoEndingController.cs` 的独立预览入口；新增场景所属的 S07 占位／交接组件，按需为 `Chapter3Foundation` 增加同局进入处理。沿用 `DistrictDeliverySession`、`DistrictDeliveryHandoff`、`SharedGameSession`、`GameSessionState` 与 `PlayerControlGate`，不补写任务完成值。
- Scene／UI：主要挂载于 `Assets/Scenes/Ch2_Dev.unity`；仅在必要时补充 `Ch3_Dev.unity` 的正式入口引用，保持 Player、蓝屋、售票员、时间表和所有作者摆放。新增占位 UI 可复用既有 Canvas／TMP 字体，不要求新 Prefab、美术、音频或视频资产；若需要配置工具，须幂等且只修改本接缝所属对象。
- 运行时配置：`ProjectSettings/EditorBuildSettings.asset` 已启用 PostOffice、Ch2_Dev、Ch3_Dev，默认无需变更。场景加载只验证配置，不执行 Player 构建。
- Unity 已核对为 `6000.3.23f1`，不升级 Editor／Package，不引入依赖。本次 propose 仅新增 OpenSpec 规划文件，不修改代码、Scene、Prefab、主规格或引用设计文档；实现验收由用户在 Editor 手动执行。
