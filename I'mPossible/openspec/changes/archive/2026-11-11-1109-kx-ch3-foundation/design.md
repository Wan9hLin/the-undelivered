## Context

见 [proposal.md](proposal.md) 的动机与来源。本任务适配 Unity 6000.3.23f1 和项目既有 Shared／CompactDistrict 架构；实现前置：无；可独立开始。本 change 存在跨模块呈现、状态或生命周期交接，因此保留设计文档。

## Goals / Non-Goals

**Goals:** Ch3 场景基础与共用模块接入，交付本阶段可被下游使用且可取消的完成契约。

**Non-Goals:** 不扩展可玩岛屿、货币系统、正式跨进程存档或旧 S10；不实施其他 change 的叙事阶段，不以开发占位代替成片验收。

## Decisions

1. 通过显式 Inspector 引用绑定已有对象，不按名称自动重建。本次绑定清单（新时间表路径以用户最新说明为准）：房屋实际名为 `BlueHOusePlaceholder`（原计划称 `BlueHousePlaceholder`），住户为 `NPC_BlueHouse`，时间表为 `SeashoreEnvironment/TimeSign`，售票员为 `NPC_TicketMan`（用户称 `NPC_ticketMan`）。时间表已按用户最新说明改为 `SeashoreEnvironment/TimeSign`；此前 TimeBoard 的 BoxCollider 检查记录仅适用于旧对象，不能直接沿用到 TimeSign。实施时重新核对新对象及其 Collider、层级和提示锚点；售票员 prefab 实例已有 BoxCollider。保留这些对象的位置、缩放及 Collider 配置，交互逻辑通过显式目标／Collider 引用接入，不因大小写差异创建重复对象。

2. 优先复用 CompactDistrictTestPlayer、PlayerControlGate、WorldInteractionQuery 和 WorldInteractionTagView；为镜头反馈、准星和菜单增加按场景绑定的探索条件，不能仅删除场景名判断却保留对 Q1 的强依赖。替代方案是复制整套 Q1 Controller，但会把任务状态带入 Ch3，故不采用。

3. 本 change 拥有基础交互仲裁与暂停／重开清理。后续 change 注册目标和呈现阻断；每次呈现只释放自己持有的输入租约。重开 Ch3 清除本章进度，正式进入绑定现有会话，不能顺手清除 Ch2。

## 场景替换增量

用户指定的新时间表为 `SeashoreEnvironment/TimeSign`。当前磁盘 Scene 的父级仍拼作 `SeashoreEnviroment`，其引用的环境 prefab 已有 `TimeSign` 子对象；Scene 中仍存在旧 `TimeBoard`。实施时按实际层级显式引用新子对象，核对 Editor 保存状态，不以拼写差异重建或重命名环境。将 FerryTimetable 目标、Collider 和提示锚点从旧板迁移到新对象，旧板不再注册时间表交互；保留其他人放置的模型，不自动删除旧物件。已完成任务与 implementation-notes 保留为此前实现记录，以下新增待办单独验收。

## Risks / Trade-offs

- [Ch2 复用中仍有场景名、Q1／Q2 或演示条件] → 只提取本任务所需行为，保留原场景绑定，人工回归原入口。
- [共享 Ch3_Dev 与相邻 change 修改冲突] → 按前置顺序实施，以已有场景对象及明确引用交接；不使用批量自动配置覆盖用户摆放。
- [暂停／重开后旧回调回写] → 完成事件带会话代次，重置时取消旧演出并释放所属输入与声音。

## Migration Plan

先登记已有绑定与旧值，再挂本 change 的独立配置；未满足前置时只保留开发预览，不伪造正式完成。回退采用恢复本 change 新增绑定及配置的方式，保留用户原对象与其他 change 的内容。按 tasks.md 的 Editor 步骤由用户验收，正式媒体缺口单独保留。
