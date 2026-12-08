## Why

玩家进入 CH2 街区后可能长时间没有找到 Q1 的第一位问路对象。增加一次 Bodhi 的自言自语，在 Hub 确认开始后超过四分钟仍未与 LaundryOwner 交谈时，提示去中央剧院附近询问洗衣店外的女士，帮助玩家继续主动探索。

## What Changes

- 以 Hub 开场 Next 的首次有效点击为计时起点，阈值为 240 秒；导览、Hub 等待及无效点击不启动计时，点击后的停靠动画计入。
- 超过阈值且尚未开始与 LaundryOwner 实际交谈时，只显示一次独白：`Me：或许我应该找central theater附近，那个站在Laundry外面的女士问问看。`
- 已呈现洗衣店首句对白或已有完成问路标志时取消提醒。仅靠近、出现 E 提示或自动就位失败不算已交谈；原问路线索仍只在完整对话正常结束时提交。
- 提醒沿用现有独白、本地化与 Me 发言样式，自动消失，不加 Next 或可见倒计时。字幕被任务对白、读信、暂停或章节过渡占用时延后，并在实际显示前复查条件。
- 同一 CH2 入口最多显示一次；重开 Street／新游戏取消旧计时与回调，重新有效点击 Hub Next 后重新计时。

## Capabilities

### New Capabilities

- `chapter-two-laundry-reminder`: CH2 Hub 确认开始后的四分钟单次 LaundryOwner 寻路独白及其取消、延后和重置规则。

### Modified Capabilities

无。新增提醒复用既有 Hub、Q1 和字幕能力；既有 60 秒轻微标记提示及完整问路解锁合同保持。

## Impact

- 预计实现涉及 `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs` 的有效点击通知，以及 `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs` 的章节入口计时、首句交谈记录和独白呈现。
- 文本接入 `Assets/Resources/Localization/zh.json`、`en.json`，建议新 ID 为 `DLG_Q1_LAUNDRY_REMINDER`。中文正文保持用户原文；英文采用现有 Central Theatre 名称，作为等义翻译。
- 场景为 `Assets/Scenes/CompactDistrict_dev.unity`。优先复用运行时接线和字幕面板；只有新增序列化配置需要保存时才修改场景。不新增 NPC／Prefab、美术、音频、Package 或构建配置；Unity 版本已核对为 6000.3.23f1。
- 设计依据：[GameDesign](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md) §4 S06／Q1（自由探索、洗衣店为首站）、[DevPlan](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md) §1、§2、§3 K2（Kx 街区范围、复用已有功能），以及 [04b](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md) 的 S06／Q1“必要路线”。本需求补充原文未规定的超时提醒，与上述路线及完成条件无冲突；S05 静默段不显示本提醒，S07 开始后取消。
- 规划假设：四分钟按未暂停的 scaled 游戏时间累计；开始后普通读信、Q2 对话等时间计入，但等待空闲再显示；实际洗衣店首句出现即算“讲过话”；本句暂定显示 6 秒并允许调参，按现有独白自动时序结束。上述细节为本提案的默认解释。
- 验证采用 Unity Editor 手动验收：真实 Hub 点击、240 秒边界、交谈抑制、暂停、繁忙延后、重开和两种任务顺序。提案阶段仅创建规划文件，引用的项目文档保持原样。
