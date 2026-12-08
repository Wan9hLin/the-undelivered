## Context

动机、素材表及叙事依据见 `proposal.md`。工程为 Unity `6000.3.23f1`；现有 `H1SharedAudio.mixer` 已有 MUSIC／AMBIENT／SFX／VO／PA 及对应 `*_Volume` 暴露参数，但没有 Master 暴露参数。`SharedAudioRouter.Start` 每个实例都会写入自己的五路初始设置，不能作为跨章节调音的权威状态。

`StreetAudioFeedback` 持有 walk／knock／open 参数且在 LateUpdate、动作方法中回写音源；PostOffice 的 S1／H3 反馈也有本地音量及多素材共用 one-shot 源。Ch3 复用街区反馈，蓝屋两轮开门调用已存在，关门只有旋转；`Chapter3NoteView` 已提供真实逐字书写状态。V08 动态音源已输出到 VO，但其控制器会临时 mute 世界源；旧导览／预览还缓存 AudioSource.volume。需要同时处理这些参数写入和恢复，避免集中设置被旧缓存覆盖。

全项目纳管以项目自有可运行场景／服务为界，包含 PostOffice、Ch2_Dev、Ch3_Dev、H1 示例及仍可独立运行的旧预览；不修改第三方 demo 场景。既有无素材示例保持无声。当前 Ch2／Ch3 名称和已接入组件是实现依据，不沿用旧文档对 CompactDistrict_dev 的场景名硬限制。

## Goals / Non-Goals

**Goals:**
- 调音状态、单声默认属性和场景播放生命周期分别只有一个明确 owner。
- 每个新旧音源都能定位到稳定 cue／分类，首次起音即受控，场景切换不重置同会话调音。
- 保留原有事件顺序、走跑节奏、视频传输和输入／暂停所有权。

**Non-Goals:**
- 不重写任务、对白、便签布局、门动画、电车避让或视频内容；不添加 VO、背景音乐或广播字幕／倒计时。
- 不提供玩家设置菜单、跨启动用户设置存档、音频中间件、原片分轨／重混、可玩岛屿或自动声音搜索分配。
- 不因迁移恢复 PostOffice 已关闭的远处脚步，不把旧独立 S10 接回当前双结局主线。

## Decisions

### 1. 一个会话级 Manager，共享 Mixer，场景拥有音源

新增 `SharedAudioManager` 与 `SharedAudioProfile`（名称为预期实现名），位于 `Assets/Scripts/Shared/Audio/`。默认配置资产预期位于 `Assets/Resources/Audio/SharedAudioProfile.asset`，保存 Mixer、六级控制及 cue 目录。启动时在任意项目自有入口初始化唯一 Manager，跨场景保留；无 Domain Reload 时也显式清理静态状态。重复入口仅复用现有实例，不重复初始化或重置音量。

`SharedAudioRouter` 保留现有 Group／SetVolume／SetMuted 调用接口，改为委托 Manager，不再自行写默认值。沿用五路 Mixer，仅在 Master 上暴露 `MASTER_Volume`。主音量与分类音量只由 Mixer 应用一次，静音与音量分别保存；有效静音使用最小增益，恢复采用当前值。MUSIC 默认静音，现有无声范围保持。不用 AudioListener.volume 充当第二个主音量，以免与原暂停／配置形成两个权威入口。

场景音源始终由场景 owner 创建／销毁；Manager 保存可释放的注册记录，不将世界 AudioSource 挂到持久对象。旧场景卸载释放源、抑制租约和订阅，但不清掉同会话调音。独立 Ch3 与共享示例无需先运行 Ch2。

备选：每个场景独立 Manager 会重置调音；全局持久化所有音源会产生跨章残留；两者均不采用。

### 2. 稳定 cue 目录与单次播放注册

Profile 每项包含稳定 ID、用途说明、素材、分类、默认音量／静音、基础 Pitch、Loop、fade 秒数、spatialBlend、min／maxDistance 和 rolloff。新增 ID 如 `ch2.street`、`ch2.tram`、`ch3.sea`、`ch3.departure`、`ch3.write`、`letter.flip`、`door.open`、`door.close`；既有脚步／敲门／邮局声音使用明确旧用途 ID。按用途绑定，允许同素材在不同用途下使用不同配置。文件名前缀不参与路由。

Manager 在运行时复制已保存配置；用户通过 Manager Inspector 的运行时项调整，立即更新已注册的相应声音。编辑模式修改 Profile 可保存默认值；Play 调整不自动写回原资产。运行中换素材／Loop 的应用时机明确为下一次播放，音量／Pitch／空间距离／静音即时应用；视频仅开放音量／静音，禁用不适用项。新循环开始／结束执行 cue 的 fade，暂停冻结 fade 进度；取消、卸载和 reset 立即停止所属声音，防止淡出跨局残留。初始淡变值采用保守短淡变并交由试听修订。

迁移时盘点所有自有场景的静态源、动态创建点和 PlayOneShot 调用，把旧默认参数导入目录；冲突按场景＋用途区分，不能统一覆写成 1。共享 one-shot 源无法对已叠播的不同素材独立调音，故将此类播放迁移为每个 cue／活动 voice 的登记，允许轻量复用 idle 源但不得跨活动 cue 共享同一可写音量状态。保留原允许的并发上限与防重入，不为此引入通用复杂音频池。

Manager 拥有最终 source.volume、基础 source.pitch 与空间属性；调用方只报告“播放／停止／速率倍率／当前动作是否有效”。原 walkVolume 等序列化字段仅用于一次迁移，之后不再逐帧写入；走跑 Pitch = cue 基础 Pitch × 现有动作倍率。视频源登记为 externally-driven，不改 Clip、Loop、Play、Stop 或 Pitch，其生命周期仍归 VideoPlayer。

备选：在每帧末尾扫描所有源并覆盖旧脚本会造成竞态与难以定位的声音；不采用。静态源在场景载入时登记一次，动态源在创建时立即登记，销毁时释放；可做一次诊断扫描检查漏网源，不逐帧全局搜索。

### 3. 临时抑制使用有范围和 owner 的租约

保留现有 AudioListener.pause／章节暂停 owner，Manager 不主动改 Listener.pause 或 Time.timeScale。剧情静音转为按场景／世界源类别的租约，最终播放许可为用户静音、剧情抑制、暂停等条件的交集；释放租约重新计算当前设置，不恢复缓存的旧音量。

迁移 Ch2 intro／旧 ending／V08、PostOffice start／pause／视频桥接等音源音量或 mute 缓存点，只替换声音抑制和恢复路径。V08 当前视频源单独登记，世界抑制排除它；PostOffice 视频沿用各自分类，不将已经混在 MP4 内的音乐／人声假称为可独立分离。视频调音不改变传输时钟。异常、禁用、重开和失败恢复只释放自己持有的租约，取消后不能覆盖其他 owner 的 mute。

备选：保存并回填 AudioSource.volume／mute 会抹掉期间新调音；直接调用全局 Stop 会影响无关场景，均不采用。

### 4. 环境、广播和电车接线

Ch2 章节声音组件在导览／教程交还探索时启动 Street，S07 阻断后退出；Ch3 从 Foundation.IsLetterInstructionActive 对应的信件教学开始启动 Sea，使用 cue.fadeIn 默认 2 秒从零淡入至当前配置音量 0.25；教学结束不重新起音。关闭教学的开发入口仍从首次可探索状态启动。选择提交后通过 cue.fadeOut 默认 1.5 秒渐弱至零再停止；提交后的 LateUpdate 不再强制停止或重新起音。最终选择仍立即锁定，原画面淡黑完成后继续等待本场景 ch3.sea 的有效淡出结束，再派发既有结局交接，避免源场景卸载截断声音。普通读信、对白、便签和比较不停止环境；暂停由原机制冻结，恢复不从头起音。Street／Sea 默认 2D 环境循环，可在集中配置调整。

Tram 使用现有 TramMotion 作空间锚点，专用 3D 循环源；观察现有巡逻有效状态与实际位移，停车时 Stop，重新行驶 Play，不改 FixedUpdate 避让逻辑。锚点缺失只关闭电车声。默认关闭 Doppler，避免往返路线反向产生不必要变调。

Departure 为一次性 PA：监听蓝屋 NPC 完整互动结束事件，在对白完成、NPC 回屋、关门并释放交互控制后启动 5 秒有效游戏时间等待；不使用提前通知岛屿线索的事件。暂停冻结等待，取消／未完成互动不启动，重复完成通知不重置已安排的计时。事件一经开始即本轮已触发，继续只恢复有效当前位置；选择提交、章节重开、组件禁用或场景结束清理待播计时及播放。章节重开清零本轮播放标志。它不写入 FerryCostNote 或最终选择状态；既有事实仍通过时间表／售票员正常呈现。

### 5. 交互声音只旁听成功动作

- **Write**：由 `Chapter3NoteView` 的有效 writing 状态驱动一路循环；本条文字完成时停止，下一条有实际新文字才重新启动。重复 cue 和语言刷新不产生新起音；先前便签停靠、并排排版、等待选择时不发声。不得用音频长度推进对白或文字。
- **LetterFlip**：在 Ch2 `DistrictStampedLetterInspectionController` 与 Ch3 `Chapter3LetterInspection` 的现有松手目标面接受点，比较动作起始稳定面和最终目标面；目标面改变才播放一次。复用原阈值和吸附，不另设影响操作的阈值。跨面后继续同次拖动不逐帧起音，取消时不补播。
- **Doors**：拓展 `StreetAudioFeedback` 的独立 open／close cue；在 Ch2 `DistrictDoorTask`／`DistrictDoorPresentation`、Q1 实际门动作路径及 Ch3 蓝屋每次 RotateDoor 的打开／关闭起点明确报告动作方向。敲门保留既有 SFX，同门防叠播；开关门是各自新动作，若录音尾部相遇则同门新动作替换前一门声，不被“当前仍在播放”误吞。初始化和取消复位使用静默路径。旧开门录音留在磁盘，默认 cue 改为 OpenDoor，绝不并行播放。

声音回调不写任务、线索、CAP、信件归属或分支状态。原播放器／NPC 的接受条件继续决定动作是否发生。

### 6. 配置工具遵循现有作者数据与 Perforce 规则

新增共享配置工具并适配既有 Street／Ch3 声音配置入口。Edit 模式下先验证需写入的所有已跟踪目标已 checkout，再写入最小绑定；缺 checkout 或重复 owner 时停止写目标并列明路径，不自动 checkout。重复执行复用已有对象、配置项与用户参数，不新增 Listener／第二份 Manager／重复订阅。只对 profile 中不存在的旧 cue 迁移默认值，后续重跑不从遗留字段覆盖作者调整。

不手工改序列化场景／Mixer 来假造接线；apply 若需改场景和 Mixer，按 Unity 项目工具流程在 Editor 中编辑并保存，未可用时清楚报告待配置路径。相关 Unity CLI 技能在实际 Editor 操作时读取。本轮 propose 不调用 Editor、不改项目资源。

## Risks / Trade-offs

- [全项目旧音源存在多种回写路径] → apply 首项生成静态／动态源和所有 volume／mute 恢复点清单，逐项迁移并登记覆盖证据，不能仅接新八轨就宣布“全项目管理”完成。
- [视频是已经混合的音轨] → 音轨整体可调，不提供片内各成分的虚假独立控制；不通过 Pitch 调速。
- [素材内容和循环接缝未试听] → 使用用户确认的用途，最终响度、广播内容、循环和空间衰减列入人工验收，无法静态推断听感合格。
- [旧规格有静音／三录音限定] → 本 change 的 street-action-audio delta 明确放开环境和新开门素材；共享无素材示例、V07 沉默与无 Street 通用说话声继续有效。
- [其他活跃 change 同时修改 Ch2／Ch3] → apply 开始重新读取当前状态和具体文件，只触碰声音接缝，保持 V08 唯一加载链及教程原输入规则。

## Migration Plan

1. 建立源／写入点清单和当前参数快照；实施前核对需改文件 checkout，保留已有本地改动。
2. 增加 Profile、Manager 和 Master 参数，Router 接口兼容迁移；先完成默认等效的新旧声音纳管。
3. 转换 one-shot 和动态 VO／视频注册，替换临时静音缓存恢复路径；再添加本批环境与动作 cue。
4. 在 Ch2／Ch3 保存明确绑定，并按需要最小迁移 PostOffice／H1 示例，执行静态引用与重复项核对。
5. 交付用户 Editor 手动试听矩阵、实际改动文件和未验证项。未完成的人工验收任务保持未勾选，不主动编译、测试或构建。
6. 回退以实际改动清单为依据恢复迁移前声音绑定、Router 行为和 Mixer 参数；新八轨组件先禁用可快速隔离问题。原素材／GUID 始终保留；任何 Perforce revert／提交由用户决定，不自动覆盖其他人的本地工作。

## Open Questions

- 最终音量、淡变秒数、Tram 衰减距离和广播素材实际内容需在 Editor 试听后调整；这些不改变已确认的用途、触发或分类合同。
