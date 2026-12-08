## Context

见 [proposal.md](proposal.md) 的动机与来源。本任务适配 Unity 6000.3.23f1 和项目既有 Shared／CompactDistrict 架构；实现前置：`1109-kx-ch3-foundation`。本 change 存在跨模块呈现、状态或生命周期交接，因此保留设计文档。

## Goals / Non-Goals

**Goals:** 信件查看、寻找蓝屋与敲门对话，交付本阶段可被下游使用且可取消的完成契约。

**Non-Goals:** 不扩展可玩岛屿、货币系统、正式跨进程存档或旧 S10；不实施其他 change 的叙事阶段，不以开发占位代替成片验收。

## Decisions

1. 复用 EnvelopeInspectionMotion／InspectionInputAdapter 的翻面与收起规则，给蓝屋信独立身份，不伪装成 Q1 或 RoseBadge。按 1 查看／收起，周日便条附在信上，不设独立按键或查看身份。提示直接复用 Ch2 的 StampedLetterInspectionCanvas 和 `ch2.letter_inspection.exit_hint`，不用额外说明框或把 E 混入读信提示。已有 DistrictStampedLetterInspectionController 依赖 storyOwner 与街区任务映射，只提供 Ch3 薄适配，不能为读信伪造 Q1 完成。

2. 按用户 2026-11-09 的修订，使用 `SeashoreEnviroment/Bluehouse` 与原 NPC_BlueHouse，门绑定 `Door_BlueCottage_Right` 及其 BoxCollider。门口、室内、穿门、室外交谈及玩家站位使用独立锚点。NPC 初始藏在门内，按 E 敲门后复用 Ch2 的 ConvenienceOwnerAnimation 走出、交谈、回屋；按 Ch2 仲裁控制并引导玩家到交谈点。楼梯补原网格 MeshCollider 支持实际行走，不改房屋、门的原摆放与碰撞体设置。

3. 通过完整对话结束事件写入 BlueHouseChecked／IslandClueHeard 本章状态；中断保留信件并允许重试。候选状态统一扩展 SharedStateStore，文档行号仅是内容映射，不直接声明已有运行时 key。

4. 字幕直接实例化 `Assets/Prefabs/UI_NPCSubtitlePanel.prefab`，由 Ch2 的 DistrictConversationPanel 处理说话人、两句一页、Next 有效点击与每页 8 秒自动推进。保留 prefab 原尺寸、字体与布局；不维护另一套 Ch3 Next。取消、暂停、重开及禁用清理走同一输入／代次契约；Esc 取消后可离开并回来重试。

## Risks / Trade-offs

用户追加的单信 Hub：从 `Ch2_Dev` 原 `UIs/DistrictDeliveryHubCanvas/HubContent` 复制现有 UI 到 `UI/LetterHub`，仅保留一张 BlueHouseCard，复用卡片的布局、字体、状态和数字提示、信封纹理裁切。由 Chapter3LetterInspection 薄适配管理本地化与探索／检视／暂停／交谈可见性，不伪造 Q1 或 RoseBadge 任务以满足原 DistrictDeliveryHub 固定双任务合同。原实体信查看和随信便条保持，目标文字移到 hub 下方避免遮挡。

- [Ch2 复用中仍有场景名、Q1／Q2 或演示条件] → 只提取本任务所需行为，保留原场景绑定，人工回归原入口。
- [共享 Ch3_Dev 与相邻 change 修改冲突] → 按前置顺序实施，以已有场景对象及明确引用交接；不使用批量自动配置覆盖用户摆放。
- [暂停／重开后旧回调回写] → 完成事件带会话代次，重置时取消旧演出并释放所属输入与声音。

## Migration Plan

先登记已有绑定与旧值，再挂本 change 的独立配置；未满足前置时只保留开发预览，不伪造正式完成。回退采用恢复本 change 新增绑定及配置的方式，保留用户原对象与其他 change 的内容。按 tasks.md 的 Editor 步骤由用户验收，正式媒体缺口单独保留。

## 内容映射

以下取自当前 Story，文档行号不代表已存在的资源 key。实施时通过现有本地化体系建立独立映射，不修改信件原材质。

| 文档行号 | 说话人 | 对白 |
| --- | --- | --- |
| S08-HOUSE-01 | Bodhi | 您好，我来找这封信上的收件人。请问还住在这里吗？ |
| S08-HOUSE-02 | 蓝屋住户 | 已经搬走了。 |
| S08-HOUSE-03 | Bodhi | 您知道搬去哪里了吗？ |
| S08-HOUSE-04 | 蓝屋住户 | 听说去了附近那座岛。 |
| S08-HOUSE-05 | Bodhi | 有具体的地址吗？ |
| S08-HOUSE-06 | 蓝屋住户 | 没有。我也不能确定现在还在不在那儿。 |
| S08-HOUSE-07 | Bodhi | 去那座岛，要从这里坐渡轮吗？ |
| S08-HOUSE-08 | 蓝屋住户 | 是的。到码头看看吧，那边有时间表，也有售票处。 |
| S08-HOUSE-09 | Bodhi | 好，谢谢您。 |
