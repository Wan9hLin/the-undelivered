## Why

当前 CompactDistrict_dev 完整双任务结束后仅淡出到黑屏 `pending`，缺少可观看的叙事收束。使用已有 102–111 图片，按 ch2 intro 的图片加字幕形式呈现蓝屋信、Noah 和陪她去车站的故事，让本次演示有连贯的结尾。

## What Changes

- 在当前完整模式 Q1 与玫瑰石 Q2 均真实完成、最后成功提示确认并经过原有 5 秒有效等待及约 0.6 秒淡出后，以十张图片替换 `pending` 占位文字。两种任务完成顺序均只启动一次。
- 固定播放 `Assets/Resources/PreviewPics/image 102.png` 至 `image 111.png`，不跳号、不去重；保持 intro 的完整画幅、底部两行字幕、自动计时及当前代码支持的全局左键切下一张方式。
- 为每张图编写 EN／ZH 文案，沿用 intro 的第一人称叙述与现有本地化系统。逐图正式拟稿、key 和时长写入 design.md。
- 用户于 2026-10-30 明确确认：这是演示用静态结尾；108 原图的两个选项只是画面，不增加按钮或分支。按其后续修订，111 播放结束后显示纯黑背景和中央较大白字 `Thank you for playing!`，不自动弹出暂停菜单；Tab 可手动打开原菜单以重开街区或去邮局。
- 暂停冻结播放；完成后保留结束画面与世界输入阻断，Tab 收起菜单也不会重新启动街区任务或重播。重开和离场清理旧播放。
- 致谢屏出现后，等待左键松开再接收下一次点击以退出游戏；独立 Player 退出，Editor 停止 Play，切图点击或菜单点击不穿透退出。

## Capabilities

### New Capabilities

- `street-chapter-two-ending`: 双任务结束后的十图结尾、双语逐图字幕、输入与暂停、结束菜单和取消恢复合同。

### Modified Capabilities

无。双任务完成门槛、intro 正常入口及 Q1-only Demo 的既有收尾保持；新合同覆盖当前未规格化的 pending 呈现扩展。

## Impact

- 预计新增结尾 definition/controller 与数据资产，通过现有 Q1 出口交接；小范围修改 `Q1DeliveryController.cs`、`CompactDistrictDemoController.cs`、`Assets/Resources/Localization/en.json`／`zh.json` 和 `Assets/Scenes/CompactDistrict_dev.unity`，必要时补充专用 Editor 配置工具。新脚本／资产带 Unity `.meta`。不改 PreviewPics 原图，不引入新 Package、视频、配音、音乐或构建配置；Prefab 只在实地检查确认确有需要时涉及，当前不计划修改。
- 已确认项目 Editor 为 `ProjectSettings/ProjectVersion.txt` 的 **6000.3.23f1**。场景和数据资产通过后续 Unity Editor／CLI 配置，不手写序列化场景 YAML。不重构七图 intro 的专用校验，不改变现有 DevMode 只跳过开场的语义。
- 来源：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 S07、§5 S08／S09、§6 S10；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` §3 K4／K5／H5；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` §S07；`04c_scenes_ch3_epilogue.zh-CN.md` §S08／S09／S10。主设计优先于旧版 04c 中三任务与旧回忆映射。
- **已确认的演示偏离**：正式设计要求 S07 的包／时刻表交互、S08 身体行动选择、V09 玩家截图回忆及 S10 办公室转椅；本次在开发街区的 pending 出口以固定图片概要呈现 S08–S09，不实现或代替验收这些正式功能。108 的选择卡仅原图内容，不能被视为正式选择 UI。原图为夕阳，106 的手表显示 9:00，与正式次晨 8:32／8:55 登船及母亲 9:00 巴士存在时间线差异；字幕避免新增具体钟点，不重写主设计。没有独立 ch4 文档，用户确认按尾声 S10 作为叙事参考；没有办公室图片，不补写第五篮或转椅已发生。
- 蓝屋信始终未送达，不添加失败、成功评价或“任务完成”的主题结论；Noah 亲手交信，不写成 Bodhi 代送。不填补未定义的新故事 V09 映射。
- 验证采用静态资源／引用核对与用户 Editor 手动验收；不自动运行 Unity 编译、自动化测试或 Player 构建。引用设计与开发计划保持原文件不变。
