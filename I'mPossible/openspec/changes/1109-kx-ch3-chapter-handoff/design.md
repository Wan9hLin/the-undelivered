## Context

见 [proposal.md](proposal.md) 的动机与来源。本任务适配 Unity 6000.3.23f1 和项目既有 Shared／CompactDistrict 架构；实现前置：`1109-kx-ch3-foundation`、`1109-kx-ch3-blue-house-investigation`、`1109-kx-ch3-ferry-cost-note`、`1109-kx-ch3-home-consequence-note`、`1109-kx-ch3-final-choice`、`1109-kx-ch3-dual-endings`。本 change 存在跨模块呈现、状态或生命周期交接，因此保留设计文档。

## Goals / Non-Goals

**Goals:** Ch2 到 Ch3 章节交接与整体联调，交付本阶段可被下游使用且可取消的完成契约。

**Non-Goals:** 不扩展可玩岛屿、货币系统、正式跨进程存档或修改 Henry 内部演出；不实施其他 change 的叙事阶段，不以开发占位代替成片验收。

## Decisions

1. 沿用 DistrictDeliverySession.ReadyForS07 的真实 Q1 与 RoseBadge 完成门槛和 districtReadyForS07 出口通知，增加正式接收器并确保只订阅一次；不补写完成状态。

2. 现有完整模式出口不再默认播放 102–111／Thank you，改接 V08 与主线物件检查；旧十图资源与手动预览保留。Q1-only 行为不变，开发跳开场不等于跳过正式后续。

3. 区分正式进入 BindExisting 与独立开发 NewChapterRun。共享会话保存 Ch2 完成和信件身份，Ch3 本章初始化只清除旧 Ch3 临时状态，禁止在正式场景加载中调用全局 BeginNewRun。

4. 正式进入 Ch3 后继续使用任务 3 已绑定的现有 `SeashoreEnvironment/TimeSign`、`NPC_TicketMan` 及 Collider，保持同一引用与输入仲裁，不在跨场景入口另建售票员或时间表。使用 Unity 现有场景加载和淡黑能力；确认 Ch3_Dev 在运行时场景列表内，补必要条目但不调整 Editor 或 Package、不构建。保持旧 S08_BEAT／FLAG_S08_PATH／S10 数据不可解释为新最终选择；H6 跨进程持久化不在此宣称完成。

## Risks / Trade-offs

- [Ch2 复用中仍有场景名、Q1／Q2 或演示条件] → 只提取本任务所需行为，保留原场景绑定，人工回归原入口。
- [共享 Ch3_Dev 与相邻 change 修改冲突] → 按前置顺序实施，以已有场景对象及明确引用交接；不使用批量自动配置覆盖用户摆放。
- [暂停／重开后旧回调回写] → 完成事件带会话代次，重置时取消旧演出并释放所属输入与声音。

## Migration Plan

先登记已有绑定与旧值，再挂本 change 的独立配置；未满足前置时只保留开发预览，不伪造正式完成。回退采用恢复本 change 新增绑定及配置的方式，保留用户原对象与其他 change 的内容。按 tasks.md 的 Editor 步骤由用户验收，正式媒体缺口单独保留。

## 2026-11-11 已确认的正式结局交接

用户已确认：**双便签选择 → Ch3 淡黑 → 直接进入 PostOffice 对应结局**，不再由 Ch3 播放独立 `V10_A`／`V10_B`。接口为 `ImPossible.PostOffice.H5.PostOfficeS10Entry.LoadPostOfficeAtS10(ending, expectedGeneration)`，FERRY 映射 `PostOfficeS10EndingVariant.WorthDeliver`，HOME 映射 `PostOfficeS10EndingVariant.Later`。

Game Design／DevPlan／04c 中尚存的独立 AI 结局视频及“禁止调用 S10”是旧技术路线；本次用户确认允许调用 Henry 已交付的**带参数、两套作者道具**的 S10，不能把它误当成无分支的旧共同结局。历史剧情的跨夜寻找、回信与照片等仍需与邮局呈现单独核对，入口参数本身不能证明这些内容已实现。Henry 接口与场景是下游依赖，不在本批重写；本次只更新 OpenSpec 计划。

完整链路的末段复用任务 6 的唯一接收器：Ch2 → V08／Ch3 → 双便签选择 → PostOffice RuntimeArrival。任务 7 不再次订阅选择事件或另调一次加载 API。只使用既有捕获会话代数，不在场景接缝重置整局。用户已更新的 V08 内取信／便签视频入口按最新 Game Design 执行，本次接入 Henry 不恢复旧的额外交互门槛。
