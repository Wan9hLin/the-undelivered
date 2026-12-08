## Why

Q2 第 4、8 节点字幕过长，玩家对白标签也需要统一为 Me。本 change 补记原 Q2 归档后已完成的两项调整；用户已明确验收，并授权补建独立 change 后归档。

## What Changes

- Q2 第 4 节点在 “with his family.” 后拆为两个字幕节拍，第 8 节点在 “all these years.” 后拆为两个节拍；中文在对应语义处拆分，保留正文和原剧情顺序。
- 新增的后半句独立计时、独立接受既有左键推进；原节点动作只在前半句开始时触发。保留 13 个剧情节点，第 2 节点仍为三拍，全段共 17 个字幕节拍。
- 所有现有玩家对白的 Bodhi 说话人标签显示为 Me，包括中英文表和 S1 开场字幕；保留字体颜色、正文、旁白和他人称呼中的角色姓名。
- 记录用户验收与静态检查结果，不重新实施已完成的代码，也不重新运行 Unity 验收。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `rose-badge-delivery`：补充第 4、8 节点的双字幕节拍及计时、推进、动作触发约束。
- `shared-dialogue-presentation`：补充玩家对白说话人标签统一显示 Me 的要求。

## Impact

- 已实施文件：`Assets/Scripts/CompactDistrict/Q2DeliveryController.cs`、`Assets/Scripts/PostOffice/S1/S1OpeningController.cs`、`Assets/Resources/Localization/en.json`、`Assets/Resources/Localization/zh.json`。标签共修改 63 处（英文表 39、中文表 22、S1 开场 2）。无新 Scene、Prefab、Package、资源或构建配置。
- 依据 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` 的第一章 S01–S04、第二章 Q1／Q2，以及 `../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 的对白、本地化和手动验收范围。
- 场景对应：S01–S04 参考 `../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md` 的 V01、V02、V04、V05 字幕与剧情；Q1／Q2 参考 `04b_scenes_ch2.zh-CN.md` 的 Q1、Q2 章节。仅调整现有显示玩家标签的字幕，不为原本无标签的中文对白增设标签。
- 与文档的差异：设计文档中的 Bodhi 仍是角色身份；Me 仅为玩家说话人标签。Q2 的“13 句”按原 13 剧情节点保留，实际字幕细分为 17 拍。既有主规格已批准的单信件模型、展示和返回站位规则继续有效；设计圣经中展开信纸等旧演出要求不在此 change 重新实施。未发现新增叙事或玩法冲突。
- 工程版本已核对为 Unity 6000.3.23f1。先前 JSON 格式、文本键和仅替换标签的检查通过；用户确认验收。本次不宣称代理执行了 Unity 编译、Play 测试或 Player 构建。
- 提交注意：S1OpeningController.cs 本地 #19，先前 checkout 提示 depot #20，提交前仍需用户同步并处理 resolve；验收完成不代表已提交。
