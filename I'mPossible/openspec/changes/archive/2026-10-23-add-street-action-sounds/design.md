## Context

动机与文档来源见 `proposal.md`。已核对 Unity 6000.3.23f1；当前 Street 场景有 `TestPlayer`、一台带 AudioListener 的第一人称 Camera、Q1、第二章导览和启用的 demo，但未序列化 SharedAudioRouter、AudioSource 或 Q2／Q3 Controller。

`CompactDistrictTestPlayer.Update` 已根据 ControlGate、检查输入占用及 cursorLocked 决定移动，最后用 CharacterController.Move 处理行走与重力；ResetPose 会瞬移到出生点。`Q1DeliveryController` 的便利店／公寓交互调用 Knock，等待约 0.65 秒后由 SwingDoor 转门约 0.45 秒；Knock 当前播放运行时生成的 0.55 秒三连敲声。洗衣店交互直接启动对白。门引用可由已绑定 Collider 推导，不应把场景中空的可选 Transform 引用误判为没有有效门。

demo 暂停已有 AudioListener.pause 和 ignoreListenerPause 音源处理；Q1 持有自己的 attempt／sessionGeneration，取消和重开可清理旧 coroutine。音频应服从这些边界，不创建第二个暂停或任务状态机。

用户最新要求去掉说话声；本轮撤回通用说话音源及对白接线，原共享对白播放器和 DistrictDoorTask 保持原实现。

## Goals / Non-Goals

**Goals:**

- 将录音配置、播放与清理集中在可选 Street 音频组件；动作 Controller 只提供可靠动作边界。
- 让实际移动、门动作决定声音，支持本场景 SFX 音量与门位置衰减，保持输入、动画、碰撞和叙事时钟。
- 场景配置可重复运行，缺失音频配置不阻止游戏，声音源只有一个明确所有者。

**Non-Goals:**

- 不为没有绑定的 Q2／Q3 创建任务或门；不扩展洗衣店动作、NPC 脚步、环境音、关门声或音乐。
- 不重做共享音频路由，不增添 UI、Package、地面材质分类或动画脚步事件。
- 不制作或改写 WAV；循环听感和响度属于 Editor 人工验收。

## Decisions

### 1. 显式 AudioClip 绑定和场景独有所有者

新增 `Assets/Scripts/CompactDistrict/StreetAudioFeedback.cs`，保存三段 AudioClip、SharedAudioRouter、各声音音量、步行 pitch、水平速度阈值及门声距离。在目标场景显式 Assign 三段动作录音，不通过名字搜索所有 Resources 并自动给任意门播放声音。直接引用可在 Inspector 审查资源 GUID，也避免后来新增声音改变既有映射。可选组件未绑定时，其他使用同一玩家／Q1 脚本的场景保持原行为；目标场景配置了组件后不再创建或播放旧合成敲门音源。

### 2. 在 CharacterController.Move 边界测量步行

在玩家移动前后计算本帧实际水平位移，并把移动允许状态、有效步行输入与贴地状态交给音频组件。移动不允许、无有效输入、无有效水平速度或 deltaTime 为零时提交静止；ResetPose 与禁用主动清零，不让瞬移参与计算。重力／下落不计水平步行；仅被占用 Interact 而仍允许 Move 时继续按实际移动判断。

步行录音约 1.958 秒，按完整行走序列使用一个 2D looping AudioSource。有效行走从停止状态进入时 Play，停止时 Stop，持续行走不每帧重播。初始 pitch 为 1，可在 Inspector 调节；最小速度阈值用于过滤贴墙／地面浮点抖动。先不用“每隔固定秒播放整段 one-shot”，因为未知步数的长录音容易叠加；也不用单纯读 WASD，因为撞墙与输入占用会产生假脚步。

### 3. 接在 Q1 既有敲门与真正转门入口

`Knock(Transform entrance)` 将当前有效门传给组件，在门位置播放完整敲门录音。保留原公寓未确认信箱时仅 Knock 的路径，以及便利店／已解锁公寓的原 0.65 秒等待；不根据短于原合成声的 0.250 秒录音重新安排动画。

在有效 attempt 检查后、两个开门 coroutine 首次调用 SwingDoor 前播放开门录音。约 0.958 秒的素材自然播放完整段，不强制裁到 0.45 秒门旋转，也不改门旋转速度；听感见风险项。不在每帧门角度、Reset、Recover、Restore 或关门路径上触发。

每扇实际门使用独立、属于本组件的 3D 音源，不能移动正在播放的同一个源到另一扇门。每次敲／开事件至多播放一次；同一门敲声未结束时忽略额外敲声，已有 Controller 的阶段与输入占用继续阻止重复启动门口流程。声音不承担线索解锁或任务推进。

### 4. 复用 H1 五路 Mixer，动作走 SFX

配置工具在目标场景复用已有有效 Router，若不存在则创建场景 Router 并 Assign `Assets/Shared/H1/H1SharedAudio.mixer` 的原五个 Group。三种动作 AudioSource 输出到 SFX Group，所有源 playOnAwake 与 ignoreListenerPause 为 false；脚步为 2D，门声为 3D，默认 minDistance=1、maxDistance=12，可调。保留 VO 总线但不创建说话音源。

沿用 Router 原 MUSIC 静音默认值，不修改 Mixer 资产、共享 Router 源码或其他总线；缺 SFX 路由只静音动作声音，不回退到未路由的 AudioSource。三段 WAV 都是双声道，本轮保留全部 WAV importer；门声空间定位的实际清晰度需试听后调整，不修改源音频。

### 5. 用既有暂停与 generation 清理

音频组件收到 demo／导览阻断或移动不可用时停止步行；暂停中的有效门声由现有 AudioListener.pause 冻结，继续从原位置恢复，不重新触发动作。为防脚步在恢复的第一帧偷响，暂停时必须显式 Stop 步行源并清除 walking 状态，不能只依赖 Listener 暂停。配置不创建额外 AudioListener，不持有新的 Time.timeScale 或全局 pause 设置。

组件订阅现有会话重置通知并清零自身源；Q1 取消便利店或公寓 attempt 时停止对应门声音，Q1 禁用停止其全部门声音。玩家和音频组件禁用、销毁、返回邮局或加载 Street 时停止自身源。音频异步回调如有需要，检查对应 attempt／generation，不让取消后的开门排程流入新局；取消不会 Stop 所有场景音频。

### 6. 幂等配置工具负责保存场景绑定

新增 `Assets/Editor/CompactDistrict/StreetAudioSceneSetup.cs`，严格只配置 `Assets/Scenes/CompactDistrict_dev.unity`。工具查找已有 TestPlayer、Q1、Camera Listener，Assign 三段原 AudioClip 和 Router，连接可选反馈引用并检查五路 Group 与 AudioSource 设置；重复运行不复制组件、源或 Listener。门实例沿用 Q1 的有效 Collider／Transform 解析，不重建／移动 NPC、门或 Collider。

实施时通过已连接 Unity Editor 和项目可用的 Unity CLI 执行配置及保存；先确认场景 checkout。此处不运行配置、不编辑 Scene YAML、不触发 Unity 编译／测试／构建。任何必须编译才能执行的挂载步骤应记录状态并按授权范围处理，不把 p4 编辑权限当成编译授权。

### 7. 按最新要求移除通用说话反馈

删除 VO Street Talking 音源，反馈组件和配置工具不再持有 MP3／说话音量／对白注册。撤回本轮共享逐句通知和 Q1／DistrictDoorTask 注册接线。字幕、真实 voiceover 支持、对白时间及演出保持原行为，TextingSound 原资源保留。

## Risks / Trade-offs

- [步行录音循环边缘或步速不合适] → 提供 pitch／音量参数，Editor 长走、停走和转角试听；保留原音轨，不宣称单脚触地点精确同步。
- [开门录音长于当前旋转，起音可能带静音] → 动作起点触发、完整播放，用户手动检查延迟感和尾音；不擅自修改既有叙事或动画时钟。
- [双声道门声的定位感不足] → 初次保持源 importer，先调整距离和音量；若仍需单声道转换，后续单独明确 importer 调整范围。
- [暂停恢复脚步或旧局门声泄漏] → 显式停止脚步、沿用 attempt／generation，覆盖重开、取消、禁用和回邮局的验收。
- [本轮与活跃 Q1 动画／Street 导览修改同文件] → apply 前重新读取当前文件与 p4 状态，最小接线，不覆盖用户既有修改或回滚未提交演出。
- [素材或路由未绑定] → 单素材只禁用对应反馈；SFX 路由缺失静音动作并输出一次明确诊断，不中断任务或制造额外占位声。

## Migration Plan

先实现可选反馈与最小动作接线，再在已 checkout 的目标场景挂载并静态核对三段 GUID、SFX 输出 Group 与所有者。交付 Inspector 参数说明、真实改动清单及手动试听步骤，用户在 Editor 验收后亲自审核／提交。回退时先在目标场景解除可选音频绑定与新组件，再按改动清单回退本轮文件；保留原声音资源、用户既有修改和其他 change 的配置。

## Open Questions

- 循环接缝、相对音量、pitch 和门声衰减的最终数值可在手动试听时调整，不改变动作映射与任务契约。
