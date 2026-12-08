## Context

动机见 proposal.md。S1SessionMemory.Current 是单一分信会话引用，不含 Q1 标志或图像。S1OpeningController.NewGame 负责重置场景与协程；CaptureLetter 仅保存 Transform 姿态。新的会话服务与截图服务一起规划，是因为重开时它们必须同步失效。Unity 6000.3.23f1、URP 17.3.0 已在工程中声明。

## Goals / Non-Goals

**Goals:** 提供会话内、跨模块可读的标志与静帧，显式重开同步清理，旧异步结果不能污染新局。

**Non-Goals:** 不将分信业务放进全局服务，不引入任意对象 service locator，不实现磁盘保存、完整 H6 检查点或 V09 播放。

## Decisions

1. **共享会话与分信 payload 分离。** GameSessionState 提供已声明 bool key 的 Get／Set、FlagChanged、Reset 通知和单调 sessionGeneration。未知 key 记录开发诊断而非静默拼错。S1SessionMemory 保持 Current／NewGame 的外部兼容入口，重建 S1RunState 时调用统一重开；共享服务不引用 S1RunState 类型。NewGame 由显式新局入口发起，场景 Awake／OnEnable 不能为了绑定而清空另一模块状态。
2. **重开与通知顺序。** 新局先推进代数并取消旧代捕获，再清 flag／释放静帧，最后通知场景恢复 UI 和实体。绑定当前会话不触发 Reset。Unity 开始新 Play 会话时初始化一次，关闭 Domain Reload 的情形也要清理旧静态状态。S01 第五封有效完成后发布 FLAG_S01_TUTORIAL_DONE，精确计数仍只由 S1RunState 决定。
3. **最小标志声明。** 本轮仅声明 FLAG_S01_TUTORIAL_DONE、FLAG_S06_READ_MEMO_1、FLAG_BAG_EQUIPPED、FLAG_Q1_SAW_LOGO、FLAG_Q1_TALKED_LAUNDRY、FLAG_Q1_SAW_MAILBOX、FLAG_Q1_COMPLETE。Q1 完成事件一次性由场景发布；重复 Set 同值不重复 FlagChanged。其他章、统计 int 和 A／B 枚举不提前扩展。
4. **世界相机与 UI 分层捕获。** MemoryCaptureService 接收调用方的世界相机和 CAP ID，捕获实际渲染后的世界视图；主相机与 URP 设置／分辨率一致，Canvas 及世界空间导航标记不进入图像，手写物件／检查代理必须进入图像。优先取世界渲染而不是截整屏后裁 UI。实现前核查现有相机 stack 与 layers；有必要时短暂排除注册的 overlay roots，使用 finally 恢复所有相机和显示状态，不能留下可见闪烁。
5. **静帧生命周期。** 本轮纹理只存内存；Capture／TryGet／Remove／Clear 有显式成功失败结果。同 ID 有成功新图后再替换，旧图释放；当前会话失败保留旧图并返回失败，不能假装成功。捕获完成校验 sessionGeneration，旧代图像释放且不提交。读取方只借用纹理，服务拥有释放权；清理通知后视图撤下旧引用。
6. **业务时刻在 Q1。** 截图服务不知道老人、门、信箱；Q1 指定稳定特写或收信结束时刻。截图失败时 Q1 不提交依赖这张图的阶段并允许重试，确保完成后的会话拥有两张必要图。这一约束不把图像服务变成任务系统。
7. **依赖顺序。** 此 change 无须先实现检查／对白，服务可以独立交付；Q1 接入要等三个前置全部实施。三个共用 change 都可能修改 S1OpeningController，建议依次 apply：检查、对白、会话／截图。

## Risks / Trade-offs

- [URP 捕获与屏幕构图不同或误含 UI] → 先核查当前渲染路径，提供同构图对比与无 HUD 手动验收，不承诺未核实的渲染 API。
- [纹理跨场景被销毁或累积] → 服务持有图像，替换／清除统一释放，场景视图仅借用。
- [Q1 入口自动重开导致丢失 S06 状态] → 独立入口可显式 NewGame，正式接入只 Bind，不以场景加载判断新局。
- [检查点跨重启与内存截图不一致] → 交付注明仅会话内原型，完整恢复方案由 H6 后续确定，不记录为验收通过。
- [多 change 同改 S01 源文件] → 串行实施，每次回接保留已有共用调用，不进行整文件替换。

## Migration Plan

提取会话重置入口，保留 S1SessionMemory 外部契约，然后增加状态通知和捕获服务。S01 NewGame 先停止本地旧动作再进入共享重开；移除旧会话初始化的重复职责。提供跨模块读取、连续两局、禁用 Domain Reload 与截图失败的手动步骤。仅修改已确认 checkout 的现有文件，用户审核差异决定回退和提交。

