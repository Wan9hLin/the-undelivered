## 1. 开工前确认

- [x] 1.1 用只读查询确认以下状态：
  - `Assets/Scenes/PostOffice.unity` 在本工作区为 open for edit，内容与 depot 一致，或者改动已向用户说明。
  - Codex 没有进行中的场景批次。
  - 四个新增文件的路径都还不存在。

  状态不明时停止，列出需要用户处理的路径。代理不执行 checkout、add 或提交。

## 2. 运行时组件

- [x] 2.1 新建 `Assets/Scripts/PostOffice/H3/PostOfficePhoneReadingVignette.cs`（命名空间 `ImPossible.PostOffice.H3`，继承 `MaskableGraphic`）。
  - `OnPopulateMesh` 生成逐顶点 alpha 的网格。
  - `centreAlpha`、`edgeAlpha`、半径和网格密度可调。
  - 默认不接收射线，不使用贴图。

  静态核对：Edit 模式下可以预览，每帧不分配内存。
- [x] 2.2 新建 `Assets/Scripts/PostOffice/H3/PostOfficePhoneReadingView.cs`（继承 `UIBehaviour`，不加 `ExecuteAlways`）。
  - 按 design 第 1 节计算右侧位置，实现窄屏收窄、下方居中回退和 `placement` 切换。
  - `OnEnable` 把 alpha 置 0，`Update` 用缩放时间淡入，`OnDisable` 复位，尺寸变化时重新计算位置。

  静态核对：
  - 只写卡片 CanvasGroup 和暗角的 alpha，不写 Overlay 根的 alpha，不改 active 状态，不引用手机脚本。
  - 引用缺失时安全跳过。

## 3. Editor 样式工具

- [x] 3.1 新建 `Assets/Editor/PostOffice/H3PhoneReadingStyleSetup.cs`，菜单为 `ImPossible/PostOffice/H3/Apply phone reading style (S02+S04)`。
  - 实现 design 第 7 节的运行前提。
  - 通过两个手机组件和 `PostOfficeS02Controller.messagePanel` 的引用定位两棵 UI 树。
  - 对两棵树写入 design 参数表中的同一组常量。

  静态核对：
  - 不改名、不替换已有对象，也不改父子关系。
  - 除关闭字形外不写文本内容，不写字体资源或材质资源，不改 active 状态。
  - 新子物体使用 `SetParent(parent, false)`。
  - 重复运行不产生新改动。
  - 预览未关闭（Presentation 或任一 Overlay 激活）时拒绝执行，没有改动时不保存场景。
- [x] 3.2 由用户在 Unity 6000.3.23f1 Editor 中等脚本编译完成，执行一次菜单并保存场景，然后再执行一次。观察：
  - Console 没有错误。
  - 两份 UI 中没有重复的 `Close-up Vignette` 或 `Slip Frame`。
  - Presentation 和两个 Overlay 仍为未激活。
  - 两个手机组件和 `PostOfficeS02Controller` 的引用字段仍指向原对象。
  - 第二次执行后场景没有未保存的改动。

## 4. 文档

- [x] 4.1 新建 `Docs/H3PhoneReadingStyle.md`，写明：
  - 样式参数。
  - 放置常数的来源：0.48 m、缩放 1.4251264、FOV 60、截图测量。
  - 菜单用法，以及在 Edit 模式预览时临时激活、保存前恢复的方法。
  - 新场景的重建顺序：S02 setup → S04 setup → 样式菜单。
  - 可调字段和下方居中备选。

  不修改现有的 `Docs/H3S02PhoneMessage.md` 和 `Docs/H3S04PhoneMessage.md`。

## 5. Unity Editor 手动验收（由用户执行）

- [x] 5.1 S02：分别走自然留下和坐姿约 15 秒自动留下两条路线，约第 5 秒出现通知后点击手机。观察：
  - 手机约 0.3 秒拿起后，暗角和卡片在手机右侧淡入。
  - 手机机身和屏幕不被遮挡，卡片顶边与屏幕顶边齐平，正文为一行。
  - 约 15 秒仍进入 V04，没有残留。
- [x] 5.2 S04：分别走自然周五和 Editor S04 起点两条路线，30 秒后点击手机。观察：
  - 外观与 S02 相同，正文为多行，卡片顶边和 `x` 的位置与 S02 一致。
  - 一直阅读到约 38 秒时，卡片和暗角随出口遮罩一起收起，V05 之前没有残留。
- [x] 5.3 点击规则：打开后按住鼠标再松开，悬停并按下 `x`，再分别点击卡内、卡外空白处和卡外的手机本体。观察：
  - 没有半透明灰色闪烁。
  - `x` 和卡外点击各只关闭一次，手机约 0.25 秒放回。
  - 卡内点击和打开时的同一次按压都不会关闭卡片，关闭后不能再次打开。
- [x] 5.4 分辨率：在 Game 视图的 1920×1080、1280×720、1920×1200、2560×1080、1600×1200 下各截一张阅读中的画面，中英文各一次（切换方法见 5.5）。观察：
  - 卡片完整位于画面内，不压住手机屏幕，也不与手机重叠。
  - 1280×720 下中英文笔画清楚。
  - 1920×1080 下 S04 中文首句没有被拆开。
- [x] 5.5 状态切换：淡入期间暂停后再恢复；阅读中切换 EN／ZH；阅读中执行 Restart，或进入 Follow／V04／V05。
  - 暂停：PostOffice 没有游戏内暂停，Editor 暂停键会停住所有 Update，只能确认卡片不关闭。要实测缩放时间，在通知出现后、点击手机前把 Project Settings > Time > Time Scale 改为 0.05（拿起约 6 秒，淡入约 5 秒），淡入中途改为 0，再改回 1。退出 Play 后确认 Time Scale 仍为 1；如果 Unity 因此打开了 `ProjectSettings/TimeManager.asset`，提交前 revert 它。
  - 换语言：PostOffice 场景里没有切换入口。Play 中给任一激活物体 Add Component > `CompactDistrictLanguageHotkeys`，按 T 在 EN／ZH 间切换；退出 Play 后组件随之消失，不改场景。

  观察：
  - 暂停时淡入停在半透明，卡片不关闭。
  - 换语言只刷新正文和卡片高度，顶边和 `x` 不动。
  - 所有路径都没有残留的卡片、暗角或控制锁。
- [x] 5.6 氛围审阅与方案决定：
  - 并排查看 S02 傍晚 5:47 和周五白天的截图，对照 04a 中 S02 与 S04 的“不该做什么”。如果画面显得阴沉，调低暗角的 `edgeAlpha` 后重新执行菜单。
  - 决定保留右侧放置还是切换到下方居中。如果改用下方居中，在 1600×1200 下检查卡片是否压住 S04 错戳提示（S1 `Temporary Status` 行）。
  - 决定关闭字形用 `x` 还是 `X`。

## 6. 交付

- [x] 6.1 列出改动文件供用户审核，并分开记录静态检查和用户实测的结果。
  - 修改：`Assets/Scenes/PostOffice.unity`（已在本工作区打开）。
  - 新增：`PostOfficePhoneReadingView.cs`、`PostOfficePhoneReadingVignette.cs`、`H3PhoneReadingStyleSetup.cs` 及其 `.meta` 已由 Unity 的 Perforce 集成自动 open for add。`Docs/H3PhoneReadingStyle.md` 在 Assets 之外，没有 `.meta`，已按用户授权由代理 `p4 add` 加入默认 changelist。
  - `PostOffice.unity.meta` 已打开但内容未变，提交前可以 revert。
  - 说明以下内容均未改动：运行时脚本、旧 setup 菜单、字体和材质、本地化文件、来信通知。
  - 不运行 Unity 编译、自动化测试或 Player 构建，也不勾选未实际执行的步骤。
  - 静态检查（代理，未运行 Unity）：
    - 三个脚本用离线 Roslyn（C# 9，Unity 6000.3.23f1 程序集）做类型检查，均通过；`openspec validate --strict` 通过。
    - 第一次执行菜单后（2026-10-29 21:56）保存的场景与 depot #25 对比：新增 56 个对象，修改 35 个，没有删除。除 `editorPlayStart` 外，改动都在两个阅读 Overlay 内。
    - 逐项核对 243 个样式值，均与工具常量一致，S02 与 S04 同款。名称、父子关系、正文、字体、材质和引用均未改变，Presentation 和两个 Overlay 仍为未激活。
  - 用户实测（Henry，2026-10-29，Unity 6000.3.23f1）：
    - 5.1–5.5 全部通过。
    - 5.6 保持默认：右侧放置、暗角边缘 alpha 0.45、小写 `x`。
    - 3.2 第一次执行有 Editor.log 记录；第二次执行没有日志记录，按 Henry 的确认勾选。
  - 提交前：场景中的 `editorPlayStart` 已随菜单保存为 S04。这是 Editor 专用的 Play 起点，样式菜单不写此字段；如非有意提交，需切回 FromBeginning。
