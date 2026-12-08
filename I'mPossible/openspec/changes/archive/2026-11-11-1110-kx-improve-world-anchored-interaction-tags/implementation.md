# 实施与手动验收交接

日期：2026-11-11。入口：Unity 6000.3.23f1，分别打开 `Assets/Scenes/Ch2_Dev.unity`、`Assets/Scenes/Ch3_Dev.unity`，以现有开发入口和任务状态探索。本文记录实现与静态检查，不代表运行验收通过。

## 实际文件范围

| 路径（相对项目根） | 修改及检查依据 |
| --- | --- |
| `Assets/Scripts/CompactDistrict/WorldInteractionTagView.cs` | 世界锚点投影到 Overlay；深度／原始视口检查、安全区域平移、按内容尺寸适配、本地化后重测、独立显示可见性、隐藏与清空绑定；保留原序列化字段与组件身份。 |
| `Assets/Scripts/CompactDistrict/StreetWorldInteractionTags.cs` | 选择／派发移到 LateUpdate，执行顺序 150，晚于镜头反馈 50；保留原最近距离及遮挡查询，增加当前提示与 E 前可见性复核，候选切换时不继承旧按键。 |
| `Assets/Scripts/Chapter3/Chapter3InteractionSelector.cs` | 目标选择统一为 Ch2 的 Collider 最近点距离／遮挡规则，无中心角度限制；保留显式 Collider、各目标最大距离、代次与稳定帧及提示可见性复核。两章 Overlay 实例均脱离 owner 父节点成为同场景根对象，仍由 selector 隐藏／销毁。 |
| `Assets/Scripts/Chapter3/Chapter3InteractionTarget.cs` | 旧 rangeAnchor 字段保留供序列化／setup 兼容，但隐藏且不再参与距离或资格判定。 |
| `Assets/Prefabs/UI_WorldInteractionTag.prefab` | 通过运行中的 Editor API 修改；原根／Canvas／键帽／动作文字身份保留，新增 `TagContent` 与 CanvasGroup，迁移 Overlay 与缩放配置。模板默认 inactive，避免隔离 prefab 场景无屏幕时保存零缩放，Show 绑定锚点后激活。 |
| `Assets/Editor/Chapter3/Chapter3FoundationSetup.cs` | 仅更新配置失败诊断中的 Overlay 说明，继续复用 IsConfigured；没有运行整个场景配置工具。 |
| 本目录 `tasks.md`、`implementation.md` | 任务进度与交接记录；用户手动验收保留未勾选。 |

没有修改 Scene、meta、Package、主规格、剧情或来源设计文档。Ch3 selector 和 setup 原本处于 pending add，本次保留其已有内容，仅局部适配。已跟踪的两个共用脚本及 prefab 经授权 checkout 后修改；没有提交或归档。

## 引用与 Inspector 配置

- 共享 prefab GUID 保留 `7826f43b20f6f844d968f1329857944c`，tag 组件 local file ID 保留 `7522586662017927917`。全文检索资产显示只有 Ch2_Dev 和 Ch3_Dev 的 selector 引用该 prefab；不需要修改两场景引用、目标锚点或摆放。
- Ch2：`StreetWorldInteractionTags.targets[*].promptAnchor` 保留；运行时 owner 继续是 Street selector，`CaptureHiddenRoot` 返回整个 Overlay 实例。
- Ch3：`Chapter3InteractionSelector.tagPrefab` 和各 `Chapter3InteractionTarget.promptAnchor` 保留；蓝屋门、NPC、TimeSign／售票员的前置、Collider 与距离由原模块管理，不在本 change 中重新配置。
- Overlay 根：Scale With Screen Size，参考 1280×720、Match 0.5、sortingOrder 47、localScale 1；内容 `TagContent` 为直接子节点，初始 300×56，键帽与动作文字原组件移入其中。CanvasGroup alpha 0、interactable false、blocksRaycasts false，全部 Graphic.raycastTarget false。
- 新组件默认参数：Minimum Size (300,56)、Screen Offset (0,24) UI 单位、Safe Margin 12 UI 单位。实际内容按动作文字首选尺寸和原边距扩展；不是透视世界尺寸，最终字号和偏移待用户调整。
- 新的内容／可见性／Scaler 引用可显式配置；代码也按 prefab 的固定 `TagContent` 结构及原 CanvasScaler 解析。迁移时 Editor 尚未导入新脚本字段，没有为强制写入引用而发起重新编译；新脚本加载后可通过固定结构正常解析，不要求用户逐场景补引用。
- 已保存场景的 HUD 根为 45，过渡 100、暂停 200；代码生成的准星 46、NPC 对白 50、检查 UI 65。tag 47 低于对白／检查／过渡／暂停；HUD 根上的阅读或便签由原探索占用条件隐藏 tag，不依赖排序。用户仍需按任务 3.6 验证全部前景界面。

## 静态控制路径检查

- 正常：两章均按相机到绑定 Collider 最近点距离选择范围内无遮挡的最近合格目标，不要求准星命中；再投影指定提示锚点，按 UI 单位定位内容。
- 离屏／背后／近裁剪面以内：先拒绝原投影，仅隐藏内容并保留候选供下帧评估，不 clamp 离屏锚点，不改选更远对象。安全区域不足也隐藏，E 再检查当前实际可见性。
- 按键：已有相机／代次／业务条件之外，要求同一已呈现目标仍可见；失效或切换时不把该次 E 改派给新对象。Ch3 保留稳定帧，Ch2 也不会在首次创建或切换提示的同次按键立即派发。
- 无效相机／占用／重开：selector 清除选择，视图清空锚点与相机并隐藏 CanvasGroup。根禁用时 OnDisable 清空绑定；重新启用根不能直接恢复旧内容。
- Q1 截图：`Q1DeliveryController.CaptureHiddenRoots()` 仍包含整个实例根。`MemoryCaptureService` 同步隐藏根，经 URP SingleCameraRequest 写入独立 RenderTexture，Overlay 本身也不属于世界相机渲染；finally 只恢复根原 active 状态。视图根被禁用时清空绑定／alpha，所以恢复根不会强制复活旧 tag，探索 selector 后续再重选。没有修改截图服务或完成条件。

## 验证边界与用户手动验收

本轮仅执行源码／序列化引用／配置核对和 Editor API 资产修改。未发起 Unity 脚本重新编译、EditMode／PlayMode 自动化测试、进入 Play Mode 或 Player 构建；没有宣称新代码编译通过。Editor 在迁移时仍使用旧脚本字段，代码导入后的运行表现未验证。

Prefab 静态完整性检查：原 22 个对象的 local file ID 全部保留，保存后 25 个对象（新增内容 GameObject、RectTransform、CanvasGroup），无悬空的本地 fileID 引用；原 tag 组件 ID 精确保留 `7522586662017927917`。Editor API 回读确认 Overlay 47、模板 inactive、根 scale 1、内容 alpha 0，当前 Ch3 场景未变脏。OpenSpec 任务进度为实施／交付 9 项完成、用户手动验收 8 项待执行；不是 17 项全验收。

`tasks.md` 3.1–3.8 是完整验收清单，均待用户在 Editor 执行并记录结果。重点：

1. 两章有效目标前绕行，确认屏幕内键帽和动作不被模型挡，远近移动时字号稳定。
2. 比较“锚点在模型内部”与“实体墙挡住目标”：前者可读，后者不能交互。
3. 将锚点转到画面外／背后后按 E，确认无提示、无边缘箭头、无动作；转回后恢复。
4. 16:9、4:3、超宽与 EN／ZH 下检查边缘完整性、动作文字与跟随，确认最终尺寸和偏移。
5. 回归两章最近候选、等距绑定顺序、侧视／近看目标、切换候选／超距／失效时按 E，确认无中心角度限制且不串目标。
6. 读信、检查、NPC 对白、Ch3 便签、暂停、视频／过渡期间提示隐藏，恢复／两次重开无重复实例。
7. 两类 Q1 截图保存及预览均无 tag；取消／失败恢复和相机失效／切换按现有可复现入口验证。

手动结果：尚未提供。未接通的剧情阶段、截图失败和相机切换若无法复现，明确留作未验证，不补勾其他 change。

## 2026-11-11 Ch2 准星与 Laundry 提示缺失修正

用户报告 Ch2 中心准星和 Laundry 交互提示同时消失。通过当前 Editor 只读检查，`Ch2_Dev` 的 `Player` 上 DistrictPlayerViewMotion 已启用，Player／Camera／Q1／Q2 引用均存在，explorationContext 未设置，但 SupportsScene 为 false。源码的无独立上下文分支只允许旧场景名 CompactDistrict_dev，导致 DistrictInteractionReticle.EnsureView 不创建准星，StreetWorldInteractionTags 的 CanExplore 也一直失败，尚未执行 Laundry 的距离／遮挡选择。

修正文件：`Assets/Scripts/CompactDistrict/DistrictPlayerViewMotion.cs`。无独立上下文时明确允许 Ch2_Dev 和原 CompactDistrict_dev；Ch3 的显式 IDistrictExplorationContext 验证保持。该文件原已 checkout，本次保留已有修改，仅修正场景名条件。未调整 FOV、交互距离、Collider、任务前置或场景资源。

静态核对：两个 UI 使用的公共资格入口已支持当前 Ch2 场景，Ch3 原分支不变。发现问题时 Editor 为停止状态，本轮未发起项目编译或进入 Play Mode，未将任务 3.1／3.5／3.6 标为验收通过。用户需在 Editor 重新运行 Ch2，完成导览并恢复自由探索后确认中心准星出现；走到已解锁的 Laundry 交互 Collider 三单位内、保持无遮挡及提示锚点在画面内时，确认 E talk／交谈提示及按 E 对话；暂停／读信时继续隐藏，恢复后重显。

## 2026-11-11 提示可见内容相对锚点偏左修正

用户截图显示 Laundry 的 `[E] talk` 整组偏向人物头顶左侧。Prefab 的 TagContent 为中心 pivot、最小宽 300，而 Keycap 排在容器最左侧，ActionLabel 在其后左对齐；短动作文字只占容器左侧，透明容器中心虽对准锚点，可见图文中心却偏左。这是 UI 内部排版问题，不应通过移动世界锚点或增加水平屏幕偏移补偿。

修正 `WorldInteractionTagView.cs`：首次布局从原 prefab 的实际子矩形位置测量键帽与文字间距；按当前动作／语言的首选文字宽度计算整个可见行宽，将键帽与动作行共同居中放入 TagContent。保留最小安全矩形、原字体／键帽尺寸、原图文间距、垂直位置和屏幕偏移；语言／动作切换后重测文字，避免固定偏移只对 talk 有效。Ch2／Ch3 复用同一修正，无 Scene／Prefab 文件变更。

静态核对：键帽左边界为 -rowWidth/2，动作行右边界为 +rowWidth/2，可见行的布局中心与提示框中心一致；原始间距仅测量一次，不因本地化反复增长。截图对应的试玩已结束，Editor 当前无运行时 tag 实例；本轮没有进入 Play Mode 或触发项目编译，仍需用户在头顶锚点处检查 talk／knock／inspect 及中文动作居中。屏幕边缘为避免裁切仍可能平移整组，这是既有安全区域规则。

## 2026-11-11 Ch3 目标检测统一为 Ch2

按用户明确要求，Ch3 不再使用中心角度选取。Chapter3InteractionSelector 直接遍历 chapter.Targets，以相机到绑定 Collider 最近点的距离检查各目标 Max Distance，再按与 Ch2 相同的遮挡规则选择最近者；等距保留绑定顺序。遮挡查询忽略玩家自身和无关 Trigger，实体墙仍阻止后方目标。Shared/Interaction/WorldInteractionQuery 未修改，避免影响其他调用方。

Center Angle Degrees 字段已从 selector 移除。旧 rangeAnchor 隐藏并停止参与距离／资格检查，但保留字段以兼容已有场景和 Chapter3BlueHouseSetup；没有移动锚点、修改各目标最大距离或保存 Scene。提示离屏隐藏、只让已显示的同一目标响应 E、会话代次／稳定帧、暂停／阅读占用和剧情前置均保留。相机 FOV 仍仅决定画面投影，不作为候选角度条件。

Proposal、design、共用 delta spec 和任务 2.2／3.3／3.5 已同步为最终行为。用户手动验收仍未勾选，本轮不主动运行项目编译、Unity 自动化测试或 Player 构建。验收重点：TimeSign／售票员／蓝屋门在原距离内侧视、近看时，只要选中目标的锚点仍在画面内就能出现提示；有多个候选时选择最近者，等距固定，超距／隔墙／未解锁不响应，离屏时无提示且 E 不改派更远目标。

## 2026-11-11 归档补记：用户确认测试完成

用户在本对话明确确认本 change 已测试完毕，可以同步并归档；本次据此更新 tasks.md 中剩余任务。此确认取代上文历史交接时的“待用户验收／尚未提供结果”状态。未收到逐项截图、性能数据或详细测试日志，不补造测试记录。本次仅做 OpenSpec 文档同步、任务记录与 Perforce 归档跟踪，未重新执行 Unity 编译、自动化测试或 Player 构建。

本次归档未新增玩法范围或更改 proposal 决策；既有实施偏差与来源文档冲突仍保留在原 proposal／实施记录中。其他 change 的便签、最终选择、双结局与跨章联合验收不由本次确认代为完成。
