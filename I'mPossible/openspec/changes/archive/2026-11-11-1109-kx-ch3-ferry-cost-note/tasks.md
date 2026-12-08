## 1. 实施

- [x] 1.1 将现有 SeashoreEnvironment/TimeSign 与 NPC_TicketMan 的 Collider、提示锚点及售票员交谈朝向显式绑定到两个来源；配置时间表完整五项事实和 S08-TICKET-01 至 07 对话，交付引用及文本映射清单，核对未移动对象或重复添加 Collider。
- [x] 1.2 建立统一查询完成入口及岛屿线索门槛，接入现有 Collider 的有效距离、遮挡与子层级目标归属判断；核对重复来源只触发一次，靠近或碰撞不自动推进。
- [x] 1.3 使用 `Assets/SeashoreArt/Texture/Original Note.PNG` 作为共用便签纸面，制作共用便签数据与中央视图，将 S08-GO-01 至 05 分别映射到五条成本，核对字幕与便签独立文案。
- [x] 1.4 接入字幕 cue、书写节奏、暂停与重开清理，交付带会话代次的第一张完成接口和内容快照。

## 2. Unity Editor 手动验收

- [x] 2.1 由用户手动执行：在 Editor 分别重开后仅与 SeashoreEnvironment/TimeSign 交互、仅与 NPC_TicketMan 交互，观察同样的五条便签；先查信息后再敲门确认不能越过前置。
- [x] 2.2 由用户手动执行：书写中暂停十秒再继续，重复来源通知并重开，核对无漏写、重复或旧回调。

- [x] 2.3 由用户手动执行：分别测试两个现有 Collider 的正面命中、超距、被场景遮挡、NPC 子层级命中与两个候选接近时的选择；确认提示与交互指向同一目标，不穿墙、不串目标，暂停时不响应，并核对原摆放与 Collider 配置保持。

- [x] 2.4 由用户手动执行：确认时间表新引用与 Collider 属于 TimeSign，旧 TimeBoard 不响应；检查第一张便签确实引用 Original Note.PNG，原图比例正确，标题和五条动态文字均在纸内可读。

## 3. 交付

- [x] 3.1 交付实际改动文件、Inspector 引用、可运行入口与终点清单；与 proposal 的影响范围逐项对照，列出新增与修改的 Scene／Prefab／脚本／资源。
- [x] 3.2 记录上述手动验收结果、尚未验证事项及素材缺口；确认未把未跑的检查或占位内容写成正式验收通过。

预计审核范围：Assets/Scenes/Ch3_Dev.unity 中现有 SeashoreEnvironment/TimeSign／NPC_TicketMan 及各自 Collider、提示锚点与对话朝向绑定；拟新增 Chapter3 便签数据／呈现与渡轮查询控制；复用 ObjectInspectionPresenter、WorldInteractionQuery、DialogueSequencePlayer、SubtitlePresenter、LocalizationManager；uGUI／TMP 便签视图；JSON 文本资源。

## 2026-11-11 用户验收确认

用户在本对话确认本 change 已测试完毕，并明确授权同步主 specs、归档及所需 Perforce 操作。据此补记剩余任务完成；验收来源为用户确认，本次归档没有重新运行 Unity 编译、自动化测试或 Player 构建。此前实施记录中的待验收说明为当时状态，以本次确认作为归档依据。
