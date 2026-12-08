# 街区信件检查实施与手动验收

## 内容映射

| QID／数字键 | 信件正反 key | 便条 key／来源 | 交付后的实体含义 |
| --- | --- | --- | --- |
| Q1／1 | district.letter.1.front／back | OST_Q1_MEMO，复用现有 Q1 内容；S06 memo1 | 只读存档副本，原信仍已交出 |
| Q2／2 | district.letter.2.front／back | OST_Q2_MEMO：晚上六点后去。独居。 | 只读存档副本，原信仍已交出 |
| Q3／3 | district.letter.3.front／back | OST_Q3_MEMO ＋ OST_Q3_MEMO_b：Marin——八年前的信。别勉强她。 | 拒收后保留包中未盖章原信 |

便条来源为主设计 S06，信封身份／HOLD／年龄来源为主设计 Q1–Q3。未提供的正文与手写图像有明确占位；未创作新的信件正文或剧情台词。EN 为默认，ZH 使用现有 LocalizationManager；切换语言刷新当前可读面。

## 实际接线与改动

- CompactDistrict_dev 场景已有 TestPlayer 的 Q1DeliveryController，在 BuildRuntime 中创建 District Letter Inspection。沿用原场景引用，不需要手工重新挂载检查组件。
- 新建 DistrictDeliverySession.cs：QID 和原信／副本查询直接读取既有会话；SharedStateStore.cs 新声明自由投递所需收尾标志。
- 新建 DistrictDeliveryInspectionController.cs 和 DistrictDeliveryUI.cs：复用 ObjectInspectionPresenter、InspectionInputAdapter，添加一个交互 Canvas、GraphicRaycaster，并仅在场景缺少 EventSystem 时添加 InputSystemUIInputModule。
- 修改 Q1DeliveryController.cs 和 CompactDistrictTestPlayer.cs：接入 PlayerControlGate 所有者，保持原 Q1 检查生命周期；允许分别锁移动、环顾和交互。
- en.json／zh.json 仅追加映射和检查界面文本。新增 C# 对应 .meta 由 Unity 导入生成；交付清单以实际文件为准。
- 没有新增 Prefab、Scene 或正式信件图像；检查代理和 UI 在运行时生成。关闭、切号、禁用、F5 重开均取消代理并释放自己的控制占用。

## Unity Editor 手动步骤

1. 打开 CompactDistrict_dev。保持 Q1 standaloneDevelopment 开启，进入 Play 后先关掉原入口便条。按 1、2、3，分别核对上表身份、便条和信封内容；重复同一个数字应保持当前画面。
2. 鼠标点击“信件”“背面”“Emilia 的便条”，再切回信件；Q3 便条须同时包含小字“别勉强她”。在检查中切换数字，只保留一个正确 QID 和一个检查代理。
3. 查看时按 WASD、移动鼠标并按 E。玩家位置／视角应保持进入时的状态，世界目标不能被操作。按 Esc 或关闭按钮后立即恢复正常环顾和步行，关闭帧不能再触发世界操作。
4. 切换 EN／ZH，当前内容立即刷新而不关闭检查。用 F5 在检查中重开；旧代理消失，新局无永久输入锁。
5. 完成 Q1 后按 1，应显示“存档副本”，Q1 标志与实体持有不改变。完成 Q2 交信后按 2 的规则相同；后两项需要自由投递 change 的实际任务接线。
6. Q1 原检查／门口对白、Q2 对白、视频期间按数字，不应抢占输入。Q3 拒收后未回包阶段不能打开普通数字键检查；回包后按 3 应读包中原信，不能变成已送达。
7. 禁用 TestPlayer 上 Q1 组件，检查与其 UI 应随所属 runtime 被清理；重新启用后从当前会话读取，不能重交已交出的信。

## 验证边界

经用户授权，已在 Unity 6000.3.23f1 导入源码并完成编译；Editor 当前 compilationFailed=false、compiling=false，当前控制台错误／警告均为 0。新类型与序列化字段已加载，场景缺失脚本数为 0。未运行 Play、自动化测试或 Player 构建。正式手写素材、KO、H4 连续主线及实际画面／输入表现需在 Editor 手动验收。只读 Perforce 查询确认新增源码及其 .meta 已处于 pending add；本 implementation.md 尚未纳入 Perforce，需用户审核后添加和提交。
