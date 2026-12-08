# Ch2 第一人称镜头与互动 UI

Change：`1030-add-ch2-camera-motion-and-reticle`。标准来源为当前 Ch1 实现和用户“都以 ch1 为标准”的确认。

## 当前交付状态

已写入镜头与白点组件、玩家姿态／实际步行采样接口，以及 Q1／Q2 最小表现状态和提示样式接入。已通过 Unity CLI 在 CompactDistrict_dev / Player 各挂载一个组件、完成全部引用并保存场景；玩家参数与镜头幅度已按 Ch1 标准保存。实现及静态接入任务完成，实际视觉和手感仍待用户验收。

用户明确授权一次脚本导入／编译后，执行了 `unity command recompile`，返回 `up_to_date`；新组件类型已加载，`recompile_status` 报告 `failed=false`、`errors=[]`、`compilationFailed=false`。这确认当前类型可用于场景编辑，不代表本轮发生了新的全量编译或运行验收。没有执行 EditMode／PlayMode 测试或 Player 构建。开始场景工作时发现 Editor 在 Play，已退出以准备保存；未自行启动 Play 验收。

## 标准与引用

| 项目 | Ch1 标准 | Ch2 接入 |
| --- | --- | --- |
| 玩家步速 | PostOffice 玩家实例 3.5 | CompactDistrict_dev / Player，已保存为3.5 |
| 鼠标灵敏度／基础 FOV | 0.12／60° | Player／FirstPersonCamera，已核对保存 |
| 镜头位置波形 | PostOfficeWalkMotion：Y=sin(phase)，X=sin(phase/2) | DistrictPlayerViewMotion，不写旋转／FOV |
| 幅度／周期／回稳 | Y=0.014 m，X=0.004 m，1.6 m／0.08 s | 同名 Inspector 字段，按实际水平位移累计 |
| 白点字体／材质 | LiberationSans SDF／LiberationSans SDF Material | TMP_Settings.defaultFontAsset 及默认材质 |
| 白点形状与颜色 | `•`，Color.white | 18参考字号、24×24参考区域、Midline对齐 |
| 缩放 | PostOfficeS02Choice：referenceResolution.y / 720 | 白点 Canvas 1920×1080、match=.5，几何与字号乘1.5 |
| 情境提示 | 23参考字号，浅黄(1,.83,.55,1)，位置(0,-280)，1060×58 | 原Q1／Q2的E文本，只在明确挂载街区白点组件时套用样式 |
| 中文 fallback | TMP Settings：NotoSansSC-S1-Dynamic | 继续使用现有全局fallback，不修改字体资源 |

| 组件／对象 | 引用与职责 |
| --- | --- |
| Player / CompactDistrictTestPlayer | 保持移动／环顾所有权；公开实际位移、步行资格与帧号；在姿态重置前通知反馈清理 |
| Player / DistrictPlayerViewMotion | 绑定Player、FirstPersonCamera、Q1Controller、Q2Controller和DistrictDeliveryHubCanvas；仅写自己拥有的相机局部位置偏移 |
| Player / DistrictInteractionReticle | exploration引用同玩家的DistrictPlayerViewMotion；只创建一套Overlay白点，不获取输入租约或消费按键 |
| Q1Controller | 原IsStoryBusy、开发截图预览共同阻断新反馈；原线索、命中及E文案控制不变 |
| Q2Controller | 仅Story阶段报告IsStoryBusy；脚本MoveScriptedTo／SetViewRotation清理镜头偏移，完成后NPC独自回屋不额外锁玩家 |
| DistrictDeliveryHubCanvas | IsEntryBusy阻断进入街区期间的探索反馈 |
| LetterInspectionController／其他检查 | 通过PlayerControlGate、Cursor所有权和玩家输入抑制阻断；保留鼠标拖动／Esc关闭 |

## 控制与恢复边界

- 可用条件同时检查实际光标锁定、玩家状态、有效相机、Move／Look／Interact允许、无输入消费、无光标拥有者，以及Q1／Q2、导览、暂停和Hub入口状态。
- 步行还必须有有效当帧玩家位移样本且CharacterController着地；顶墙、纯转头、离地和站立不累计相位。小幅外部传送通过根位移与玩家实际Move位移的差异识别，ResetPose有显式通知。
- 正常停步平滑回稳；脚本接管／读信／重开／禁用立即移除自身仍拥有的偏移。外部已改变父级或位置时不恢复旧姿态，恢复后重新采样。
- 白点不根据目标变色或放大。原E提示仍依据现有业务距离、遮挡、绑定及线索条件，白点不做第二套目标检测。
- 白点每帧保护Ch1字体及默认材质，街区FontManager在Play中替换字体后也不会改变白点形状。
- 新白点和现有提示均为Screen Space Overlay，MemoryCaptureService的世界相机重渲染不包含它们；未新增截图ID或完成门槛。
- StreetAudioFeedback保持原资源、路由和实际位移发声规则，新组件不创建音源。

## 变更文件

修改：

- `Assets/Scripts/CompactDistrict/CompactDistrictTestPlayer.cs`
- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`
- `Assets/Scripts/CompactDistrict/Q2DeliveryController.cs`
- `Assets/Scenes/CompactDistrict_dev.unity`：Player挂载两个组件，保存引用／镜头参数，步速4.5→3.5、FOV70°→60°。
- 当前change的`tasks.md`：记录静态完成项，手动验收项不代勾。

新增：

- `Assets/Scripts/CompactDistrict/DistrictPlayerViewMotion.cs`及`.meta`
- `Assets/Scripts/CompactDistrict/DistrictInteractionReticle.cs`及`.meta`
- 本交接文档。

场景已通过Unity Editor API保存，没有手写场景YAML。静态差异对照本轮开始前的工作区副本，仅包含Player组件列表、两份组件序列化内容、步速和FOV；原有Q2接待点／NPC／道具等绑定没有改动。新增运行文件尚未执行Perforce add；本阶段未获新增文件跟踪操作授权，需用户审核处理，不能漏掉两份`.meta`。

## Editor 手动验收

1. 使用相同Game尺寸对照Ch1与Ch2的步行、鼠标环顾和停步回稳；确认步速3.5、灵敏度.12、FOV60°和相同起伏参数。
2. 顶墙、原地转头、上下台阶和离地后观察，不应持续原地起伏；移动、碰撞和脚步声继续正常。
3. 对准／移开NPC、门、信箱和告示牌，并验证超距／遮挡／线索未齐；白点居中，E文字按原规则显示，点击不被白点拦截。
4. 读信1／2、左右拖动、信外点击／Esc收起和Tab暂停恢复；白点隐藏，镜头稳定，关闭后恢复正确。
5. Q1独白转门、Q2双方就位、对白转头、完成和取消重试：脚本不受起伏覆盖；解锁后恢复白点和步行，NPC独自回屋不阻断玩家。
6. 起伏中重开或禁用／启用组件，切换场景；确认无高度漂移、重复白点和残留UI。
7. 查看CAP_Q1_MAILBOX／CAP_Q1_DOOR，图片不含白点与提示；切换EN／ZH和不同宽高比，字体替换后白点仍与Ch1一致。
8. 完整模式双任务两种顺序与Q1-only Demo各自回归，原完成和收尾条件保持。

全部运行手感、实际显隐、UI视觉、截图与业务回归仍未验证；完整逐项记录见change tasks第4节。
