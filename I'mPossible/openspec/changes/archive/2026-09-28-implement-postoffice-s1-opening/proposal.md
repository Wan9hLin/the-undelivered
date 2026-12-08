# Proposal

## Why

现有 `implement-postoffice-s1-opening` 已完成五封固定教程、V00／V01 占位、纸鹤留桌及自动分信，原任务清单一度为 27/27。2026-09-28 修订的 GameDesign S01 与 DevPlan H2 进一步明确了教程后追加分信、8:43 时间字幕、纸鹤接缝、提示节奏和镜头范围；Henry 同时确定采用「选章后点信落印」，保留此前指定的信件检查、拖拽和错篮回位优化。本 change 继续补齐这些场景 1 缺口，不把旧完成度当作新版验收结果。

## What Changes

- 从现有 `PostOffice` 场景以标明 **V00** 的全屏占位视频开场，按新版脚本呈现五行世界介绍字幕；18 秒结束后切到同机位的第一人称办公桌。
- 保留固定的 `CLOSE → DELIVER → RETURN → HOLD → CLOSE` 教程及四篮／四章。未选章时，点未盖章信仍先浮到镜头正中心、翻面，再显示检查 UI；读过档案并返回桌面后，点正确章使它轻微浮起表示待盖，随后点当前信才让章飞去落印。待盖期间点信不得重开检查 UI，也不得开始拖拽；落印结束后才能按住已盖章信拖入正确篮。错章只轻微回弹、显示既有英文提示，不选中、不落印；错篮释放仍让信回原位。
- 继续使用已装配的八封 `Envelope_New_Normal_Visual` 美术信及其 `Letter` 交互父对象；追加分信需要扩展或复用相同的父子结构。
- 检查信件时模型从桌上的 HOLD 印章面翻到背面；检查 UI 在同页左上显示 From、偏右显示 To，不显示信件 ID，也不再提供 Front／Back／Cancel 按钮。点击 Archive 后信件翻回 HOLD 印章面，再显示档案；Return 或 Escape 返回桌面。
- 五封教程后继续生成随机类别的可手动分信；再完成三封或经过 20 秒时进入约 3 秒的 `8:43 AM` 时间字幕。字幕消失后，玩家下一次点待处理信触发约 1 秒的纸鹤落信动画，随后播放标明 **V01** 的 10 秒全屏占位，以字幕承载 Emilia 与 Bodhi 对白。返回 Unity 后纸鹤留在桌上；不在场景中演出 Emilia 人物，也不提供纸鹤收藏／忽略、抽屉／落地或旧 S6 位置结果。
- V01 后演示约 15 秒自动分信，以底部视觉字幕依次呈现 `9:16 AM → 10:48 AM → 12:03 PM`，末节拍后留出淡出时间。此时玩家仅能环顾办公室，不能手动分信；结束于明确的场景 1 演示终点并可重新开始。保留现有信件模型、盖章／入篮动画和无声占位。
- 将 S01 的常驻进度和操作 HUD 收敛为必要的短暂提示：首封停滞时轻微提示、第二封提示选章，此后不持续显示教程文案；错误章仍保留 Henry 指定的底部英文反馈。桌前环顾范围调整到左右约 ±90°、上下约 ±40°，维持水平转动不侧倾。
- 继续保持已删除的 `DEFER` 名称、Emilia 场内来访及纸鹤双分支不回归。按 Henry 本次指示，现阶段不生成或播放盖章、入篮、视频、对白或蒙太奇声音；待 Sound Design 素材完成后再接入。

## Capabilities

### New Capabilities

- `postoffice-s1-opening`: 场景 1 从 V00、固定教程、追加分信、8:43 字幕与纸鹤接缝、V01、自动分信到可重开终点的可见流程。

### Modified Capabilities

无；该 change 尚未归档为主规格，直接修订其现有 delta spec。

## Impact

- **设计范围：** 以 [当前 GameDesign](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md) 的 S01 和[新版 DevPlan](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md) H2 为准，时间字幕、拿信落纸鹤与提示细则参照 [design bible `04a` S01](../../../../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md)。Henry 的既定输入与文档在三处不同：错篮回位而不接受、From／To 同页而不右键翻页、当前静音而不播放临时声音；本次保留 Henry 的明确要求。场景 2、第一章后半、完整 H1 跨场景移动／视频能力及尾声第五篮由后续工作实现。
- **工程：** 预计修改 `Assets/Scripts/PostOffice/S1` 的选章／落印与阶段状态、`Assets/Tests/Editor/S1RunStateTests.cs` 的状态行为、`Assets/Scenes/PostOffice.unity` 的信件视觉池及必要引用；复用现有 Input System、uGUI、TMP、办公室美术与印章／入篮动画。视频未交付时继续使用明确标号的全屏占位 UI，不新增场景、Unity 包或音频资产。
- **原型决定：** 五封固定教程完成后进入可随机追加分信的短段；追加三封或 20 秒后显示时间字幕，下一次拿信才触发纸鹤及 V01。追加段与 V01 后自动段必须各有足够的信件视觉对象，不把目前八封中的后三封同时算作两个阶段。Henry 明确保留错篮回位、From／To 同页、检查翻面、正确篮拖拽入篮和现有无声要求；它们优先于设计文档中与之相冲突的输入描述。
- **交付：** Unity 版本保持 `6000.3.23f1`。Perforce 是权威版本控制；Henry 审核并开单、提交实际编辑文件，本 change 不自行操作 Perforce。实现阶段不主动运行 Unity 编译、自动测试或 Player 构建；交付明确的 Unity Editor 手动步骤、成功判据和未验证项。此前 27/27 仅代表旧范围，新任务按第 7 节验收。
