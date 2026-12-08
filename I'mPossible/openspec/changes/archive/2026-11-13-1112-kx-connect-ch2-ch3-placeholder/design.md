## Context

动机与文档依据见 [proposal.md](proposal.md)。本接缝跨越 CompactDistrict 出口、共享会话、Ch3 入口与输入／声音生命周期，因此需要设计文档。

当前 `DistrictDeliverySession.ReadyForS07` 检查包、Q1 完成与 RoseBadge 完成；`DistrictDeliveryHandoff` 负责一次就绪通知。`Q1DeliveryController.UpdateExitTransition` 另外等待最后提示、其他呈现及 5 秒有效时间，然后淡黑，直接调用旧 `StreetChapterTwoEndingController.Play`。就绪事件本身不代表等待／淡黑已完成，不能直接用该事件开始视频。Ch3 的基础、蓝屋读信与后续流程已存在；`Ch3_Dev` 已列入运行时场景列表。Unity 固定为 `6000.3.23f1`。

## Goals / Non-Goals

**Goals:** 复用唯一出口的完成时机，建立可替换播放呈现的结束接口；在场景生命周期变化时保留真实任务状态、准确转移输入与声音所有权，并让旧回调不能影响新局。

**Non-Goals:** 不制作或重编码视频，不重新制作 Ch3 UI／世界、不扩展持久存档，也不把较大 handoff change 的 PostOffice 联合验收纳入本接缝。2026-11-13 按用户新要求，将原十秒占位换成现有 V08.mp4 的实际播放。

## Decisions

### 1. 在现有淡黑完成处替换唯一出口

沿用 Q1 的真实完成门槛、最后提示结束、5 秒有效等待和约 0.6 秒淡黑，在原 `chapterTwoEnding.Play` 的正式分派位置调用新的场景所属占位交接组件。`districtReadyForS07` 仍是就绪信号，不承担第二套计时或加载。新组件开始成功、取得自己的控制租约并显示占位后，原出口才释放其覆盖／租约，保持交接帧没有世界输入空隙。开始失败走明确恢复路径，不能悄悄回放旧十图。

替代方案是在就绪事件上独立开协程；它可能早于成功提示结束、重复等待／重复订阅，故不采用。旧十图保留显式开发预览调用，不在正式出口充当默认或错误兜底；预览不会进入 Ch3。Q1-only 与只跳开场的分支仍在原位置判定。

### 2. 用现有 V08.mp4 替换十秒占位（2026-11-13）

默认 `Resources.Load<VideoClip>("Video/V08")`，允许 Inspector 的 `videoClip` 明确覆盖。沿用项目 S1VideoPlayback 的 VideoPlayer、RenderTexture、RawImage／FitInParent 与按音轨 AudioSource 模式；用已有 VO 总线路由视频声音，压制 Street 声音时排除本播放器音源。始终隐藏 Enter 跳过提示，移除占位标题与 10 秒计时。字体继续供场景加载呈现使用。

新增 Preparing 阶段，准备完成且未暂停才播放；暂停时显式暂停 VideoPlayer 与其音轨，恢复后从原位置继续。准备和解码看门狗仅在有效未暂停时间累计。`loopPointReached` 只记录结束，主 Update 在有效播放状态消费，避免最终帧与暂停／Enter 同帧造成重复加载。准备超时、资源丢失或解码错误走既有可恢复失败路径；取消／离场解绑事件、停止音轨并释放 RenderTexture。本轮不宣称已验收正式内容或音画质量。

### 3. 视频结束与 Enter 共用唯一结束方法

建议组件名为 `StreetChapterThreeHandoffController`，保留 `Begin(...)`、`RequestDevelopmentSkip()`、`Cancel()` 和私有 `TryCompletePlayback(reason)` 等清楚的职责边界；方法名在实施时可依既有风格调整。`allowDevelopmentSkip` 默认关闭，只有主动开启且满足 Editor 或 Development Build 条件时才生效，普通发行条件关闭。现有 Input System 同时监听主 Enter／小键盘 Enter 的新按下，不能按 `isPressed` 每帧触发。

开始播放、暂停恢复时先要求 Enter 松开，恢复当帧不处理跳过；外部开发方法也执行相同的状态、代次、暂停和开关检查。自然视频结束和跳过都先把状态从 Playing 原子式切到 Loading，再提交加载。视频结束与按键同帧、连按和重复调用只会有一个赢家。

状态流：

```text
Idle --> Preparing --> Playing --> Loading --> Arrived
           |            |
           v            v
       Cancelled      Failed
```

`Playing` 受暂停影响，`Loading` 一经提交便禁止源场景再发冲突重开／跳转。正式加载请求失败进入可恢复 Failed，不回到 Playing 自动重试。取消不通过正常完成接口。

### 4. 绑定同局进入，分离章节局部初始化

开始播放时捕获 `SharedGameSession` 实例、`GameSessionState.Generation`、源场景与本次操作序号；到时、跳过及加载前逐一确认仍有效。正式交接只 `Bind` 现有会话，不调用 `BeginNewRun` 或 `BeginNewGame`。加载目标为 Inspector 明确绑定的 `Assets/Scenes/Ch3_Dev.unity`，使用 Unity 现有异步场景加载。

为目标入口传递只在内存存在的一次性进入请求，包含会话代次与目标身份；在目标 Ch3 Foundation 正常交互组件初始化前消费，避免旧局标记参与初始化。只有匹配请求可走正式 BindExisting；未携带请求的直接 Ch3 运行保留原开发入口。只清理新 Ch3 的局部调查／岛屿线索／成本／选择与临时呈现；复用现有章节重置契约，禁止清空 Ch2 完成、包和信件身份，也禁止把开发直达初始化写成正式 Ch2 已完成。

以现有 Player 及 Camera 起点交还控制，不移动作者摆放，不创建第二个 Player、蓝屋、住户、时间表或售票员。目标蓝屋信继续使用现有读信绑定，不新增取信门槛，不在入口设置岛屿线索。只有目标场景激活、Ch3 入口和输入就绪才记为 Arrived，不能仅凭 AsyncOperation 完成宣称可玩到达。

### 5. 所有权清理与不可取消加载的边界

占位期间持有自己的输入租约，隐藏所属街区 HUD，暂时压制源场景声音并记录原值；暂停菜单在占位之上且继续可用。重开、全局 reset、禁用或正常离场时仅清理自己持有的租约、UI、订阅和源音频引用，不修改目标场景的声音或别的呈现状态。

播放阶段可取消，旧操作序号／会话代次失效后不能再加载。Unity 已接受的异步加载不承诺撤销：提交前锁定源菜单的冲突操作，必要时沿用项目现有交接承载方式，直到目标激活再清理。正常源场景卸载不视为异常重开，也不重复完成。进入 Ch3 时吞掉跳过／交接帧输入并等待相关按键释放，避免直接触发世界交互或遗留 UI 提交。

预先校验目标在运行时列表中、必要引用可用；无效时保留真实投递结果，报告具体路径／引用，并释放或转交控制到现有恢复菜单。不得永久黑屏、无限重试或用旧十图兜底。

## Risks / Trade-offs

- [就绪通知早于成功提示结束] → 仅在既有等待／淡黑完成处开始占位，不把通知当成直接播放命令。
- [与 `1109-kx-ch3-chapter-handoff` 重叠] → 本 change 交付唯一最小接缝，较大 change 后续复用；不同时安装两套接收器，不自动勾选旧任务。
- [Ch3 旧状态或输入穿透] → 目标初始化前消费同局请求，仅清理章节局部状态，吞掉跳过输入并等待松开。
- [暂停／禁用后静音或输入残留] → 复用所有权租约，保存并仅恢复源场景原值；按手动生命周期矩阵逐项验收。
- [片源接入被当成内容验收] → 本轮仅接入用户指定 V08，叙事、首末帧、片长与音轨仍须用户单独验收。

## Migration Plan

实施前登记原 Q1 出口、旧十图和相关 Scene 绑定，确认拟修改的已跟踪文件已 checkout。新增最小占位组件与 Ch2 挂载，必要时补充 Ch3 同局入口初始化；已有运行时场景条目默认保持。若采用 Editor 配置工具，只修补本接缝所属对象并保证重复执行不复制组件／Canvas／EventSystem。

由用户在 Editor 手动验证两种任务顺序、自然／Enter 两种退出、暂停／重开和直接 Ch3 入口，分别记录到达、会话保留与输入状态。回退时恢复本 change 的出口分派与绑定、移除其新增接缝对象，保留原任务逻辑、旧图资源与用户作者对象。不改引用文档、不自动修改旧 handoff change，不运行编译、自动化测试或构建。
