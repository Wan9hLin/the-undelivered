## Context

Unity 6000.3.23f1。参见 proposal.md 的用户确认；任务 5 已实现选择、淡黑与可领取的呈现租约，Henry 已实现带结局参数的场景加载与早期开场消费。

## Goals / Non-Goals

**Goals:** 把 Ch3 当前有效选择准确交给 PostOffice，保持同一局，处理重复、旧回调与失败恢复。

**Non-Goals:** 不在 Ch3 播放独立 V10_A／V10_B，不新建或重写 Henry 两种尾声，不自动宣布过去 AI 视频剧情或全局存档已实现。

## Decisions

1. 接收 `Chapter3FinalChoice.EndingRequested`，不在 `ChoiceCommitted` 再加载。先验证 request 与两种代数，建立接收器自己的黑幕／恢复 UI，再同步 `TryClaimPresentation` 取得租约。领取会隐藏原选择 Canvas，因此不能把它当作后续黑幕；也不能让调用失败时失去所有错误提示和重开入口。
2. 显式映射 `Chapter3FinalRoute.FERRY` → `PostOfficeS10EndingVariant.WorthDeliver`、`HOME` → `Later`，其余值拒绝。调用 `LoadPostOfficeAtS10(variant, request.SessionGeneration)`；不能传 `request.Generation`，也不能在回调时重新读取新局代数替换旧值。不得使用无参数／只带代数的重载，它们默认 Later。不要先 `TryRequestEntry` 再调用带加载的 API，否则第二步会因已有 pending 被拒；若未来使用自有加载器，则只用一次 TryRequestEntry 后自行加载，二选一。
3. 接收器在外部调用前先锁本次请求，单次加载。API 返回 AsyncOperation 非 null 仅表示加载请求已接受，不等于 S10 已成功初始化或播放完成。返回 null 时保留已选分支，显示具体交接失败和重开入口，不改选 Later、不无限自动重试。源场景被禁用／卸载或本局重置时取消本地回调并释放自己持有的 UI、声音与租约；不提前在加载等待中恢复世界输入。
4. 正式进入不调用 BeginNewRun，不清空 Ch2／Ch3 状态。Henry 入口同时保存会话代数与 variant；PostOfficeChapterOneController.Awake 优先消费该请求，Controller 以 RuntimeArrival 开始，显式参数覆盖 Editor Preview Ending。不得直接 SceneManager.LoadScene 而省略请求，避免落到 V00 或 Editor 开发起点。
5. S10 对同一全局代数已经消费过的请求会拒绝。只重开 Ch3 本章不保证换全局代数；不要清 Henry 的内部 consumed 状态绕过门槛。联合验收正常分支时从新 Play／新全局局开始；重复与已消费用例应验证被拒绝与可恢复提示。
6. 演出归属在 PostOffice。代码确认两种参数切换互斥便条／信堆和两封入篮信，分信／同事／镜头时序共用。是否完整呈现跨夜投递、回信照片与积极影响是叙事验收项，不能以 API 接受参数代替。缺口列明后交 Henry／素材负责人，不在 Ch3 接入时自行补剧情。

## 静态验证记录（2026-11-11）

- `Assets/Scripts/PostOffice/H5/PostOfficeS10Entry.cs`：枚举 Later=0、WorthDeliver=1；带参数与代数加载重载返回 AsyncOperation，非法枚举／非 Play／旧代／pending／已消费均拒绝；加载为空或抛异常清 pending。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs` 的 TryPrepareStartup：正式 pending 优先消费，记录 RuntimeArrival 与 EndingVariant，不用 Editor 预览覆盖参数。
- `Assets/Scripts/PostOffice/H3/PostOfficeChapterOneController.cs`：Awake 优先走 H5 入口；无效到达配置不自动回退 V00 破坏本局。
- `Assets/Scripts/PostOffice/H5/PostOfficeS10Scene.cs`：依据参数切互斥组；保存场景中六个新增结局组／信件字段均有非零引用。
- `ProjectSettings/EditorBuildSettings.asset`：PostOffice、Ch2_Dev、Ch3_Dev 均已启用。
- `Assets/Scripts/Chapter3/Chapter3FinalChoice.cs`：存在 EndingRequested／TryClaimPresentation，当前没有订阅后正式加载 PostOffice 的接收器。VideoId 仍是旧兼容信息。
- Henry 的 `Docs/H5PostOfficeEpilogue.md` 第20节及归档记录报告两种带参真实加载、相反 Editor 预览、同局状态、重复／旧代与暂停清理已经验收。该历史证据不是本次新跑测试；本次仅静态核对，没有运行 Unity 或构建，Ch3 完整链路仍待下列手动验收。

## Risks / Trade-offs

- [领取后原黑幕隐藏] → 接收器先准备自己的遮挡与失败 UI，再领取与加载，无中间探索帧。
- [AsyncOperation 完成但 S10 配置无效] → 验收 RuntimeArrival、EndingVariant 和实际选组／演出启动，不只看当前 Scene 名。
- [重复／旧代请求] → 同时校验本章与全局代数，使用捕获的 SessionGeneration 并保留 Henry 防重。
- [旧叙事文档仍要求独立双视频] → 本次用户确认的直接接口路线优先；在验收说明中保留叙事缺口，不伪造素材完成。

## Migration Plan

在 Ch3 已有选择控制对象旁挂独立接收器，先记录绑定再连接 EndingRequested。缺少接收器时保留任务 5 原 DEV 端点；回退只移除本批接收器／绑定，保留原选项、Henry 场景和现有资源。无需迁移或复写 Henry 归档。
