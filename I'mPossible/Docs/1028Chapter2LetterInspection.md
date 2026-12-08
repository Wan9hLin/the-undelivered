# 1028 Ch2 已盖章信封查看交接

Change：`1028-refactor-ch2-letter-inspection`。2026-10-28：首次源码及场景接线完成后，用户授权导入／编译成功；随后改为直接使用场景信件和现有材质、关闭时隐藏。此次调整修改源码与文档，并沿用该 change 的既有授权完成导入／编译及引用核对；未进入 Play Mode、执行自动化测试或构建。

## 实施基线与文件范围

- 玩家 1／Q1：Henry／Clara 电影院；玩家 2／Q2：Madeleine／Theo 玫瑰石，实现身份为 Q1／RoseBadge。
- 旧查看器由 Q1 的 BuildRuntime 创建，并由 ResetPresentation 关闭；迁移为场景独立组件，Q1 仅保留必要序列化 Close 引用。
- 剧情忙碌以 Q1 只读 IsStoryBusy、玩家 InputSuppressed、PlayerControlGate 及街区导览／暂停占用判断。玫瑰石通过现有共用 gate 互斥，Q2 不加入读信代码。
- 目标文件：S1OpeningController、Q1DeliveryController、CompactDistrictDemoController、DistrictDeliveryHub、EN／ZH 语言表、CompactDistrict_dev 场景；新增共用 EnvelopeInspectionMotion 与独立 DistrictStampedLetterInspectionController。旧查看脚本保留文件但不再实例化。
- Hub 原来识别 ObjectInspectionPresenter 来隐藏，需补识别新的实体信封查看器，以保留检查期间隐藏合同。
- 已检查目标文件均已 checkout。S1OpeningController 和 EN／ZH 当前本地版本落后 depot；只在保留本地内容的基础上修改，不自动 sync／resolve 或提交。

## 资源与验收状态

用户已在 CompactDistrict_dev 的 LetterInspectionController 下放置 Q1Letter／Q2Letter，并拖入旧 Prefab 字段。现在改用 Scene Letter 场景引用，保留现有材质，不再需要 Stamped Texture。旧引用通过 FormerlySerializedAs("prefab") 迁移；场景保存重开及视觉验收保持未完成。查询时场景已有用户未保存修改，本轮未保存或覆盖它们。

## 场景挂载与 Inspector 赋值

场景：`Assets/Scenes/CompactDistrict_dev.unity`。根对象现名：`LetterInspectionController`（初始挂载名 StampedLetterInspection_1028）。组件：`DistrictStampedLetterInspectionController`。

| 字段 | 当前值／由用户填写 |
| --- | --- |
| Player | 已绑定场景 Player |
| View | 已绑定 FirstPersonCamera；near clip 为 0.05、FOV 70，均未改动 |
| Story Owner | 已绑定 Q1Controller，只查询忙碌状态；Q1 的 deliveryInspection 引用反向绑定此组件用于清理 |
| Letters / Element 0 / Task | Q1，玩家按 1 查看 Henry／Clara 信 |
| Letters / Element 1 / Task | RoseBadge（保留的内部值为 4），玩家按 2 查看 Madeleine／Theo 信 |
| Scene Letter / Q1 | LetterInspectionController/Q1Letter，沿用旧字段中的场景引用 |
| Scene Letter / RoseBadge | LetterInspectionController/Q2Letter，沿用旧字段中的场景引用 |
| 材质 | 直接使用上述场景模型的现有材质，没有独立 texture 字段 |
| Distance | 初值 0.36；可根据实际资源调整展示距离 |
| Rotation Offset | 初值 (0,0,0)，只校正模型本地姿态，不改变屏幕竖向翻面轴 |

修改前的 Edit-mode 查询已确认：两个旧 Prefab 字段分别绑定 Q1Letter／Q2Letter，同属本场景，均含 MeshFilter／MeshRenderer，局部旋转约 (270.02,0,0)，世界缩放 (100,100,100)。不更改它们的材质、模型尺寸或轴向；开启时保留世界尺寸，以原本地旋转加 Rotation Offset 校正模型。原 prefab-only 校验因此产生的警告已由场景对象校验取代。

## 已实施行为与源码范围

- `EnvelopeInspectionMotion` 统一地址面姿态、局部 Renderer 命中、420 px 翻转映射、210 px 松手门槛、240°/秒转速与 0.36 秒吸附缓动。S1 仍拥有教程、声音、阅读记录与桌面动画。
- 新 controller 独立持有显示／拖动／吸附／关闭状态与输入租约；直接将对应原场景对象放入临时空旋转支架，不克隆信件、不写材质或属性块。运行开始及收起时隐藏两信；关闭／切换／禁用／重开时恢复原父级、兄弟顺序、本地变换及临时停用的 Collider／Rigidbody／Behaviour，再隐藏原信并销毁空支架。模型不被销毁，也不写任务已读、线索或完成状态。
- Q1 只替换查看器字段类型并删除旧运行时创建／配置的四行，保留 Close 调用。Q2 源码未作修改。
- Hub 增补识别新查看器，读信期间隐藏。街区两种模式以 Tab 暂停／继续，Esc 关闭当前稳定读信；原完成计时、两个菜单按钮与加载路径保留。
- Demo OnDisable 增加 Edit 模式守卫，避免脚本导入／域重载在未运行时清理并改写 Hub 可见性。保存场景时保留原布局、Demo 与退役卡片状态。
- EN／ZH 的 `demo.pause.resume` 改为 TAB，`demo.inspect.close` 改为 Click/Esc 收起、Tab 暂停；保存的菜单标签也更新为 TAB。

### 新增文件与最终跟踪状态

- `Assets/Scripts/Shared/Interaction/EnvelopeInspectionMotion.cs` 及 Unity 生成的 `.meta`：最终 fstat 已为 add。
- `Assets/Scripts/CompactDistrict/DistrictStampedLetterInspectionController.cs` 及 Unity 生成的 `.meta`：最终 fstat 已为 add。
- `Docs/1028Chapter2LetterInspection.md`：当前未纳入 depot，提交交接文档时需 Mark for Add。

### 修改的已有文件

- `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`
- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`
- `Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs`
- `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs`
- `Assets/Resources/Localization/en.json`
- `Assets/Resources/Localization/zh.json`
- `Assets/Scenes/CompactDistrict_dev.unity`
- 本 change 的 `tasks.md`

原有 checkout 与本地修改已保留；本轮没有通过命令行自动 checkout、add、reconcile、sync、resolve 或提交。最终查询显示两份新脚本及 `.meta` 已处于 add 状态，不把它们误报为未跟踪；交接文档仍未跟踪。S1 和 EN／ZH 的 have/head 差异仍需用户在后续提交时处理。

## 已执行核对

| 项目 | 实际结果与边界 |
| --- | --- |
| 导入／脚本编译 | 此次场景对象调整也经已授权的 AssetDatabase.Refresh 导入；新 sceneLetter 字段已加载，EditorUtility.scriptCompilationFailed=false，最终状态 compiling=false、playMode=stopped |
| 场景引用迁移 | Q1→Q1Letter、RoseBadge→Q2Letter，父级仍为 LetterInspectionController；两项 BindingIssue 均为 null。编辑时 activeSelf=true 保留，运行时才执行隐藏；场景原有 dirty=true 未保存 |
| 场景作者状态 | 通过 Unity Editor API 创建组件、绑定、保存；读文件核对新组件、Task 1／4、Q1 引用和 TAB 标签，原 Demo／隐藏卡片／布局与基线一致 |
| 代码差异 | Q1 仅更换字段并移除旧创建；暂停入口改为 tabKey，S1 仅抽出纯几何／运动计算；已核对新 viewer 不写交付／已读状态或创建替代纸片 |
| 文本 | EN／ZH JSON 可解析，暂停与检查关闭文本已定位更新 |
| OpenSpec | 本次调整 strict 校验通过；保存／视觉资源任务和全部 Play 手验任务未勾选 |

以上是源码／场景作者核对，不代表已验证两信的运行画面、鼠标手感、NPC 演出互斥或暂停恢复。

## 用户 Unity Editor 手动验收

1. 脚本已导入且两项 Scene Letter 已保留 Q1Letter／Q2Letter，Task 仍为 Q1／RoseBadge。保存现有场景修改并重开确认引用保留；不把 Q2 Task 改为旧枚举 Q2。
2. 分别在 Q1-only 与完整模式进入街区自由操作，按 1／2 直接展示对应已盖章信，确认材质便条、无旧按钮、无额外正文纸片；3／4 不切出其他任务。
3. 在两面分别左右长拖、短拖、快速拖后松手：方向与 Ch1 一致、转速受限、吸附正确。信上按下而在信外松开不能关闭；稳定展示时信外点击／Esc 应收起并恢复 WASD／环顾。开始运行及关闭时两信隐藏，切换只显示目标信；关闭后原层级／本地变换恢复，实例不变、未销毁、材质不变。
4. 在展示、拖动、吸附和其他特写中 Tab 暂停／继续；暂停中数字键、Esc 和空白点击不影响底层，继续无误关或跳角。菜单两个按钮保留并可操作。
5. Henry／Madeleine 演出中尝试数字键，确认不抢输入；完成后能看副本，信和徽章归属／任务状态不变。现有便条补特写与投递仍按各自业务规则。
6. 查看／暂停时重开、禁用、跳邮局，确认模型和输入租约清理、时间／光标恢复。回归 Ch1 五封的拿起、翻面、放回、盖章入篮与 Restart。

当前实现任务完成 10/17；余项为资源挂载 4.1 和用户手动验收 5.1–5.6。待实际赋值、运行并核对后再更新，不自动标记完成或归档。
