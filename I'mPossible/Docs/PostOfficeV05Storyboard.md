# V05 Saturday night 故事板与正式片源

## 2026-11-13 当前呈现

第30批当前使用`Assets/PostOffice/Video/V05_v3.mp4`（1920×1080、30fps、451帧、约15.033秒、单音轨），与V06_v3一起仅显示剪映中已做好的黑框。第29批的程序黑框、黑底和Picture缩放已移除，恢复原面板等比显示；旧素材／Importer及原播放清理、最终落印→V06→S06保持。以下第28／29批V2说明作为历史，不能视为当前程序黑框规则。

第29批为V05／V06的V2正式视频增加播放器黑框：首帧即有上下各8%纯黑覆盖，保留画面原比例、实际解码时长和音轨。结束、开发跳过、失败或Restart释放覆盖层；其余视频和下方旧故事板回退保持原样，不修改片源。

为避免遮住V05顶边的人物，画面等比完整放入框内区域，左右必要留白也为纯黑；不裁切、拉伸或加工原片。

`refine-postoffice-chapter-one-experience` 第28批改用 `Assets/PostOffice/Video/V05_v2.mp4`（约15.10秒、1280×720、约24.04fps、363帧、一条音轨）。先经周六晚转场、傍晚场景／门口转镜头／黑框停留，再完整播放片源画面和自身音轨；不叠下述旧故事板字幕或占位UI。原V05.mp4及两版Importer、故事板／字幕资源保留，仅缺源或失败时使用原回退；开发跳过及最终落印保持。当前片尾直接经最终落印／黑幕→V06_v2→S06，没有旧试玩卡或V07。配置与复查见 `H3SaturdayV05Handoff.md`。

以下为原30秒故事板的制作及验收历史，不作为正式新片源的播放时钟。

## 对应游戏流程

GameDesign **S04.2 V05 周六夜晚 → S04.3 最终盖章**。本轮属于 `refine-postoffice-experience`，H3 后续任务仍暂缓。两条 S02 分支仍经 V04、S04 星期段进入 V05。

当前试玩开关开启：完整 30 秒结束后显示原英文试玩卡，等玩家点击进入 `CompactDistrict_dev`；等待时不执行最终盖章。关闭开关后，保留原最终盖章与黑幕结尾。

## 图片节奏

使用 `Assets/PostalOfficeART/Storyboard/V05` 的原 PNG，保持源图比例，显示在画面上部；下部显示英文对白。

| 图片 | 时间（秒） | 叙事用途 |
|---|---|---|
| 01 | 0–6 | Emilia 倚门，互说 Tomorrow |
| 02 | 6–9 | Blue house |
| 03 | 9–12 | 主管来电，Tonight? |
| 04 | 12–13 | 看时钟 |
| 06 | 13–14 | 看桌子 |
| 05 | 14–17.5 | 看 Emilia；15 秒后说明文件问题 |
| 07 | 17.5–22.5 | Go / It won't take long / Dangerous thing to say |
| 08 | 22.5–26.5 | 再次承诺及 Okay |
| 09 | 26.5–30 | 关门末帧，保持到 30 秒后直切 |

第 **10／11** 张是视频之后的盖章画面，本轮不放入 V05。静图用上述顺序表达目光，不宣称已制作连续镜头运动。Scene 8 的对应复拍仍需素材制作阶段实现，同机位及一秒／一秒／一秒的节奏应保持。

## 英文对白

| 时间（秒） | 显示内容 |
|---|---|
| 3–4.3 | Emilia: "Tomorrow." |
| 4.5–5.8 | Bodhi: "Tomorrow." |
| 6.1–7.3 | Emilia: "Blue house." |
| 7.5–8.8 | Bodhi: "Blue house." |
| 9.8–11.4 | Bodhi: "Tonight?" |
| 15.1–17.3 | Bodhi: "Something's wrong with the files." |
| 17.7–18.5 | Emilia: "Go." |
| 18.7–20.1 | Bodhi: "It won't take long." |
| 20.3–22.3 | Emilia: "Dangerous thing to say." |
| 22.7–24.5 | Bodhi: "Next time. I promise." |
| 25.1–26.1 | Emilia: "Okay." |

仅更新 `DLG_S04_01`～`DLG_S04_11` 的英文值。原周五留言、V00～V04、其他英文键及中文表保持。无对白时不显示动作或制作说明；未交付的来电／对白音轨本轮不补。

## 挂载与调整

已由 Editor 工具挂入 `PostOffice`，无需手动创建或挂脚本。

- 场景的 `PostOfficeFinaleController` 绑定原 V05／V05Captions、新 V05Storyboard、专用 RawImage 与 viewport。
- 图片对象在原共用视频 panel 下的 `V05 Storyboard Viewport/Frame`；字幕继续使用原 V05 videoCaption，字号 34、下方居中。
- `V05Storyboard.asset` 控制每张图的停留时间。`V05Captions.asset` 控制对白窗口，两者使用原同一 30 秒时钟。
- 安装菜单：`ImPossible > PostOffice > Configure V05 storyboard`。仅在非 Play 的 PostOffice 中操作；编辑受控场景、字幕或已有轨道前先 checkout。重复配置复用原对象。
- 缺少有效轨道、图片或显示引用时，回退原编号占位与新英文稿。结束、Restart、取消或禁用会清空纹理和字幕、隐藏专用显示，并恢复共用 UI。

## 如何验证

1. 正常完成 S01 后，在挂有 `PostOfficeChapterOneController` 的对象 Inspector 点击 `Preview S04 via Stay after real S01`，等待星期段结束进入 V05；也可走正常完整流程。
2. 等待完整 30 秒，核对九图、十一句英文及 12～15 秒“时钟→桌子→Emilia”顺序；末图应为关门，没有提前盖章图或旧占位标题／进度条。
3. 完整结束才出试玩卡，等待时不偷偷盖章；关闭临时试玩开关应接原自动盖章与黑幕。
4. 在首图、中段和关门时 Restart；新局不残留图片／字幕，重复进入正常。通过原 Inspector 快进视频也应正确清理。
5. 检查 16:9 及较窄画幅：图片不拉伸，英文在图片下方可读；复核 V04 图片／对白／回 S04 接缝。

## 2026-10-09 验证结果

授权 Unity 编译通过；自然 V05 播放 **30.002 秒**，73 项专项检查通过，包括九图／十一句、三次目光、片尾卡片等待、两种关闭试玩开关路径、原最终盖章／黑幕、首中末 Restart、取消／禁用、真实 Inspector 快进、四种缺资源回退及 V04 复核。16:9 与较窄画幅图片等比、下方字幕完整；截图已核对。

179 份保护文件与基线相同，原场景几何仅调整已批准的 V05 字幕区域；英文恰好十一键改变。八份 Edit、五份 Add 已核对。已退出 Play，原输入／时间倍率／Game View 恢复，测试设备清除，场景无未保存修改。

详细方法、结果与截图索引见本地 `Library/CodexV05StoryboardValidation/verification.md`。V05 自身为完整自然播放；前置 S01／V02／V04／星期段用有效阶段和时钟准备，V04 仅专项复核。本轮未重跑完整主线或街区加载，未制作未交付音轨或后续 Scene 8。Perforce 提交由 Henry 审核执行；本轮不构建 Player。
