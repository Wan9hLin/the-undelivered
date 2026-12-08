# 《未送达之物》设计圣经 · README

本目录是 15 分钟互动叙事游戏《未送达之物》（I'mPossible · The Undelivered）的设计圣经，补充三份 PDF（Thought Flow、Game Flow、Production Script）未能展开的**设计原因、期望体验及应避免的做法**。

本文面向两类读者：
1. 制作游戏的工程师和美术人员。
2. 团队使用的 AI 编码工具（如 Codex）。为方便工具读取，ID、状态标志和触发器名称统一保留英文。

> 中文校译：2026-09-28，逐份对照 `Korean-original/` 下的同名韩文原文。仅修正翻译，不改变原文设计决策；原文自身的矛盾或待定项仍予保留。文件引用及技术标识符保留原名。

---

> **2026-11-09 章节视频接缝**：S07／V08 内完成取出最后一封蓝屋信、查看便签“星期天。必要时把 Bodhi 拖去。”，然后直接切入 Ch3 游戏场景并交还控制。转场前没有玩家物件检查门槛；见 [D-24](09_decisions_log.zh-CN.md)。

> **2026-11-08 时间与成本补充**：蓝屋寻找与港口选择在傍晚；渡轮单程两小时，当晚不能回家，次日才能返回，会耽误次日上班。以 [D-23](09_decisions_log.zh-CN.md) 及已同步的故事／04c 为准；具体发船与返航钟点仍待定。

> **2026-11-06 剧情基线覆盖说明**：第三章与结局已按用户提供的 `Chapter3_Ending_Optimization.pdf` 修订；当前优先阅读 [游戏设计](../ImPossible_TheUndelivered_GameDesign_ZH.md)、[中文故事稿](../the-undelivered/zh.md)、[02 故事圣经](02_story_bible.zh-CN.md)、[04c 双结局](04c_scenes_ch3_epilogue.zh-CN.md) 与 [D-22](09_decisions_log.zh-CN.md)。第二章以 [当前双任务剧情稿](../Chapter2_DeliveryQuests_Story.md) 为准。
>
> 其余尚未同步的 `01／03／04a／04b／05／06／07／08／10／11／12`、`Korean-original/`、英文故事及旧 PDF 中，涉及 Noah、南站、V09、旧 V10、共同 S10、蓝屋位置／航班频次的条目均为历史参考。特别是 `06` 旧对白 ID、`07` 旧镜头表及 `05` 旧触发条件不能直接作为新结局实现要求。旧 S03 蓝屋地址统一到港口附近；新第三章不依赖街区截图。PDF 未规定的细节按新版 04c 的待定项处理，不能从旧稿自动补回。

## 1. 阅读顺序

首次接触项目时按以下顺序阅读。

| 顺序 | 文件 | 用时 | 读完后可了解 |
|---|---|---|---|
| 1 | (PDF) 1_Thought_Flow | 10 分钟 | 游戏为何形成现在的样子 |
| 2 | (PDF) 2_Game_Flow | 10 分钟 | 15 分钟如何展开 |
| 3 | (PDF) 3_Production_Script | 30 分钟 | 所有场景、对白与制作形式 |
| 4 | `01_vision_and_pillars.md` | 15 分钟 | 五个设计支柱与反目标 |
| 5 | `03_emotional_pacing.md` | 15 分钟 | 哪里强烈，哪里安静 |
| 6 | `04a/04b/04c_scenes_*.md` | 60 分钟 | 各场景详细规范 |
| 7 | `05_systems.md` | 30 分钟 | 各系统的规则 |
| 8 | 其余文件 | 按需 | 对白 ID、视频镜头表、心理学依据、决策日志、美术与技术 |

分配 AI 任务时，先让它读取 `12_codex_guide.md`。

## 2. 文件列表

```
00_README.md               本文件
01_vision_and_pillars.md   愿景、核心问题、设计支柱、反目标
02_story_bible.md          世界观、信件办公室、人物背景、事件时间线
03_emotional_pacing.md     场景强度曲线、安静段落、音乐／UI／输入密度规则
04a_scenes_ch1.md          第一章场景规范（S01–S04）
04b_scenes_ch2.md          第二章场景规范（S05–S07、Q1–Q3）
04c_scenes_ch3_epilogue.md 第三章与双结局（S08／S09-A／S09-B；旧 S10 废弃）
05_systems.md              盖章、视线／注意、行为选择、门口模板、标记、截图回忆、视频衔接、存档
06_dialogue_and_text.md    所有对白与屏幕文字（含 ID）
07_video_shotlist.md       V00–V10 镜头表
08_psychology_notes.md     设计所参考的心理学研究
09_decisions_log.md        已确认决策、待定决策、修改记录
10_art_direction.md        美术方向（由团队持续补充）
11_tech_notes.md           技术事实与待定项（由团队持续补充）
12_codex_guide.md          AI 编码工具工作指南
```

## 3. 依据的优先顺序（Source of Truth）

文档发生冲突时，按以下顺序处理：

1. **已获用户确认的最新专项修订**：第三章／结局以 `Chapter3_Ending_Optimization.pdf` 与本次修订后的 `02／04c`、游戏设计和中文故事稿为准；第二章以当前双任务剧情稿为准。
2. **`3_Production_Script`（旧 PDF）**：仅在未被专项修订覆盖的场景继续作为对白、顺序与制作形式的依据。
3. **本设计圣经（`04_*`、`05_*`）**：剧本未细定的交互、状态和触发器。
4. **`2_Game_Flow`（PDF）**：结构摘要。
5. **`1_Thought_Flow`（PDF）**：方向与原因。

发现冲突时，先记入 `09_decisions_log.md` 的“待定决策”，不要自行修正设计。决策确定后，再同步修改剧本与设计圣经。

## 4. 如何维护设计圣经

本文是持续更新的工作文档。`10_art_direction.md` 与 `11_tech_notes.md` 目前仍有约一半内容待团队补齐。

规则：
- **决策改变时，先记录到 `09_decisions_log.md`。** 写明日期、内容、原因和决策者。
- 再修改相关文件；剧本对白变化时，同步修改 `06_dialogue_and_text.md`。
- 更新文件顶部的“状态”行：已确认／进行中／待定。
- AI 所做的修改遵循同样流程；分配任务时附上“修改后在 09 中记录”的要求。
- 不直接删除历史想法，使用删除线或“已废弃”标记；保留放弃原因，便于后续理解。

## 5. 术语

| 术语 | 含义 |
|---|---|
| 形式（format） | 段落的制作方式：GP／CH／NA／VD／TX，见下表 |
| 段落（segment） | 场景内的最小单位，每段使用一种形式 |
| 场景（scene） | S01–S10、Q1–Q3 |
| 节拍（beat） | 叙事或交互节点；旧 S08 的 NOTICE／LISTEN／UNDERSTAND 三节点已废弃 |
| 许可提示（permission cue） | 对方说“没关系，你走吧”的时刻，也是游戏的道德测试 |
| 回忆（memory／safety net） | 旧第三章的静帧机制；本次已退出主线 |
| 门口模板（doorway template） | Q1–Q3 NPC 对话共用的场面调度 |

### 形式代码

| 代码 | 名称 | 说明 |
|---|---|---|
| `GP` | GAMEPLAY | Unity 玩法。由玩家操作；不行动就不推进 |
| `CH` | BEHAVIORAL CHOICE | Unity 行为选择。由实际移动与行为分支，不用选择按钮，绝不能做成视频 |
| `NA` | NARRATIVE | Unity 场内演出。NPC 简单动作与对白，或 Bodhi 双手自动工作的段落 |
| `VD` | CUTSCENE VIDEO | 预制作视频，风格与 Unity 美术一致 |
| `TX` | TEXT / UI | 屏幕文字：笔记、信件、时刻表与系统提示 |

## 6. ID 规则

- 场景：`S01` … `S10`；任务：`Q1`、`Q2`、`Q3`。
- 段落：`S02.3`，表示场景 2 的第三段；各场景规范中有对应表。
- 视频：当前 `V00` … `V08`，新增文档编号 `V10_A`／`V10_B`；旧 `V09` 与南站 `V10` 废弃。新工程资源键待实现。
- 状态标志：`FLAG_<SCENE>_<NAME>`，如 `FLAG_S02_FOLLOWED`。
- 触发器（触发区域／交互）：`TRG_<SCENE>_<NAME>`，如 `TRG_S08_APPROACH_NOAH`。
- 事件：`EVT_<NAME>`，如 `EVT_QUEST_COMPLETE`。
- 对白：`DLG_<SCENE>_<NN>`，如 `DLG_S01_03`；完整列表见 `06_dialogue_and_text.md`。
- 屏幕文字：`OST_<SCENE>_<NN>`。
- 截图静帧：`CAP_Q1`、`CAP_Q2`、`CAP_Q3`。

翻译时不改变这些 ID。
