## Why

第二章当前确认范围只有两个投递任务：Q1 电影院／Henry 与 Clara、Q2 玫瑰石徽章／Madeleine 与 Theo。原规划误将旧姐妹来信、Marin 拒收保留为 Q3／Q4；需要把现有三任务街区调整为双任务街区，而非扩展为四项。

## What Changes

- **BREAKING**：完整街区只提供 Q1 电影院和 Q2 玫瑰石两项投递，两项间继续自由排序；Q1 内部遵循新版问路与坏信箱前置。
- 保存于场景的 Hub 改为两张卡，数字键 1／2 分别查看两封信及 Note；3／4 不打开旧任务内容。信件发放、交付后副本、状态、重开与输入占用使用同一活动任务映射。
- 旧姐妹／Marin 不再作为本轮可玩任务，不发信、不显示卡片、不开放世界交互，也不参与完成门槛；保留旧实现与数据身份，避免把旧姐妹 Q2 状态当作玫瑰石 Q2。
- 完整模式只在电影院和玫瑰石各自全部完成后通知 S07 一次；Q1-only Demo 仍只开放 Q1 世界任务并沿用原收尾，不等待 Q2，也不伪造其他任务完成。
- 五条街名按 Story 统一，Rue Berri 对应剧院旧址、Rue Rose 对应手工制品店；不新增精确目的地导航。
- 显式记录旧 S08 依赖姐妹／Marin 回忆与双任务范围的冲突；不以旧图或徽章图替代未定义的新剧情，不把后续码头主线计为已接通。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `free-order-district-deliveries`：双任务入口、自由顺序、完成门槛与旧任务停用。
- `district-delivery-hub`：双卡、显示编号与 Demo 可见性。
- `delivery-letter-inspection`：1／2 与两封信／Note 的明确映射，停用旧任务查看。

## Impact

- 涉及 `DistrictDeliverySession.cs`、`DistrictDeliveryHub.cs`、`DistrictDeliveryInspectionController.cs`、`DistrictDeliveryHandoff.cs`、`CompactDistrictDemoController.cs`、必要的状态／本地化／Q1 接线、`CompactDistrict_dev.unity` 与实际街牌引用；apply 时列具体已有文件供用户 checkout。
- 依赖 `1026-add-q2-rose-badge-delivery` 的独立完成／已读合同；最终联调要求两个 Q1 change 已实施。建议先 Q1 线索、再 Q1 演出，玫瑰石可独立制作，本集成最后实施。印章更名独立实施。
- 权威范围为用户 2026-10-26 明确的“两项任务”及 `Docs/Chapter2_DeliveryQuests_Story.md` 的 Q1／Q2 正文。GameDesign §4 S06–S07／§5 S08、DevPlan §3 K3–K5、`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 S06／旧 Q2／旧 Q3／S07 与 `04c_scenes_ch3_epilogue.zh-CN.md` 的 S08 仍含旧三任务及回忆依赖；本次按最新要求修订本 change，来源文档中的冲突另行记录，不继续保留旧任务为 Q3／Q4。
- change 目录名 `1026-expand-district-deliveries-to-four` 作为已有标识暂保留，名称中的 four 已不代表当前范围；引用均应明确它是双任务整合，不新建或移动 change。
- 保持 Unity `6000.3.23f1`、现有 uGUI 与共享服务。以 Editor 手动检查两种完成顺序及恢复路径；不默认编译、自动测试或构建，不将规划完成视为功能完成。
