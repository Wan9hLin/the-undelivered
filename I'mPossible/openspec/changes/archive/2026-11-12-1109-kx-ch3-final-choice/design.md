## Context

见 [proposal.md](proposal.md) 的动机与来源。本任务适配 Unity 6000.3.23f1 和项目既有 Shared／CompactDistrict 架构；实现前置：`1109-kx-ch3-home-consequence-note`。本 change 存在跨模块呈现、状态或生命周期交接，因此保留设计文档。

## Goals / Non-Goals

**Goals:** 双便签最终选择界面，交付本阶段可被下游使用且可取消的完成契约。

**Non-Goals:** 不扩展可玩岛屿、货币系统、正式跨进程存档或修改 Henry 的结局内部演出；不实施其他 change 的叙事阶段，不以开发占位代替成片验收。

## Decisions

1. 使用任务 3／4 保留的同一数据源重排视图，不重新书写或复制内容；均等布局适配 16:9、4:3 和宽屏。

2. 新状态 S08_FINAL_CHOICE 候选值 UNSET／FERRY／HOME，由本章提交入口执行只写一次。SharedStateStore 旧 Route 仅支持 A／B，实施时新增兼容的本章定义或显式编码映射；不能直接把 HOME 写进现有 A／B 限制，也不把旧 FLAG_S08_PATH 当新选择。

3. 展示前有双完成门槛及新输入帧门槛；点击立即锁分支、禁用双方按钮并发送含会话代次的提交事件。缺少任务 6 时开发接收器显示明确分支占位，不能伪造正式结局完成或解除世界控制。

## 共用纸面素材

最终双便签比较继续引用任务 3 的 `Assets/SeashoreArt/Texture/Original Note.PNG` 纸面配置，不新制替代纸面，不把字幕或条目写死在原图。保持原图比例与标题／条目的安全区；最终重排复用已完成的文本数据，验证缩放后文字仍可读且不超出纸边。

## Risks / Trade-offs

- [Ch2 复用中仍有场景名、Q1／Q2 或演示条件] → 只提取本任务所需行为，保留原场景绑定，人工回归原入口。
- [共享 Ch3_Dev 与相邻 change 修改冲突] → 按前置顺序实施，以已有场景对象及明确引用交接；不使用批量自动配置覆盖用户摆放。
- [暂停／重开后旧回调回写] → 完成事件带会话代次，重置时取消旧演出并释放所属输入与声音。

## Migration Plan

先登记已有绑定与旧值，再挂本 change 的独立配置；未满足前置时只保留开发预览，不伪造正式完成。回退采用恢复本 change 新增绑定及配置的方式，保留用户原对象与其他 change 的内容。按 tasks.md 的 Editor 步骤由用户验收，正式媒体缺口单独保留。

## 2026-11-11 已确认的正式结局交接

用户已确认：**双便签选择 → Ch3 淡黑 → 直接进入 PostOffice 对应结局**，不再由 Ch3 播放独立 `V10_A`／`V10_B`。接口为 `ImPossible.PostOffice.H5.PostOfficeS10Entry.LoadPostOfficeAtS10(ending, expectedGeneration)`，FERRY 映射 `PostOfficeS10EndingVariant.WorthDeliver`，HOME 映射 `PostOfficeS10EndingVariant.Later`。

Game Design／DevPlan／04c 中尚存的独立 AI 结局视频及“禁止调用 S10”是旧技术路线；本次用户确认允许调用 Henry 已交付的**带参数、两套作者道具**的 S10，不能把它误当成无分支的旧共同结局。历史剧情的跨夜寻找、回信与照片等仍需与邮局呈现单独核对，入口参数本身不能证明这些内容已实现。Henry 接口与场景是下游依赖，不在本批重写；本次只更新 OpenSpec 计划。

### 已实现接口与职责

`ChoiceCommitted` 在按钮提交时发生，`EndingRequested` 在约 0.6 秒淡黑完成后发生。任务 6 订阅后者，同步校验 `IsCurrent(request)` 并调用 `TryClaimPresentation(request, out lease)`；不能同时订阅两事件各加载一次。`request.Generation` 是 Ch3 本章代数，`request.SessionGeneration` 才是 Henry 的 `expectedGeneration`。现有 `Submission.VideoId` 仅保留旧兼容／诊断语义，不能据此继续路由独立视频。任务 5 已完成项不倒签；任务 6 安装接收器之前保留已有 DEV 锁定占位。
