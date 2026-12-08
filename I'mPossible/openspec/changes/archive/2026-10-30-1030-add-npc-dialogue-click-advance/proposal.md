## Why

当前 NPC 字幕只能按计时自动推进，读完较快的玩家仍需等待。用户要求交谈时点击鼠标直接进入下一句话，让玩家自行缩短普通对白的等待。

## What Changes

- 当前街区洗衣店 8 句、便利店 7 句、Henry 20 句和 Madeleine 13 个剧情节点（含第 2 节点的三个字幕节拍）支持鼠标左键单击推进当前一句；双方台词均可推进，无须瞄准 NPC 或字幕。
- 保留不点击时的自动播放；点击结束当前行的文字／VO 和普通行间等待，每次按下最多推进一个字幕节拍。按住不连续推进，开场、分段衔接和收尾不复用同一帧点击。
- 接信、行走、转向、取石、展示和最终持稳等动作完成条件继续生效；点击仅缩短字幕阅读等待，不瞬移角色、不跳过动作。动作尚未完成时最多保存当前节拍的一次推进请求，满足条件才进入下一拍。
- 暂停、检查、任务菜单或其他输入占用期间不推进，也不把点击留到恢复后。末句经手动结束仍走原有完成流程，Q1 截图与 Q2 持物条件均保留。
- 不新增下一句按钮或常驻点击提示。鼠标右键／中键、信箱独白、视频／图片导览、办公室时间轴、未实现的 Noah／尾声交互不在本次接入范围。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `shared-dialogue-presentation`：增加显式启用的 NPC 点击推进策略及输入、动作门槛、生命周期合同；保留默认自动播放和不启用调用的原有时序。

## Impact

- 预计实现涉及 `Assets/Scripts/Shared/Dialogue/DialogueSequencePlayer.cs`、`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`、`Assets/Scripts/CompactDistrict/Q2DeliveryController.cs`，必要时新增独立的输入适配脚本。复用现有控制门与 Input System，不引入 Package，不变更 Unity 6000.3.23f1（已读取 `ProjectSettings/ProjectVersion.txt`）。
- 共用播放器不能按 `npc` 通道自动开放点击：坏信箱两句独白也使用该通道；Q2 开场三拍直接调用字幕呈现器，必须单独接入相同合同。
- 预计无需新 Scene、Prefab、美术、动画或本地化文本；采用运行时显式配置，实施时提供实际改动清单。无构建配置变更；只安排静态核对和用户 Unity Editor 手动验收。
- 参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` 第 4 节 Q1／Q2 与第 7 节对白规则；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 第 3 节 K2／K3 和第 4 节完成、恢复验收；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 Q1「必要路线／Henry 接信与完成」及 Q2「13 句与道具顺序／绑定与恢复」。受影响场景逐项为 Q1 问路和交付、Q2 接信交付；S05／S06／S07 主线接缝不变。
- **设计差异**：主设计第 7 节明确写“无逐句点击”，开发计划将共用能力称为“自动对白”。按本次明确需求，将 NPC 对话调整为“自动播放并允许主动点击提前推进”；保留动作、业务完成与身体行为选择条件。本阶段不修改引用的设计文档，也不改动两个活跃 change 的任务状态。
- **假设**：“点击鼠标”采用左键；“下一句话”指下一个现有字幕节拍，末拍点击正常结束该段；无点击继续自动播放。点击不裁剪关键动作，这是维持既有叙事／交付顺序的兼容边界。
