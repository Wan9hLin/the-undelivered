## 1. 核对当前接入与占位素材

- [x] 1.1 重新读取 `CompactDistrict_dev`、Hub 与 Q1 当前绑定和生命周期，识别其他变更的本地修改；以交付记录明确 Hub 生成入口、销毁路径、会话刷新与场景引用为验收，保留非本 change 改动。
- [x] 1.2 核对 PostOffice L1／L2／L3 信封正面和导入类型，选择三张卡片的纹理、裁取区域与比例；以记录实际资源路径、方向及 UV 裁取且无需改动共享素材为验收，必要时复用同一合适正面。

## 2. 制作场景 Canvas Hub

- [x] 2.1 在目标场景的持久 UI 层级制作 `DistrictDeliveryHubCanvas` 和 HubContent，设置 Overlay、排序 25、1280×720 缩放和左上角锚点；以层级已保存、尺寸非零、Hub 不在临时 runtimeRoot 下且能在 Edit 模式预览为验收。
- [x] 2.2 制作固定 Q1／Q2／Q3 卡片，加入 RawImage 信封占位、独立名称／状态／键提示 TMP，设置卡片间距、文字换行与非交互射线配置；以三组 QID 映射明确、贴图只显示适当正面、关键文字可预览且无新点击入口为验收。

## 3. 替换运行时生成与绑定

- [x] 3.1 改造 `DistrictDeliveryHub` 为序列化引用的呈现组件，沿用现有本地化 key 和逐 QID 状态，移除 Hub 的 Canvas／行／文字生成；以初始化即时刷新、缺引用有明确诊断且不生成备用界面、不写任务状态为静态核对验收。
- [x] 3.2 在 `Q1DeliveryController` 绑定场景 Hub，移除动态 AddComponent 入口并保存场景引用；以只存在一份 Hub、Q1 临时对象清理不销毁场景 UI、其他查看控件与字幕等生成路径保留为差异核对验收。
- [x] 3.3 完成检查／视频的内容显隐、状态／语言事件订阅、重开及禁用／重新启用的刷新；以组件根保持恢复能力、重复绑定不重复订阅、显隐不会持有输入租约、布局不被运行时重写为静态核对验收。

## 4. 审阅与交付

- [x] 4.1 审阅所有改动，交付第 6 节文件清单的实际路径、Inspector 调整说明、占位资源映射与已知限制；以仅包含 Hub 及必要 Q1 接入、其他变更保留、所有未验证项明确记录为验收。
- [x] 4.2 提供第 7 节 Unity Editor 手动步骤和可观察标准；以覆盖制作保存、任务状态、检查显隐、截图、语言／画幅与生命周期为交付验收，代理不主动运行 Unity 编译、自动化测试或 Player 构建。

## 5. 用户手动验收

- [x] 5.1 Kx 在 Edit 模式和第 7 节目标画幅中检查信封、文字、布局与保存结果；以记录实际视觉结果、三张卡片可辨认且无截断／覆盖为验收，未确认时保持未完成。
- [x] 5.2 Kx 按第 7 节验证状态、数字键检查、视频／截图、重开和禁用恢复，并确认其他 UI 行为保留；以记录实际执行结果及前置缺失为验收，未运行的步骤明确未验证且不以静态检查勾选完成。

## 6. 供用户审核的实际文件清单

| 路径 | 本次改动 |
| --- | --- |
| `Assets/Scenes/CompactDistrict_dev.unity` | 单个持久 Hub Canvas、三个信封卡片、外观布局和引用 |
| `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs` | 绑定预制场景 UI，状态／语言刷新、显隐与生命周期 |
| `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs` | 场景 Hub 引用和接入，移除动态 Hub 创建 |
| `openspec/changes/refine-district-delivery-hub-canvas/tasks.md` | 实施进度、素材／绑定记录、Inspector 调整说明与手动验收 |

占位纹理来自 `Assets/PostalOfficeART/Textures/`，默认不修改原纹理及其 `.meta`。如实际实施需要新增组件文件，交付时列出文件及对应 `.meta`，说明其必要性；不据此扩大 UI 迁移范围。`DistrictDeliveryUI.cs`、检查控制器、门口控制器、PostOffice／TownArt 场景、Package 与构建配置默认无改动。

## 7. Unity Editor 手动步骤与可观察标准

由 Kx 使用 Unity 6000.3.23f1 执行并记录；以下是实施后的手动验证说明，propose 阶段未运行。

| 步骤 | 可观察的验收标准 |
| --- | --- |
| 在 Edit 模式打开 `CompactDistrict_dev`，选中 Hub Canvas，检查三张卡片；调整位置、间距后保存并重开 | 未进入 Play 即可看到占位和布局；三个固定条目仍存在，调整保存成功 |
| 进入场景已有的街区玩法入口 | 一份 Hub 显示 Q1／Q2／Q3 和 `1/2/3`；包装备后是正确会话状态，正常走路／环顾不受 Hub 影响 |
| 分别按 1／2／3 打开并退出查看，也检查信箱等既有物件 | Hub 在检查中隐藏，关闭后立即恢复；打开的是正确信件／便条，原查看控件、锁控制与 Escape 退出行为保留 |
| 完成 Q1 或 Q2，再检查其卡片并用对应数字键查看 | 仅该卡片改为已交付，其他项保留；仍可看存档副本和便条；字幕、交互提示及短暂 QUEST COMPLETE 不被 Hub 遮挡 |
| 优先完成 Q3 拒收，再亲手把信放回包中 | Q3 依次显示「信待收回」「已处理·未送达」，从未显示已交付；手中信、回包交互和原移动限制保留，Q1／Q2 不被误改 |
| 调用已有剧情视频／sequence 入口后返回普通游玩 | 视频期间 Hub 隐藏，结束后按当前状态恢复；若当前场景无可用视频入口，明确记为前置缺失／未验证 |
| 检查 CAP_Q1_MAILBOX／CAP_Q1_DOOR 实际回忆图，有可用 Q2／Q3 绑定时一并检查相应图 | 图中无 Hub、字幕或导航；捕获后正常游玩仍能显示 Hub。不能仅凭 Overlay 设置宣称截图实测已通过 |
| 在部分完成进度下重开，再禁用／重新启用 Q1 控制者或 Hub 行为组件 | 重开后正确读新会话；控制者禁用时隐藏、恢复时读取当前状态；无重复 Hub、永久隐藏或重复回调 |
| 切换中文／英文，在 1280×720、1920×1080、1024×768 Game 视图检查所有状态 | 卡片在屏幕内，最长名称和状态可读；文字不重叠、不只靠颜色辨认，中心视线和底部字幕保留空间 |
| 在临时、可恢复的 Inspector 检查中移除一个必需 Hub 引用，观察日志后恢复引用 | 日志定位缺失引用，Hub 不生成备用 UI、不显示错误结果，已有世界输入没有永久锁定；结束后恢复原引用且不保存破坏状态 |

若 Q2／Q3 角色、门或已有 sequence 尚未配置，本 change 不补建这些前置：可在已有开发会话入口中复核 UI 状态，但必须区分状态呈现检查与真实投递／串场验收。

## 8. 实施记录与 Inspector 调整

- 本次编辑前，目标场景与 Q1 控制器已 open for edit；已按用户授权对 `DistrictDeliveryHub.cs` checkout。Q1 中原有洗衣店动画本地修改保留；与本次编辑前副本比较，本次仅新增 `deliveryHub` 字段并替换动态 Hub 接入。
- 原 Hub 创建入口为 `Q1DeliveryController.BuildRuntime` 中的 `runtimeRoot.AddComponent<DistrictDeliveryHub>().Configure(this)`；Q1 的 OnDisable 会销毁该 runtimeRoot。新 Canvas 位于独立场景根，生命周期与临时玩法对象分开。
- 三张卡片统一复用 `Assets/PostalOfficeART/Textures/L1.PNG` 正面，RawImage UV 为 `(0.090, 0.512, 0.820, 0.457)`，显示尺寸 `78×43.4`；已查看 L2／L3，因原地址／红字注释容易误导而未选用。没有改动原纹理或导入设置。
- 沿用 `Assets/Fonts/NotoSansSC-S1-Dynamic.asset`，名称 18、状态 16、键提示 15；不修改字体资产。Edit 模式保存英文预览文字，运行时仍用当前会话和本地化刷新。
- 位置／整体宽高：调整 `DistrictDeliveryHubCanvas/HubContent` 的 RectTransform；当前距左上各 20、宽 370、高 294。
- 行间距／外边距：调整 HubContent 的 VerticalLayoutGroup；当前 spacing 8、padding 10。卡片高度由 Q1Card／Q2Card／Q3Card 的 LayoutElement 控制，当前 86。
- 信封：在每张卡片的 EnvelopePreview RawImage 中更换 Texture／UV Rect，按裁取比例调整 RectTransform。文字颜色、字号和文本区域在对应 LetterLabel／StatusLabel／KeyHint TMP 上调整。
- 非交互图像和文字的 Raycast Target 关闭；CanvasGroup 不参与交互或挡住射线。运行时仅更新内容 alpha 和文本，不改布局、贴图及制作者字体设置。
- 用户自行在 Editor 刷新脚本后，代理确认新字段已载入；已用 SerializedObject 绑定三个固定 QID 的文字引用、Hub 的 owner／content，以及 Q1 的 deliveryHub，并保存目标场景。代理未触发脚本导入／编译命令。
- 已读取保存后的层级和绑定，确认一个场景 Hub、三个 QID、双向引用及默认预览 alpha=1。另在隔离的 Edit 预览场景渲染并查看了英文卡片外观；这属于编辑态制作检查，不是 PlayMode 自动测试，也不代表 Kx 已完成第 5 节视觉验收。
- 保存场景时还序列化了当前已载入的洗衣店动画参数，属于原有动画改动的场景数据；未改动角色、建筑、门或碰撞器引用。Q1 脚本与本次前副本比较仍只新增 Hub 字段和接入。
- 三种画幅与中文实际表现、真实 Q1／Q2／Q3 投递状态、数字键检查后恢复、视频和回忆截图、重开／重新启用仍待 Kx 按第 7 节确认；未由代理主动启动 Play、自动测试或 Player 构建。
- 已读取当前目标场景：Q2DeliveryController 和 Q3DeliveryController 各为 0。三张 Hub 卡片及对应会话状态呈现已实现，Q2／Q3 的真实投递验收需要其既有玩法接入，不能以本次 Hub 实施作为整段投递完成证据。




