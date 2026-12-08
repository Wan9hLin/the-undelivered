## 1. 实施

- [ ] 1.1 接入真实双任务完成后的正式 S07 接收器，核对原事件、等待与一次通知，不改变 Q1／RoseBadge 自身完成合同。
- [ ] 1.2 绑定 V08 的片源或明确占位，视频内呈现取出蓝屋信和便条；结束直接进入 Ch3 并交还控制，核对无额外物件检查门槛、旧址目标与岛屿信息揭示顺序。
- [ ] 1.3 接入同局 Ch3 场景进入及必要运行时场景条目，核对 Ch2 完成保留且不会全局重置。
- [ ] 1.4 将旧十图自动出口改为仅独立预览，核对 Q1-only 和开发跳开场隔离；交付旧状态失效与重开说明。

## 2. Unity Editor 手动验收

- [ ] 2.1 由用户手动执行：在 Editor 手动跑 Q1→RoseBadge 与反向，再分别只与现有 SeashoreEnvironment/TimeSign／只与现有 NPC_TicketMan 的 Collider 交互、选择两路，记录八种组合均接到 PostOffice 的正确 RuntimeArrival／WorthDeliver 或 RuntimeArrival／Later 结局，使用任务 6 的唯一接收器而不二次加载，且跨场景后对象引用有效、没有重复对象或串目标。
- [ ] 2.2 由用户手动执行：在 S07 播放、物件检查、场景交接、两张便签和结局阶段分别暂停与重开，确认单次进入与清理；单独核对 Q1-only 原收尾。

## 3. 交付

- [ ] 3.1 交付实际改动文件、Inspector 引用、可运行入口与终点清单；与 proposal 的影响范围逐项对照，列出新增与修改的 Scene／Prefab／脚本／资源。
- [ ] 3.2 记录上述手动验收结果、尚未验证事项及素材缺口；确认未把未跑的检查或占位内容写成正式验收通过。

预计审核范围：CompactDistrict/Q1/Q1DeliveryController、DistrictDeliverySession、StreetChapterTwoEndingController 与相关出口绑定；S07／V08 数据与主线读信交接；Chapter3 正式入口；按需 Ch3_Dev／CompactDistrict_dev Scene 与 EditorBuildSettings，供运行时加载使用，不执行构建。

末段验收以 Henry 的带参 S10 为目标，不能把 Ch3 的 DEV 端点、旧 V10_A／V10_B 诊断标签或 AsyncOperation 完成当作联合结局通过；任务 6 负责接口接入，本 change 只验证整链路。
