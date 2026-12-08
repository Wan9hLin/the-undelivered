## 1. 实施

- [x] 1.1 核对并记录 Player、相机、BlueHOusePlaceholder、NPC_BlueHouse、TimeBoard、NPC_TicketMan 及现有 UI 的场景引用；记录后两者已有 Collider 所在层级，交付可检查的绑定清单，保留摆放与碰撞体配置。
- [x] 1.2 适配移动／脚步／镜头反馈与准星的探索条件，静态核对 Ch3 不再要求 Q1／Q2 实例，Ch2 原绑定仍成立。
- [x] 1.3 接入共用交互目标选择和输入租约，为 TimeBoard 与 NPC_TicketMan 预留现有 Collider 绑定；核对 NPC 子层级命中能映射到唯一目标，单次按键只路由到一个有效目标，不提前实现渡轮剧情。
- [x] 1.4 接入暂停、继续、本章重开及缺失引用诊断，提供初始姿态与租约释放的可观察记录。

- [x] 1.5 按最新场景将 FerryTimetable 的目标、Collider 与提示锚点重新绑定至 `SeashoreEnvironment/TimeSign`，兼容当前保存资产中的父级拼写 `SeashoreEnviroment`；取消旧 TimeBoard 的时间表目标注册，不自动删除模型或覆盖用户摆放，交付更新后的引用清单。

## 2. Unity Editor 手动验收

- [x] 2.1 由用户手动执行：在 Editor 打开 Ch3_Dev，从原站位走动、冲刺、环顾，确认无瞬移且房屋与 NPC 未被重建。
- [x] 2.2 由用户手动执行：在交互提示出现时暂停、继续、重开两次，确认无点击穿透、重复 UI 或控制锁；回到 Ch2 检查原移动与提示。

- [x] 2.3 由用户手动执行：分别直进 Ch3 和重开后，确认只有新 TimeSign 提示时间表动作，旧 TimeBoard 不再响应；NPC_TicketMan 仍可作为另一来源，提示、距离、遮挡及子层级命中正确。

## 3. 交付

- [x] 3.1 交付实际改动文件、Inspector 引用、可运行入口与终点清单；与 proposal 的影响范围逐项对照，列出新增与修改的 Scene／Prefab／脚本／资源。
- [x] 3.2 记录上述手动验收结果、尚未验证事项及素材缺口；确认未把未跑的检查或占位内容写成正式验收通过。

预计审核范围：Assets/Scenes/Ch3_Dev.unity；拟新增 Assets/Scripts/Chapter3/ 下的场景绑定与流程入口；按需最小调整 CompactDistrictTestPlayer、DistrictPlayerViewMotion、DistrictInteractionReticle、CompactDistrictDemoController、WorldInteractionTagView；复用 Shared/Interaction 与 Shared/State。

## 2026-11-11 用户验收确认

用户在本对话确认本 change 已测试完毕，并明确授权同步主 specs、归档及所需 Perforce 操作。据此补记剩余任务完成；验收来源为用户确认，本次归档没有重新运行 Unity 编译、自动化测试或 Player 构建。此前实施记录中的待验收说明为当时状态，以本次确认作为归档依据。

任务 1.5 的绑定已由后续蓝屋／渡轮接入完成：保存的 Ch3_Dev 中唯一 FerryTimetable 目标组件为 2077369793，Collider 为 214132381，promptAnchor 为 1896093909；foundation.targets 与 ferry.timetableTarget 均引用该目标。当前场景无 TimeBoard 注册；参见 implementation-notes.md 的归档补记。
