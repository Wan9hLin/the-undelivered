# 三行街区 Hub 实施与手动验收

## 状态映射

| 固定行 | 初态 | 中间状态 | 终态 |
| --- | --- | --- | --- |
| Q1／1 | 待处理 | 沿用信箱／门口局部流程 | FLAG_Q1_COMPLETE → 已交付 |
| Q2／2 | 待处理 | FLAG_Q2_COMPLETE → 已交付，分支尚可未结算 | 分支结算不改变已交付措辞 |
| Q3／3 | 待处理 | FLAG_Q3_COMPLETE 且未回包 → 信待收回 | 已回包 → 已处理·未送达 |

所有状态由 DistrictDeliverySession 读取原会话，无 UI 完成数／任务推进副本。启用和 RunReset 时先重读，状态事件只触发刷新；Q1–Q3 不按完成次序重排。EN／ZH 通过现有本地化刷新。

## 实际改动与接线

- 新建 DistrictDeliveryHub.cs。CompactDistrict_dev 原 Q1DeliveryController.BuildRuntime 自动添加它；Canvas order=25、参考分辨率 1280×720，左上三行面板 370×168，留出字幕、中心 E 提示和右上完成提示区域。
- 修改 Q1DeliveryController.cs 的运行时接线；复用上一 change 的 DistrictDeliveryUI.cs 和会话契约；en.json／zh.json 追加四种状态与查看文案。
- Hub 仅正常街区显示，任意 ObjectInspectionPresenter 打开或 SharedSequencePresenter 播放时隐藏。URP MemoryCaptureService 同步只渲染世界相机，屏幕叠加 Canvas 不进入记忆图；Q1 世界导航根仍由原捕获隐藏参数处理。
- 未新增 Scene／Prefab；新 C# 的 .meta 由 Unity 导入生成。Q2／Q3 实际状态转换由后续自由投递 change 接入。

## Unity Editor 手动步骤

1. CompactDistrict_dev 进入 Play，关入口便条后应看到三行。核对 QID、待处理和 1／2／3 查看提示；页面不包含倒计时、收件地址箭头或精确导航。
2. 依次测试 1280×720 和 1920×1080（以及常用窄比例）；三行文字应完整，底部字幕、E 和右上 QUEST COMPLETE 保持可读。
3. 按 1／2／3 查看时 Hub 隐藏，Esc 退出后恢复同一状态。切 EN／ZH，行身份和状态即时更新；打开共享视频演出时隐藏，退出后恢复。
4. 完成 Q1，仅 Q1 行更新。自由投递接入后先做 Q3：拒收时仅 Q3 更新为信待收回；亲手回包后仅 Q3 更新为已处理·未送达。Q1／Q2 保持待处理。
5. 看 Q1 的 F7／F8 捕获预览，并核对 Q2／Q3 的记忆图：图中无 Hub、字幕或任务标记。正常画面再次显示 Hub。
6. F5 重开，三行从当前新局重读为待处理；禁用／重新启用原 Q1 组件后，旧订阅与 UI 不残留。

## 验证边界

经用户授权，已在 Unity 6000.3.23f1 导入源码并完成编译；Editor 当前 compilationFailed=false、compiling=false，当前控制台错误／警告均为 0。新类型与序列化字段已加载，场景缺失脚本数为 0。未运行 Play、自动化测试或 Player 构建。实际尺寸、语言字体、截图和状态转换仍需 Editor 手动验收；数字键行为来自信件检查 change，Q2／Q3 来自自由投递 change。新增源码及其 .meta 已处于 pending add；本 implementation.md 尚未纳入 Perforce，需用户审核后添加和提交。
