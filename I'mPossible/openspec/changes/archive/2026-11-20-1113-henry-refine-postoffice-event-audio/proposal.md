# Proposal

## Why

邮局已有同事交谈／离场、主管走近、开包和桌钟演出，但缺少对应的现场声音；Henry现已交付开关门和S10秒针录音。补齐与实际动作同步的声音，让这些演出更自然，同时保持已验收的镜头、交互和节奏。

2026-11-16追加周二首亮连续人声：复用已绑定S04_CoworkerMurmur.wav，将起点从11.2秒前移至周二第8秒，黑幕内预播，亮场已有声音并连续循环至原14.7秒离场边界。动画起点由独立gameplay change修正，本声音批次不改镜头、录音、混音或场景。

## What Changes

- **S04周二**：原批次筛选远处交谈素材，现已绑定S04_CoworkerMurmur.wav；新增批次在第8秒黑幕内起播、首亮即有声音并循环至14.7秒。缺少合适素材时保留空引用的原回退规则仍保留。开门使用`Assets/PostOffice/Sound/SFX_DOOR_OPEN.wav`，关门使用`CloseDoor.wav`；两位NPC分别使用`SFX_S01_DISTANT_FOOTSTEPS.wav`作为首选行走素材，只随各自实际离场动作发声。
- **S06**：主管近处走到桌前时，首选`SFX_PLAYER-WALK.wav`作为定位脚步，到位即停，当前脚步音量由1.00微调为0.70；为Emilia包盖打开筛选／加工贴合挎包的声音，有效开包只播放一次。收齐三封信后实际自动开门时，用原`SFX_DOOR_OPEN.wav`播放一次独立门声，复位不响。
- **S10**：把`S10Clock.wav`接入现有桌钟秒针音源，在同事首句开始时首次响起，延续至原尾声收束；同事走近首选`SFX_PLAYER-WALK.wav`，两种现存结局版本共用。
- 新声音沿用现有SFX／AMBIENT分路，支持独立音量和定位；暂停冻结，阶段退出、视频、Restart和卸载清理，配置可重复执行。已关闭的随机远处脚步环境源保持关闭。
- 本次只优化声音，不增加对白内容、提示、音乐、路线或新的操作，不改变S04的49秒、S06的Next流程、S10的自动分信／镜头／致谢返回。

### 依据与范围差异

路径以项目根目录为参照；本轮只读取文档，不回写设计或开发计划。

| 场景 | 已查阅依据 | 本轮采用的现行边界 |
| --- | --- | --- |
| S04 | `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §3／S04；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md`的H3及11月3–4日记录；`../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md`／S04 | 文档旧35秒手动分信／可能错过事件已由用户批准的49秒自动蒙太奇覆盖；在现行周二动作上加声，不恢复旧玩法。 |
| S06 | 游戏设计§4／S06；DevPlan的H4及主管Next记录；`04b_scenes_ch2.zh-CN.md`／S06 | 沿用已交付的近处主管、闭门、Next对白及推车开包收三封信；不恢复钥匙／储物柜，不更改Ch2_Dev入口。 |
| S10 | 游戏设计§1及当前第三章范围；DevPlan的11月10日独立H5归档记录；`04c_scenes_ch3_epilogue.zh-CN.md`／当前范围与文末历史S10 | 最新设计已将共同S10移出新主线；本轮按Henry明确要求，补音到保留的独立Later／WorthDeliver S10，不将其接回新版结局，也不替Kx完成联调。桌钟取代旧稿挂钟的现行约定保持。 |

### 原propose的素材候选

以下为2026-11-13最初propose时的候选记录；随后实际选用／输出记录见tasks第8–11节和Docs/PostOfficeEventAudio.md。当时只核对来源页面，尚未下载、试听或导入。开包首选候选为spidervis的[bag_open.wav](https://freesound.org/people/spidervis/sounds/406130/)；低声交谈候选为o_ciz的[Hallway_1](https://freesound.org/people/o_ciz/sounds/475647/)。两页标注CC0。实施时仍需确认声音适合当前包盖／两位同事，记录作者、来源、许可及裁剪；不合适的交谈声留空，不编造台词。开包声未取得可用素材时，其制作／听感任务保留待办，不以空引用冒充完成。

## Capabilities

### New Capabilities

无；复用现有邮局能力。

### Modified Capabilities

- `postoffice-chapter-one-flow`：周二同事交谈、定位脚步与开关门事件音，修订原同事规则中“不增加新声音”的限制，并定义本批声音的暂停／清理；追加周二首亮前起播并连续循环的约束。
- `postoffice-chapter-two-entry`：主管走近脚步、有效开包的单次动作声，保持既有主管／包玩法。
- `postoffice-s10-epilogue`：用已交付录音落实首句起播的桌钟秒针，增加同事走近脚步，保持独立双版本及原收尾。

## Impact

- 后续实施预计涉及`PostOfficeWeekCoworkers`、`PostOfficeS06Controller`、`PostOfficeS10Coworker`及必要的专用声音组件、现有Editor配置工具和PostOffice场景音源引用；原模型、Transform、动画、镜头与播放片源保持。
- 现有五份WAV及其Importer保持；需要裁步点、淡化或单声道副本时创建派生资源，记录来源，不覆盖原录音。新增候选音频与说明留到apply阶段处理。
- 复用`SharedAudioRouter`，不新增Mixer、Package或全局音频设置；Unity版本保持`6000.3.23f1`。既有随机环境脚步、玩家行走声音及其他日期声音各守原用途。
- 提供按批次的Editor手动验收与文件审核清单。此propose只生成规划，不修改代码／场景／音频，不运行Unity编译、自动测试或Player构建；后续需要代理执行编译／Play时另获授权。

### 2026-11-16追加批次

- 原17项和9项完成历史保留，新增实现／专项验收两项；1.1–1.3与5.1–5.5原8项整体待办不在本批推进，S06／S10保持。
- 预计仅修改PostOfficeS04EventAudio.cs与Docs/PostOfficeEventAudio.md，消费gameplay提供的周二交谈起点。原镜头、离场、门／脚步及49秒保持，无需改场景、素材、Editor配置工具或音量／距离参数。
- 现有4秒人声录音已绑定且loop=true，静态检查未发现连续静音段；运行时首亮实际输出／循环衔接与主观听感仍须后续apply验证。用户已授权编译／专项Play及试听录制，不保存场景、不构建Player。

## 2026-11-18 游戏内三段演出补入 Premiere 声音

以队友交付的 `CH_1_Sound.zip` 和 `Sound.prproj` 为依据，读出三段主序列的剪辑时间、素材裁切和淡化。正式 V01 加 14 条对白、一段配乐和片尾短音效，Anim01 加一段配乐，V02 加 11 条对白。28 个选定 WAV 均随包交付。

各参考画面的原声轨留作对照。正式场景继续播放 Unity 现有的环境、脚步、桌面动作与门声。接入沿用三条 Timeline 的播放、暂停和开发跳过，由现有 VO、MUSIC 和 SFX 总线管理新素材。保留前 19 项验收历史。
