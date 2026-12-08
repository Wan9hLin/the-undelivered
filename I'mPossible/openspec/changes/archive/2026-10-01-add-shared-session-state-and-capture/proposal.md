## Why

当前 `S1SessionMemory` 只保存 S01 分信状态，Q1 所需共享标志、无 UI 截图和统一重开尚未形成可复用能力。将已有“新局／当前会话”生命周期提取出来，并补齐最小标志和会话内截图存储，可以让 K2 完成后向后续模块交接可靠结果。

## What Changes

- 提取 S01 新局生命周期为 `GameSessionState`，提供稳定 bool 标志读写、变更通知和会话代数；保留 `S1RunState` 的分信业务，`S1SessionMemory` 作为办公室兼容适配层。
- 新局统一清标志、取消旧代异步结果、释放回忆纹理；场景切换和模块初始化只绑定当前会话，不隐式重开。
- 新增 `MemoryCaptureService`，按 `CAP_*` ID 从指定世界相机捕获当前可见构图，排除字幕、标记和 HUD，在内存内保存并允许其他模块读取。
- S01 回接统一重开并发布 `FLAG_S01_TUTORIAL_DONE`；Q1／S06 标志由后续场景调用方设置，服务不代替业务判定。
- 截图是新增能力：S01 的 `CaptureLetter` 仅记录物件姿态，并非图像捕获。本 change 不将其冒称为已有截图实现。
- 不实现磁盘存档、跨重启恢复、V09 播放或其他章节剧情；本轮提供单次会话原型，完整 H6 验收留待另行确认。

## Capabilities

### New Capabilities

- `shared-session-state`: 跨模块会话标志、明确重开和异步代数保护。
- `shared-memory-capture`: 排除 UI 的世界相机截图、按 ID 读取及纹理生命周期。

### Modified Capabilities

无。S01 分信语义保持；本轮没有可修改的主存档规格。

## Impact

- 预计新增 `Assets/Scripts/Shared/Session/GameSessionState.cs`、`Assets/Scripts/Shared/Capture/MemoryCaptureService.cs` 和 `.meta`；修改 `S1RunState.cs` 的 `S1SessionMemory` 适配与 `S1OpeningController.cs` 的新局／教程完成通知，不更改信件分类、计数或时间轴。
- 复用 Unity `6000.3.23f1` 与已安装 URP；捕获需保持 URP 相机与可见画面一致，具体渲染实现由 apply 核查当前工程后选择，不新增渲染管线或 Package。
- 来源：`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §3 S01、§4 S06／Q1、§7 状态／§8 截图争议；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` H1／K2／H6；`../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md` S01 标志；`04b_scenes_ch2.zh-CN.md` S06 状态与 Q1 捕获点；`05_systems.zh-CN.md` §6、§8。
- 冲突处理：系统规范同时规定截图只存内存和检查点可跨重启恢复；按开发计划先做会话内原型，跨重启方案保留为待定，不修改设计文档或宣称 H6 已完成。
- Editor 手动验收覆盖无 HUD 的图像、模块交接保留、重开清理和旧截图回调无效；不主动运行 Unity 编译、自动化测试或 Player 构建。
