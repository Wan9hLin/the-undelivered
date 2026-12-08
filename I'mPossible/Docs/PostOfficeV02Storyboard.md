# V02：故事板占位和英文稿

本次对应 GameDesign **S02.2「No known address」→ S02.3 门／椅选择**。V02 使用原六张图，完整自动播放 25 秒；动作由图片表达，下方显示原稿对白。不是正式视频或配音交付。H3 其余任务仍暂缓，S02 结束后的临时街区入口保持。

## 图片节奏

| 原图 | 绝对秒数 | 停留 | 内容 |
| --- | --- | --- | --- |
| 01.png | 0–5.5 | 5.5 秒 | Emilia 到桌前，三句开场问答 |
| 02.png | 5.5–15.5 | 10 秒 | 信封特写、NO KNOWN ADDRESS、地址四句对白 |
| 03.png | 15.5–16.8 | 1.3 秒 | 看钟，静默停顿 |
| 04.png | 16.8–20 | 3.2 秒 | 看桌面，明天再去／可以 |
| 05.png | 20–23.5 | 3.5 秒 | Emilia 已走到门口，最后一句 |
| 06.png | 23.5–25 | 1.5 秒 | 开门末图，无对白 |

图片按源 PNG 比例完整显示；下方独立文字区防止对白挡住画面。信封原图没有印字，因此在第二张图的空白标签处叠 `NO KNOWN ADDRESS`。不改变原图或 Importer。

## 十句英文原稿和窗口

| 秒数 | 显示内容 |
| --- | --- |
| 0.6–1.8 | Emilia: “Almost done?” |
| 1.9–2.7 | Bodhi: “Almost.” |
| 2.8–5.3 | Emilia: “You said that an hour ago.” |
| 5.7–10 | Emilia: “East 3rd, the temporary housing. The system couldn't find an address.” |
| 10.1–12.1 | Bodhi: “Because there isn't a real one.” |
| 12.2–13.3 | Emilia: “There's no address.” |
| 13.4–15.5 | Emilia: “Doesn't mean there's no one there.” |
| 16.8–18.5 | Bodhi: “We can go tomorrow.” |
| 18.8–19.7 | Emilia: “We could.” |
| 20.6–22.7 | Emilia: “I'll just take a look.” |

程序只修改 `en.json` 的 DLG_S02_01～10；其他键和 zh.json 保留本轮起点。英文稿按本次 Henry 提供的 script 校正，增加说话者和引号以便无配音时辨认。

## 场景配置与后续调整

已配置后无需手动挂脚本。引用位于 `H3 Chapter Flow` 的 **Post Office S02 Controller → Optional V02 storyboard**。

- `Video02 Storyboard`：`Assets/PostOffice/H3/V02Storyboard.asset`，六图与绝对开始／结束秒数、源图比例。
- `Video02 Captions`：`Assets/PostOffice/H3/V02Captions.asset`，十句和信封标签窗口。
- 图片层：现有 Presentation/Video Cover 下的 `V02 Storyboard Viewport/Frame`，子对象 `Envelope Label`。
- Editor 菜单：**ImPossible → PostOffice → Configure V02 storyboard**。该工具用于恢复本次默认配置，重复执行不增加第二套对象。它会恢复本文默认时刻；自行调时后不要再运行它覆盖调好的参数。

以后调节节奏时同时调整两份轨道，图段连续覆盖 0–25 秒，字幕落在对应图段内。无需改变原序列计时、门口相机或输入锁。轨道缺失、图片缺失或窗口无效时回退原编号占位；配置齐全时隐藏旧编号、进度和大号信封框。

## 末帧和声音

第 06 张保持到 25 秒，原 BeforeReveal 在遮挡下打开原门、准备 DoorView，随后直接切入可操作选择，不加黑幕。**手绘末图与实际 3D 场景不是相同图像**；Henry 已确认本次占位衔接限制。正式成片仍要使用 Unity 同机位参考做精确首末帧匹配。

V02 沿用全部邮局声音暂停；本次没有新增 VO、音乐或门声。进入 Choice 后恢复原房间声与英文起身提示。原门／椅选择、轻微走路起伏和临时试玩出口保持。

## Unity 手动验收

1. 从 PostOffice 开始，完成 S01，观察傍晚自动工作后进入 V02；按上述图段自动播放，无需点击。
2. 阅读十句英文，特别检查信封长句、信封上的标签和看钟／开门无对白停顿；无占位标题、进度条或原大信封框。
3. 25 秒结束后门已打开、视角朝门，立即接原英文起身提示；按 W/A/S/D 起身，原门／椅交互有效。
4. 在 V02 首／中／末段 Restart，确认旧图与字幕不盖新局，下一次 V02 从第 01 张重新开始。
5. 在 16:9 和较窄 Game 画幅检查整张图片不拉伸／裁切，文字不溢出。

## 文件范围

新增：故事板数据脚本及 meta、V02Storyboard 资源及 meta、Editor 配置脚本及 meta、本说明。修改：S02 控制器、V02Captions、V02 十个英文值、PostOffice 场景、本 change 四份规划。用户已 Add 的原六图及 meta 保持字节不变。提交由 Henry 审核执行。

## 本轮验证记录

2026-10-08，Unity 6000.3.23f1 脚本编译通过，专项 Play 的 **65 项检查全部通过**。

- V02 按原序列时钟自然播放 **25.002 秒**，六图顺序和十句英文均正确；信封标签只在第二张图出现，看钟与开门保留无对白停顿。旧编号、进度和大号信封框均隐藏。
- 实际切换 16:9 与 16:10 Game 画幅检查：图片按源 PNG 比例显示，长句完整、不溢出且不遮挡图片。截图已人工查看。
- V02 全程保留输入锁，房间声、脚步声和交互声均暂停；结束时原门打开、原 DoorView 就绪，无额外黑幕。Choice 恢复房间声与原起身提示，真实 W 输入可起身，原 Follow 分支仍可提交。
- 首／中／末段 Restart、旧票据失效、直接取消、禁用、缺轨道／缺图片回退、后续 V03／V04 呈现恢复和重复进入单套 UI 均通过。边界检查使用运行时准备和临时资源，不改正式配置。
- 退出 Play 后 PostOffice 未标记脏，图片层关闭且纹理清空；原 Game View、动态输入、后台运行设置和实际输入设备已恢复。场景文件与本次挂载保存后的哈希一致，最终 Editor Console 错误为 0。
- 58 份保护文件与本轮起点一致，包含原六图／meta、Kx／共用源码、街区场景、V00／V01 和暂停 H3 的任务。英文仅修改 DLG_S02_01～10；现有实体 Transform 没有改动。新增七份文件的 P4 Add 和已有文件 Edit 已核对。

验证通过直接准备有效 S02 阶段进入 V02，**没有重跑完整 V00／S01 长流程**；25 秒 V02 自身按自然时间推进。手绘末图与 3D 门口的画面差异仍按 Henry 已确认的占位限制记录，最终剪辑节奏可由 Henry 试玩确认。原任务 6.2 的声音响度／循环接缝人工试听仍待确认。本轮未构建 Player 或提交 P4。

详细方法、结果 JSON 与八张截图索引见本地 `Library/CodexV02StoryboardValidation/verification.md`；Library 为本机验证记录，不纳入提交。
