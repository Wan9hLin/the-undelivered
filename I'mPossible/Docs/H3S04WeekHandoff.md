# H3 第五批：S04 星期分信交接

> 2026-10-27手机后续修订：正式S04周五现改为第30秒来信通知、点击拿起后读原留言，支持X／外部关闭与忽略；不再自动显示底部全文或通过注视弹UI。当前配置与验收见[H3S04PhoneMessage.md](H3S04PhoneMessage.md)和OpenSpec tasks第22节；下方第五批注视／自动字幕描述为历史。

> 2026-10-27补充：本文保留第五批历史配置。当前S04同事已规划换成真实角色，周一工作、周二交谈后离开及周五下班，并增加四次短跨日转场；当前对象与验收以[H3S04WeekExperience.md](H3S04WeekExperience.md)和OpenSpec tasks第20节为准。旧胶囊／旧手机模型与旧V05占位描述不再代表当前素材。

本页只对应 OpenSpec `implement-h3-postoffice-chapter-one` 的 6.1–6.5；故事段落为 GameDesign S04.1。正式声音、V05 内容与第一章最终盖章仍由后续任务负责。

## 时间与画面

| S04 绝对秒数 | 玩家可见内容 | 注视统计／交接 |
| --- | --- | --- |
| 0–7 | 周一字幕；原八封分信可操作 | 分信数量不影响时钟 |
| 7–14 | 周二字幕；7–11 两名同事在左侧交谈动作 | 7–11 看同事超过 2 秒记录 TUE |
| 14–21 | 周三字幕；窗边七秒雨粒子 | 14–21 看窗超过 2 秒记录 WED |
| 21–28 | 周四字幕；21–24 后侧走廊保持空白 | 21–24 看空走廊超过 2 秒记录 THU；当前没有笑声音轨 |
| 28–35 | 周五字幕；28–33 同事离场，28–30 桌上手机轻震 | 看离场同事或当时可用的手机超过 2 秒记录 FRI |
| 30–38 | 底部整段 `DLG_S04_VM` 视觉留言；看手机才显示 `OST_S04_VM_UI` 和进度 | 不看手机也推进；35 秒星期字幕收起，38 秒正常完成写逻辑 HEARD |
| 约 38–38.25 | 关闭新操作并渐入黑遮罩；遮罩完全覆盖后归位未提交的信章 | 进入 V05 阶段，保留黑色 `V05 / VIDEO PLACEHOLDER` 边界；V05 正片为任务 7.1 |

静音版的 `FLAG_S04_HEARD_VOICEMAIL` 表示本局留言逻辑段正常播完，不表示已有 VO 音轨。注视只写 `FLAG_S04_SAW_TUE/WED/THU/FRI` 统计，不调整故事分支或视频出口。切换 EN／ZH 只刷新正在显示的文字，不重置计时。周四无 Emilia 场内模型，也无“她在笑”的解释字幕。

星期字幕、底部留言、手机面板和原 S01 临时反馈处于独立层。留言期间原反馈移到上方，避免盖住整句。玩家可照常检查、翻面、选章和入篮；八封用完后不补信，时钟仍走到 38 秒。

## 场景物件与资源

- `H3 Chapter Flow` 上挂 `PostOfficeWeekController`，复用原 Chapter、V04 Controller、S1 Opening、PlayerControlGate、SharedSequencePresenter、唯一 Main Camera；不增加相机。
- `Assets/PostOffice/H3/S04WeekTimeline.asset` 是唯一时间数据；五个星期字幕和六个周边事件窗口为绝对秒数，不依赖协程等待当前信件完成。控制器 Inspector 的 Elapsed／Closing 供开发观察，不显示玩家 HUD。
- `H3 Chapter Flow/S04 Peripheral Events/Colleague A`、`Colleague B` 各有 `Visual - coat capsule`，无碰撞、无对白与可点击提示。周二原地交谈动作，周五沿左侧通道离场。`Tuesday Colleagues Sightline`、`Friday Departure Sightline`、`Thursday Empty Corridor Sightline` 是零模型目标；空走廊不放 Emilia。
- `Window Rain - FX_Rain` 复用项目已有 `Assets/POLYGONS/PolygonCity/FX/FX_Rain.prefab`，材质为 URP/Lit；实例放在窗附近，压窄发射盒并降低粒子数量。`Wednesday Window Sightline` 位于窗的室内侧。
- `Desk Phone/Visual - SmartPhone` 复用 `Assets/POLYGONS/PolygonCity/Prefabs/Props/SM_Prop_SmartPhone_01.prefab`，位于原桌左侧约 **(-2.9, 0.808, 3.18)**，不加碰撞，不覆盖原信／章／篮。该位置的坐姿视线避开了已有 Stamp_Set 碰撞体。手机 Visual 是子对象，便于替换；S04 新局开始时在 V04 遮挡内出现，周五轻微震动。
- Presentation Canvas（sortingOrder 80）新增 `S04 Weekday`、`S04 Voicemail Subtitle`、`S04 Phone Voicemail UI`、`S04 Exit Cover`。所有图像不拦截鼠标；Exit Cover 结束时控制输入与旧鼠标松手，V05 消费者启动自己的全屏呈现后释放本遮罩。

如果复制出一个**尚未配置**的 PostOffice 副本，退出 Play、先在 P4 checkout 该场景，再运行 `ImPossible/PostOffice/H3/Configure S04 weekdays and peripheral events`。工具会创建资源、Visual 子物件、字幕 UI 并绑引用；已经配置的正式场景重复运行会拒绝覆盖，不需要用户再次挂脚本。

## 玩家最短验证

1. 在正式 PostOffice 中 Play，按已有路线进入 V04。V04 约 55 秒后回到桌面，观察 Controller 的 Phase=`S04Week`、Elapsed 从 0 增长；周一到周五字幕各约 7 秒。分别试持续分信、快速用完八封和完全不分信，星期都按真实时间推进。
2. 周二转向左侧同事，见四秒交谈；周三看窗，见七秒雨；周四转向左后侧，走廊无 Emilia；周五可见同事离场和手机两秒轻震。错过窗口不补演。盯住可见目标超过两秒，Inspector／开发状态应只改变相应 `SAW_*`。
3. 周五从 30 秒起不看手机，底部留言仍显示至 38 秒；另一局看手机→移开→再看，面板随视线开关，底部字幕与计时不重播。35 秒星期文字消失，正常到 38 秒写 HEARD。取消／重开中的留言不写 HEARD。
4. 分别在拿信检查、左右翻面、拖着已盖章信和印章飞行时让时间到 38 秒。新输入立即关闭、屏幕渐黑，完全遮挡后旧信章归位；未松到篮的信不计完成，旧松手不触发下一阶段。随后阶段应为 V05，画面停在编号黑色占位，待任务 7.1 实现后才进入 V05 正式计时播放。

这组步骤是供 Henry 在 Editor 验收的预期；完成脚本与场景配置不能代替 OpenSpec 9.2／9.3／9.4 的实际运行记录。
