## Context

动机及文档依据见 proposal.md。当前 Unity 为 6000.3.23f1，已有 uGUI、TMP 和 Overlay 用法；`DistrictDeliveryUI` 使用 1280×720、Scale With Screen Size、宽高匹配 0.5。

`WorldInteractionTagView` 的 `IsConfigured` 强制 WorldSpace，`FollowAnchor()` 直接设置世界坐标和 billboard 旋转。两章 selector 都实例化同一 prefab；Ch2 在 Update 选取、LateUpdate 跟随，Ch3 在 LateUpdate 选取并显示。Ch2 的 `CaptureHiddenRoot` 返回该实例根对象，Q1 截图沿用这个入口。现有 tag prefab 为 300×56、世界缩放 0.003，不能直接沿用其世界缩放作为屏幕 UI 尺度。

Ch2／Ch3 最终均采用相机到绑定 Collider 最近点的距离和遮挡查询；按用户后续要求，Ch3 移除原中心角容差并停止使用 rangeAnchor 判定距离。锚点投影显示与这些业务判定分开，各章任务资格继续由原业务模块负责。

## Goals / Non-Goals

**Goals:**
- 用一个现有 prefab 和组件适配两章，保持序列化引用、动作键、目标绑定与截图接口可用。
- 将“已选候选”“提示是否可见”“此帧是否允许派发”表达清楚，避免改用 Overlay 后隔墙提示或无提示触发。
- 在相机完成更新后计算最终位置，同时在 E 派发前复核当时的投影与资格。

**Non-Goals:**
- 不调整 Collider、已配置的最大交互距离、任务前置、剧情、对白推进或分支；两章目标选择规则统一为最近合格目标。
- 不引入边缘箭头、引导线、目标高亮、动态避障布局、相机强制朝向或新 UI 框架。
- 本 change 不实现尚待完成的 Ch3 最终选择／章节交接，也不改写其他 change 的任务进度。

## Decisions

### 1. 原 prefab 内分离 Overlay 根与可定位内容

保留 `WorldInteractionTagView` 组件、脚本 GUID、prefab 路径／GUID 和两章 `tagPrefab` 引用。将根 Canvas 改为 Screen Space Overlay，新增／配置 CanvasScaler；键帽与动作的现有布局放在一个内容 RectTransform 下。显示尺寸使用 UI 单位，移除 0.003 世界缩放影响。维持现有视觉样式，不顺带重做美术。UI 内容大小先按既有 300×56 比例设定，最终在 Editor 调整；字号、间距、偏移和安全边距均可配置。

CanvasScaler 沿用项目 1280×720 与 0.5 匹配，参考分辨率下默认屏幕偏移建议为 (0, 24) UI 单位、安全内边距 12 UI 单位。它们属于首版可调默认值，不是既有产品硬性尺寸。根 Canvas sortingOrder 建议 47（现有准星 46、对白 50、过渡 100、暂停 200），实施时核对两章保存资产的实际层级后确保低于阅读／对白／便签及全屏 UI。所有图文关闭 raycastTarget，Canvas 不新增交互 Raycaster／EventSystem。

替代方案：仅移动世界锚点无法覆盖所有角度；始终通过深度测试的材质需要同时维护背景和文字且保留距离缩放问题；固定 HUD 位置削弱空间联系。Overlay 投影可复用项目现有界面体系。

### 2. 投影、边界与跟随

用 selector 显式传入的游戏相机投影锚点，不使用 `Camera.main` 猜测。检查相机活跃、锚点有效、投影深度超过近裁剪面，且锚点位于相机 pixelRect 对应视口内。先判断原始投影是否在视口内，再做内容矩形安全平移；离屏锚点不得因 clamp 被拉回画面。

将投影屏幕点通过 `RectTransformUtility.ScreenPointToLocalPointInRectangle` 转为 Overlay 根局部坐标（UI 相机参数为 null），再加 UI 单位的配置偏移；不可直接把像素值当作 anchoredPosition，也不再设置 billboard 旋转。根据屏幕 safeArea 与相机 pixelRect 交集，扣除安全边距，并依据内容实际布局尺寸／pivot 平移整个 tag。空间不足、文字无法完整容纳或输入引用失效时隐藏。语言变化后重新计算文字和内容尺寸，保留同一套键帽／动作布局。

视觉隐藏只隐藏内容，不销毁实例或丢弃用于下一次投影的绑定；明确的 `Hide`／`ClearSelection` 才清空绑定。每帧由 selector 刷新且在最终相机姿态下跟随；必要时调整执行顺序，确保 Ch2／Ch3 均无相机运动一帧滞后。首次显示及 E 判定也调用同一投影可见性计算，不读取上一帧缓存作为唯一依据。

### 3. 先选业务候选，再判断 tag 能否呈现

Ch2 保留 `TryCandidate`／`Unobstructed`；Ch3 的 `TrySelect` 改为遍历 chapter.Targets，按相机到各自显式 Collider 最近点的距离筛选 Max Distance 内候选，再按与 Ch2 相同的 Unobstructed 规则检查遮挡。相同距离保持数组绑定顺序；射线按距离处理命中，忽略玩家自身与无关 Trigger，先遇到其他实体就拒绝候选。极近距离沿用 Ch2 的容差路径，不要求中心射线命中。

删除 Ch3 selector 的 `centerAngleDegrees` 字段和对中心查询的调用。`rangeAnchor` 字段保留以兼容既有场景／setup，但隐藏 Inspector、不再参与距离或绑定资格判定。保留各目标 `maxDistance`；相机 FOV、promptAnchor 和旧 rangeAnchor 不影响候选排序。共用 WorldInteractionQuery 仍服务其他调用方，本次不修改它。

选取后由视图提供可见性结果；候选离屏时内容隐藏，不能为显示另一个对象而重新筛选。下一帧两章均按最近合格目标规则评估。

两章 E 派发增加当前投影可见性复核，并保留原相机／会话代次、候选稳定和目标资格的防串输入规则。投影或资格失效即丢弃该次 E，不把一次输入交给新目标。视图不获取任务状态、不处理按键，也不自行用锚点射线决定能否交互。模型遮住 tag 不影响显示，实体墙挡住真实目标则继续阻止业务候选成立。

### 4. 保持原生命周期与截图隐藏根

每个 selector 至多拥有一个 tag 实例，随禁用、销毁、重开、相机变化和输入占用清理；恢复时重新选择，禁止缓存旧任务资格。保留 `CaptureHiddenRoot` 为整个 tag 实例根对象，即使内容移入子节点，Q1 隐藏根仍覆盖全部 Overlay 图文。

实施前检查截图服务的实际捕获路线：若仅捕获世界相机 RenderTexture，Overlay 可能天然不被摄入，但仍保留显式根隐藏，避免后续屏幕捕获路线改变而泄漏。截图结束不能直接强制打开旧内容，恢复显示仍由当前探索状态与候选决定。读信、NPC 对白、自言自语／便签、暂停和视频期间由原控制资格及时隐藏，排序只作为层级保障。

### 5. 迁移校验与场景范围

将 `IsConfigured` 及诊断改为检查新的 Overlay Canvas、内容、文本和缩放配置；检查 `Chapter3FoundationSetup` 的 prefab 校验／提示文案。字段重命名时保留序列化迁移，优先保留现有字段以减少场景变动。不得运行会重建整个 Ch3 的 setup 来完成这项局部优化。

检查 Ch2_Dev／Ch3_Dev 的引用及 Prefab overrides；只按需保存 UI 配置，不移动房屋、NPC、Player、锚点或 Collider 来掩盖遮挡。其余引用该共享 prefab 的场景通过引用清单做兼容检查，不扩大到重做办公室提示。

## Risks / Trade-offs

- [Overlay 可能让隔墙目标显得可交互] → 保留真实 Collider 查询，视觉锚点不参与 LOS，分别验收模型遮 tag 与墙遮目标。
- [两章最近候选锚点离屏时没有提示，即使另一候选在屏幕内] → 明确保留距离排序，转向或走近后重算；无 tag 时丢弃 E，不暗中改变业务目标。
- [字体／画幅变化导致边缘裁字] → 使用实际布局矩形、安全区域及 CanvasScaler 坐标换算；在 EN／ZH、16:9、4:3 和超宽下手动验收。
- [更换 Canvas 模式后配置检查或序列化绑定失效] → prefab、组件和引用一起迁移，静态核对所有引用者，Editor 检查两章独立启动。
- [运行时外层缩放影响 Overlay 或 LateUpdate 顺序导致漂移] → 根与内容缩放显式为 UI 尺度，并核对相机运动更新顺序；不要引入屏幕平滑追随造成额外延迟。
- [共享场景正被其他 change 修改] → apply 前刷新文件及 checkout 状态，以实际保存资产为基线，保留其他工作；不覆写其他任务／剧情配置。

## Migration Plan

1. 盘点两章 prefab 引用、UI 层级、截图捕获路线与现有文件状态。
2. 同步迁移共用视图与 prefab，保留其身份；接入两章可见性结果和 E 复核，并适配配置诊断。
3. 仅按需更新场景绑定，记录实际改动与 Inspector 参数。
4. 向用户交付 tasks.md 中的 Editor 手动验收；不主动运行 Unity 编译、自动化测试或 Player 构建。
5. 若需回退，成套恢复该 change 的视图、prefab、selector 与必要场景配置，避免只回退 Canvas 或只回退校验；保留其他 change 的修改。主规格由未来 archive 同步，此阶段不直接改主规格。

## Open Questions

- 默认偏移与最终 UI 字号由用户在现有场景视角下确认；仅调整已提供参数，不改变投影、可见性或输入合同。
