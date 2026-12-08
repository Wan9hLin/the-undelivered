## Why

Ch2 图片导览结束后，Q1 仍强制展示代码生成的旧便条纸片，与现在通过 `1/2` 查看实体信封及材质便条的入口重复。改为先放大居中展示玩家已经拥有的 Letter Hub，再由一次点击将它收至左上角，让玩家认识两封信及查看按键后开始探索。

## What Changes

- 移除 Q1 开场的 `EntryMemo`／`OpenMemo` 自动便条阶段、专用纸片代理及开发入口的已读／未读切换逻辑；Q1 是否进入搜索不再取决于 `S06ReadMemo1`，也不把确认 Hub 当作读过便条。
- 现有 Street 图片导览及最终淡入结束后，将同一份场景 Letter Hub 放大、居中展示；Hub 下方显示小字 `Click to continue`，不新增确认按钮或独立便条。
- 接受一次新的鼠标左键点击后，隐藏提示，平滑地同时缩小 Hub 并移动到现有左上角停靠位置。动画结束后恢复普通街区操作和 Hub 显隐规则。
- 展示和动画期间暂时占用移动、环顾、世界交互及数字键读信；保留 Tab 暂停／继续、重开和返回邮局。导览退出帧、确认点击及暂停菜单点击均不能穿透。
- 复用现有信件卡片、图片、文字和真实任务状态，不改变当前完整模式／Demo 的卡片可见配置，不新增活动任务。保留 `1/2` 实体信封查看、Q1 必要问路／信箱与投递完成条件。

## Capabilities

### New Capabilities

无。扩展已有街区入口与 Hub 能力。

### Modified Capabilities

- `district-delivery-hub`：增加开场居中放大、点击后缩小停靠、暂停与清理行为；普通游玩仍使用保存的左上角布局。
- `q1-delivery`：替换“入口读取已有会话并补未读笔记”，改为读取已有会话并等待 Hub 交接，取消 Q1 自动补读门槛。
- `street-chapter-two-intro`：图片导览结束后交接至 Hub 开场，Hub 停靠结束才进入自由操作，保持一次性交接与取消恢复。

## Impact

- 代码：`Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs`、`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`；核对 `CompactDistrictDemoController`、`StreetChapterTwoIntroController`、`DistrictStampedLetterInspectionController` 与 `PlayerControlGate` 的既有互斥，仅在需要时补入口交接，不重写其独立业务。
- 场景／文字：`Assets/Scenes/CompactDistrict_dev.unity` 的 `DistrictDeliveryHubCanvas/HubContent` 及相关保存引用；增加一个场景 TMP 提示。EN 显示 `Click to continue`，ZH 对应“点击继续”，沿用本地化系统。没有新贴图、Prefab、Package、声音、存档格式或构建配置需求。Unity 基线为 `6000.3.23f1`。
- 设计依据与逐场景边界：已查阅 `../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 S06／Q1 与 §7，`../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §1–3 的双卡 Hub、H4／K2／K3、读信与入口交接，以及 `../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 S06 和 Q1。受影响的是 S06→街区／Q1 的显示入口；既有 S05 图片导览内容保留，正式 H4 储物柜接缝不在本次实现范围，S07 出口条件不改。
- **明确冲突**：主设计 S06、场景规范 S06 和 `1028-refactor-ch2-letter-inspection` 的 design／delta 仍规定保留剧情便条补特写；开发计划 H4 也保留相应业务记录。本 change 按用户 2026-10-29 的明确要求，替换其中 **Q1 街区开场** 的自动纸片与已读门槛。Q2 自身业务便条、共享历史 flag 和其他 change 的范围不随之删除；旧的“三信 Hub”主规格由活动双任务 change 接续，本次不恢复第三封信。本轮只创建新 change 规划，不改上述主文档或其他 change，不把尚未同步的描述当作本次行为依据。
- 验收覆盖两种街区模式、EN／ZH、三种画幅、已有便条 flag 的两种值、导览交接、连续点击、暂停／重开／禁用及读信回归。规划、源码实施与 Unity 手动验收分开记录。
- 小范围实现假设：开头指当前图片导览结束后；等待阶段点击屏幕任意位置均可继续，默认仅接受新的左键按下；首版放大约 1.6 倍、动画约 0.6 秒并缓入缓出，均可调且需受画幅约束。普通暂停／关闭读信不重播 Hub 开场；新进入街区和显式重开会重新展示。
