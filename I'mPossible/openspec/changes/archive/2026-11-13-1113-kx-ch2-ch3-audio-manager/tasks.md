## 1. 现有声音盘点与迁移基线

- [x] 1.1 盘点 PostOffice、Ch2_Dev、Ch3_Dev、H1 示例和独立预览的静态／动态音源、PlayOneShot 素材、Mixer 输出以及 volume／pitch／mute 写入与恢复点，记录原参数、已禁用声音和触发 owner。验证：交付“场景／用途／素材／分类／注册点／写入点”清单，覆盖 S1／H3／S10、Shared VO、V08 及其他现有视频，不能仅列新八轨；说明第三方 demo 不在迁移范围。
- [x] 1.2 确认当前 Ch2／Ch3 的导览与教程交还、门动作起点、翻信目标面、NoteView 实际书写和 V08／结局声音清理接缝。验证：静态调用链和字段表能定位全部八轨的开始／结束事件，保留现有玩家、锚点、线索和完成条件，不建立第二条跨章加载链。

## 2. 统一配置与会话级声音管理

- [x] 2.1 新增 SharedAudioProfile 及默认配置资产，建立六级控制、稳定 cue 目录、用途／场景／绑定说明、单声属性及参数校验；导入旧声音默认值并配置八轨。验证：每个旧用途和新素材都有明确目录项，初始音量／Pitch／空间属性与基线一致；重复 ID、无效距离及缺素材能给出具体诊断，原音频／Importer 不变。
- [x] 2.2 新增唯一 SharedAudioManager 的运行时配置副本、Inspector 调参、源登记和释放能力，提供按 cue 控制音量／静音／基础 Pitch／空间参数及下一次播放使用的新 Clip／Loop。验证：代码与 Inspector 字段可审阅，运行时设置不自动写回资产，注册源首次播放先完成受控路由；视频项屏蔽不适用属性。
- [x] 2.3 在现有 Mixer 暴露 MASTER_Volume，迁移 SharedAudioRouter 为兼容委托入口，保留五路接口及 MUSIC 默认静音。验证：六项 Mixer 参数和分组引用完整，总量／分类增益只应用一次，各 Router 不再写回自己的启动默认值，缺路由不使用直出回退。
- [x] 2.4 实现同会话跨章节／重开沿用调音、场景源注销、重复初始化复用及退出 Play 静态清理。验证：静态生命周期路径覆盖任意章节独立进入、重复 Router、场景卸载和关闭 Domain Reload 的启动条件，旧源不会挂到持久对象或留存旧事件。
- [x] 2.5 实现按 owner／场景范围的临时抑制租约及受暂停控制的淡变，替换缓存旧 volume／mute 后恢复的做法。验证：释放时按当前用户设置重新计算，仅释放自身权限；取消／reset／卸载即时停止所属声音，保留现有 Listener.pause 和输入暂停 owner。

## 3. 既有 SFX、VO 与视频纳管

- [x] 3.1 迁移 StreetAudioFeedback 的脚步／敲门／开门参数与动态门源，集中配置成为参数权威，保留实际位移、贴地判断、门口防重入与走跑倍率。验证：旧字段不再每帧覆盖 source 属性；同门声音按动作可替换但连续敲门不叠播，已有调用方与场景名适配当前 Ch2／Ch3。
- [x] 3.2 按基线迁移 PostOffice 和共享示例已植入声音，包括多素材共源 one-shot 的逐 cue／voice 控制与动态 VO 注册。验证：每个盘点项都有纳管去向；迁移保留原触发及默认参数，已禁用远处脚步不恢复，无素材示例不新增临时声音，Street 不恢复通用说话声。
- [x] 3.3 将 V08 和 PostOffice／其他现有视频动态音源作为外部传输源注册，并迁移导览、视频、菜单等临时抑制恢复点。验证：保留原视频分类与传输控制，只纳管适用音量／静音；世界抑制排除当前视频，暂停／准备／错误／结束清理不回填旧调音。

## 4. 八条新音轨的场景事件接入

- [x] 4.1 接入 Street 与 Sea 单路环境循环，Ch2 从探索就绪开始，Ch3 从信件教学开始并默认 2 秒从零淡入至配置音量 0.25，教学结束后保持同一循环，关闭教学时回退到首次可探索起音；Street 在对应视频时抑制清理，Sea 在 Ch3 分支提交后按配置默认 1.5 秒渐弱至零再停止，原淡黑结束后等待海声淡出完成才派发既有交接，未播放时不额外等待。验证：静态接线涵盖独立入口、跳导览、教程完成、普通查看／便签、暂停、重开与卸载，不侵入 S05／V07 或视频片内声音。
- [x] 4.2 在现有 Ch2 TramMotion 接入 3D 行驶声，观察现有有效状态与真实位移，停止时停声、移动时单路起声。验证：声音锚点跟随车辆，保留路线／车体／避让参数；无锚点、无效路线、暂停与禁用均有局部清理。
- [x] 4.3 在 Ch3 蓝屋 NPC 完整互动结束（对白、回屋、关门并交还控制）后等待 5 秒有效游戏时间，接入本轮一次 Departure PA。验证：取消不安排广播，重复完成通知不重置计时，暂停冻结等待／声音；普通查询／读信／便签不重复起音，不写任何线索／已读／选择标志，重开、禁用、选择提交和场景结束清理旧等待／声音。
- [x] 4.4 从 Chapter3NoteView 实际新增文字状态接入 Write，逐条完成即停声。验证：两张便签共用单路书写反馈，重复 cue、语言刷新、停靠及最终并排比较不另起音，声音长度不改变字幕或文字推进。
- [x] 4.5 在 Ch2／Ch3 现有翻信目标面接受点接入 LetterFlip，比较稳定面与目标面并按动作去重。验证：小拖回原面无音，正→反／反→正各一次，打开／关闭／复位／取消无新音，业务已读和信件归属不变。
- [x] 4.6 将 Ch2／Ch3 实际开门改为 OpenDoor，接入 CloseDoor 的真实关门起点，保留敲门 SFX 和旧开门文件。验证：完整出门／关门／回屋链每次按方向发声，同一开门不叠旧素材；取消、初始化、reset 静默复位，门声位置与原 NPC／门动画时长保持。

## 5. 场景配置与幂等迁移

- [x] 5.1 新增共享配置入口并适配既有 Street／Ch3 配置工具，只迁移目录中缺失的旧默认值，保留作者调参。验证：工具在 Edit 模式对目标写入条件和重复 owner 做预检；两次配置后组件／源／Listener 数量稳定、cue 和参数不回退，失败时列出具体目标且不部分覆盖已有作者数据。
- [x] 5.2 在 Ch2_Dev／Ch3_Dev 保存配置与原锚点引用，按纳管需要最小接线 PostOffice／H1 示例，补齐新增 Unity 文件及目录的必要 .meta。验证：交付场景对象／组件／cue 引用表，逐项闭合盘点清单，无丢失引用、重复源、重复订阅、额外 Listener 或无关 prefab／Package／构建配置改动。

## 6. 用户 Unity Editor 手动验收

- [ ] 6.1 用户在 Unity 6000.3.23f1 分别运行 Ch2／Ch3，逐一调节 Master、AMBIENT、SFX、VO、PA 和单声参数，再执行走跑、敲门与开关门。验收：总量影响全部已播放声音，分类互不误控，单声调整持续有效且不被旧组件覆盖，走跑倍率和空间衰减正确；无声或未交付类别仅核对配置，不伪造试听结果。
- [ ] 6.2 用户完整走一次 Ch2 导览／教程→街道静止→电车靠近／堵停／放行→问路及公寓交信，并在门打开前取消一次。验收：Street 仅探索后单路播放，Tram 来自车身且停驶停声，原脚步／敲门正常，OpenDoor／CloseDoor 各次动作正确且无旧开门叠音，取消无延迟补声，Q1 线索和截图条件不变。
- [ ] 6.3 用户在 Ch2 两封信与 Ch3 蓝屋信上分别小拖、完整双向翻面、松手吸附、关闭、重开与暂停。验收：小拖无声，每次有效翻面一次，暂停不新触发，查看不改业务状态；教程和原手感保持。
- [ ] 6.4 用户独立运行 Ch3，核对信件教学一开始海声即默认 2 秒从零渐强至配置音量 0.25，教学结束不重复起音；再从海声到蓝屋完整互动，核对交还控制后 5 秒才首次广播；另检查取消互动和等待中暂停／重开，再分别通过时间表和售票员两条路径完成两张便签及最终选择。验收：开场与未完成互动无广播，暂停冻结 5 秒等待，重开无旧局补播，广播本轮仅一次且不跳过信息前置，海声可在选择前持续，Write 仅实际写字有声、比较时停止，两个选择仍由用户主动提交且即时锁定，海声提交后默认 1.5 秒平滑渐弱至零，后续交接不截断淡出；暂停接续和重开清理正确。
- [ ] 6.5 用户在环境、脚步、门声、书写和 V08 中分别暂停至少 5 秒，在暂停／视频期间改音量或静音再恢复；在 Ch2→Ch3 的自然结束与开发跳过路径各验证一次。验收：暂停无新声音，恢复不覆盖新调音，视频音画同步且不叠世界环境，同会话设置跨章保持，无旧局源／租约残留或二次加载。
- [ ] 6.6 用户从现有 PostOffice 入口抽查 S01 盖章／纸声、S02／S04 手机与雨声、现有视频及可运行的独立尾声／H1 示例，再重开／退出并重新进入 Play。验收：既有声音默认触发和听感保持且可统一调节，原禁用声音不恢复，V07 原沉默不叠新音轨；新 Play 读取已保存配置，无素材示例无声可完成。
- [ ] 6.7 用户临时清空一个新素材、一个旧素材与一个分类输出，并禁用／重启声音组件，再恢复配置并重复场景配置。验收：故障范围局部静音且诊断可定位，无未受控直出、阻断玩法或 Console 刷屏；恢复无重复源，已调整参数仍保留。临时配置在验收后恢复。
- [ ] 6.8 用户试听 Street／Tram／Sea／Write 循环接缝、Departure 内容、开关门时长与空间听感，保存最终作者参数。验收：记录可接受的响度／衰减／淡变和待修素材问题；将技术接线通过与素材／听感验收分开，不把静态校验视为试听通过。

## 7. 审核交付

- [x] 7.1 交付实际新增／修改文件清单、统一 Inspector 用法、默认资产路径、保存配置与 Play 临时调音的区别，以及旧 cue 迁移覆盖表。验证：清单包含实际 Shared Audio 脚本／Profile／Mixer、场景、门／信／便签／电车接缝、PostOffice／VO／视频及 Editor 工具和必要 .meta；可选文件不冒列为已改，原素材保护情况明确。
- [x] 7.2 汇总静态核对、用户已执行的手动验收和未验证项；保留未执行任务的未勾选状态。验证：明确本 change 的可运行入口／终点、与其他活跃 change 的边界及回退说明，未主动运行 Unity 编译、自动化测试或 Player 构建，不把音轨接入等同于全章或最终声音验收。

## Archive record (2026-11-13)

The user confirmed this change is complete and explicitly approved syncing specs and archiving after being informed that tasks 6.1-6.8 remain unchecked. Those eight manual acceptance items are preserved as unrecorded checks; this archive does not claim that the agent performed them. No Unity Play Mode regression, automated tests, or Player build was run during archive.

Additional user-approved scope in this chat: 31 per-NPC gibberish WAV clips were imported for six Ch2/Ch3 characters, connected to the existing voice.shared / VO route, and checked for resource loading and line mapping. This uses dedicated character clips and does not restore TextingSound.mp3 or the removed generic Street Talking source. The original proposal excluded adding VO; this later explicit request is recorded here as a scope extension.
