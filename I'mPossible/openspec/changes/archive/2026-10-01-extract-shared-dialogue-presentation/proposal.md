## Why

Q1 的门口对白需要自动推进、长停顿和可靠取消，而 S01 目前只在 `PlayVideoSlot` 中内嵌字幕时序，在 `ShowStatus` 中内嵌临时文字生命周期。提取已有呈现机制并补齐场内对白需要的调度，可以使办公室和街区共享文本播放，而不复制整段视频控制器。

## What Changes

- 从 S01 的字幕更新、临时文字显示与清除机制提取 `SubtitlePresenter`，由 S01 视频占位与状态提示通过独立通道回接使用。
- 新增最小 `DialogueSequencePlayer` 和行数据：稳定 `DLG_*`／`OST_*` key、显式显示时长、行间默认约 1.5 秒、场景长停顿、动作 cue 和完成／取消回调。
- 新对白从现有 `LocalizationManager` 取文本；S01 现有字符串可经兼容输入保留，不能借重构改变 V00／V01 字幕节奏、字体、淡出或当前静音交付。
- 支持立即停 VO、约 0.3 秒后清字幕；支持取消后拒绝旧回调、重复触发保护和禁用清理。范围判断由场景负责，转头本身不取消。
- 不实现 Q2／Q3、视频解码、音频混音器或持久存档；Q1 的台词和门口动作由后续场景 change 配置。

## Capabilities

### New Capabilities

- `shared-dialogue-presentation`: 共用字幕通道及可自动推进、暂停、取消和本地化的场内对白播放。

### Modified Capabilities

无。既有 `json-localized-text` 的语言切换与英文回退语义保持。

## Impact

- 预计新增 `Assets/Scripts/Shared/Dialogue/SubtitlePresenter.cs`、`DialogueSequencePlayer.cs`、`DialogueLine.cs` 和 `.meta`；修改 `S1OpeningController.cs` 中字幕／状态文字调用。依赖现有 `Assets/Scripts/Localization`，不复制 manager、不升级 Package；Unity `6000.3.23f1`。
- 来源：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §3 S01、§4 Q1、§7 对白规则；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` H1／K2；`../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md` S01 V00／V01；`04b_scenes_ch2.zh-CN.md` Q1.2；`05_systems.zh-CN.md` §4；`06_dialogue_and_text.zh-CN.md` Q1 ID。
- 明确新增部分：当前源码没有通用场内 NPC 对白播放器，取消与 VO 钩子属于补齐能力，不宣称这些代码已存在于 H1。S01 的视频仍由 S01 驱动，本 change 提取文字机制。
- 差异处理：Q1 的中文台词在简明设计与场景／台词表有不同版本，播放器只引用 ID，不把其中任一文本定为最终录音稿。Q1 的完成后约 5 米关门与 Q2 的约 2.5 米离开中断不能由共用播放器混为同一条件。
- S01 回归采用已归档 S01 规格及手动两局步骤；对白工具无外部依赖、无新可见选择 UI。交付明确未运行 Unity 编译、自动化测试或构建。
