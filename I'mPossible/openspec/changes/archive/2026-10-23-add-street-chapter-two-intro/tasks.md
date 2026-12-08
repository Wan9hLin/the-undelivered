## 1. 素材与字幕配置

- [x] 1.1 盘点 Street 初始／重开入口、Q1 初始化、暂停菜单层级、普通 HUD 和场景音源，记录受影响路径与现有本地修改；交付入口／引用清单，对应 S05–S06 压缩叙事与原 Street 行为，不将其他活跃 change 纳入实施。
- [x] 1.2 新增导览配置类型／资源与 `.meta`，显式绑定 p1／p2／p3／p5／p6／p7／p8（跳过 p4）、4.8／4／4／5.6／4.8／5.6／4.8 秒及 1 秒最终淡入；核对七项顺序、重复图不去重、引用 GUID 有效及总时长 34.6 秒。
- [x] 1.3 将 design.md 七段中英文字幕写入既有 `en.json`／`zh.json` 的 `street.intro.ch2.pN` key；静态核对七个 key 一一对应、p4 不参与播放且无 key、p7／p8 换行、中英原值保持及 JSON 可解析。

## 2. 静帧播放所有者

- [x] 2.1 新增 Street 导览控制器及 `.meta`，实现累计时钟、逐图字幕、黑屏停顿、最终淡入、语言切换与单次完成；静态逐段核对时间边界，普通点击／按键不推进，长帧不能触发多个完成。
- [x] 2.2 实现 preparing／playing／revealing／completed 与取消／失败状态，记录有效场景、播放 serial 和 generation；静态核对新局／对象禁用／Scene Reload 使旧回调失效，每次有效 Street 入口从 p1 开始。
- [x] 2.3 将一份输入占用贯穿七段和淡入，记录并恢复导览拥有的光标／场景音源状态；静态核对不覆盖其他占用、正常／取消／失败均释放，退出帧消耗输入，不滥用全局音频暂停。

## 3. Street 入口与暂停接线

- [x] 3.1 在原 Q1 初始化／新局重置后新增明确的导览等待入口，延期 `EnterCurrentSession` 的玩法部分，完成后只恢复一次原入口；核对未读便条不提前打开、不因导览自动已读，包与三信不重复初始化，F5／F6 原型重开也从 p1 开始。
- [x] 3.2 将 Street 输入检查接入 preparing／playing／revealing 阻断，覆盖 E／点击／数字键和绕开 Gate 的分支；静态核对 ESC 仍能到达暂停处理，任务对白、搜索计时和门口状态不在导览中推进。
- [x] 3.3 在 Hub 每帧可见性和 Q1 准星／导航／文字显示中接入导览条件；核对不把暂停菜单藏掉，退出按当前有效任务状态显示，不在 p1–p8 边界恢复 HUD。
- [x] 3.4 对接现有暂停／恢复／重开 Street／返回 PostOffice：冻结导览累计时间与淡入，恢复续播，重开取消旧播放后从 p1 开始；静态核对暂停租约与导览租约独立，保留 Q1-only 演示和完成后 20 秒返回行为。
- [x] 3.5 添加图片／字幕／必要接线验证及异常恢复，错误指出具体资源或字段，释放遮罩后经失败路径恢复原入口一次；静态核对错误不报告正常完成、不每帧重试、不留下永久输入锁。

## 4. 场景交付

- [x] 4.1 通过 Unity Editor 在 `CompactDistrict_dev.unity` 保存导览根、全屏黑底／图片、底部 TMP 字幕、配置与入口引用；非 Play 核对比例适配、暂停菜单高于导览、七图引用、字幕字体、第一帧遮罩及现有 Street 几何／NPC／门碰撞保持，不手改 Scene YAML。

## 5. Unity Editor 手动集成验收

- [x] 5.1 由用户按下文步骤验证正常序列、中英文本、16:9／4:3 图像和字幕、期间输入阻断及最终接回原入口；记录七图顺序、约 34.6 秒、无提前便条／HUD、p3 后直接进入 p5、无缺字／裁切的可观察结果。
- [x] 5.2 由用户在黑屏、回忆图和最终淡入暂停、恢复，并分别在导览与玩法阶段重开、返回 PostOffice 后再进 Street；记录时钟冻结、重播 p1、无旧字幕／遮罩／输入残留，原 Q1 演示返回仍有效。
- [x] 5.3 由用户在临时配置／开发入口验证缺图／缺接线失败恢复与 F5／F6 重播；按当前模式完成原 Q1 信箱／投递，完整模式另核对三信自由顺序未被导览限制；记录实测范围与未验证事项，恢复临时配置，不将源码检查写作 Play 验收。

## 6. 交接说明

- [x] 6.1 更新实施说明，交付实际新增／修改文件清单、字幕 key、图片引用、场景挂载和上述用户手动结果／未验证事项；核对与 proposal 的 S05–S06 差异说明一致，不声称原 H4 或 PostOffice 主线连接已完成。

## 用户手动验收步骤

1. 在 Unity 6000.3.23f1 打开 `Assets/Scenes/CompactDistrict_dev.unity`，点 Play。从第一个可见画面观察 p1→p2→p3→p5→p6→p7→p8；p2 有字幕、p3 后直接进入 p5，p7 明确为回忆，p8 结束后约 1 秒淡入 Street。总播放约 34.6 秒，不计暂停。
2. 导览期间按 WASD、移动鼠标、E、1／2／3 和点击。位置、朝向、任务进度保持，不能查信／敲门，也没有准星、Hub、便条或导航闪露。导览结束后按原入口完成必要便条，再能正常探索。
3. 分别在 p2、p7、淡入中按 ESC，等约十秒后恢复。暂停菜单位于图片上方，计时不继续，恢复不解锁 Street。导览中点重开，观察重新从 p1；正常进入玩法后再重开也必须重播。
4. 导览中返回 PostOffice，确认办公室无残留遮罩／暂停／静音，再直接进入 Street，观察从 p1 开始。此步骤手动切场景，不要求新增 PostOffice→Street 自动连接。
5. 切换现有中英文设置并分别用 16:9、4:3 Game 画幅查看；当前字幕更新但时间不重置，无缺字／超两行／裁切，图片无拉伸。完整看一次后完成 Q1，核对仍须先查信箱、原演示只展示 Q1、结束后仍按既有 20 秒延迟返回。
6. 在临时配置中清空一张图或必需引用再 Play，确认错误可定位且不会锁死；恢复配置。开发模式用既有 F5／F6 重开，确认旧回调没有解锁新导览。若未测完整三信模式，明确标为未验证。

## 预计实施文件清单（供用户审核）

| 类型 | 路径／范围 | 目的 |
| --- | --- | --- |
| 新增 | `Assets/Scripts/CompactDistrict/StreetChapterTwoIntroController.cs`、`StreetChapterTwoIntroDefinition.cs` 及 `.meta` | 七图播放、配置与生命周期 |
| 新增 | `Assets/CompactDistrict/Intro/` 中配置资源和所需目录／资源 `.meta` | 显式图序、时长、文本 key |
| 修改 | `Assets/Scenes/CompactDistrict_dev.unity` | 已保存导览 UI 与接线 |
| 修改 | `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs` | 延期原任务入口、重开接续 |
| 修改 | `Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs` | 播放中暂停、输入阻断与重开取消 |
| 修改 | `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs` | 逐帧导览隐藏条件 |
| 按实际需要修改 | `DistrictDeliveryInspectionController.cs` 等既有 Street 输入消费者 | 仅当原 Gate／Demo 阻断未覆盖输入时补接 |
| 修改 | `Assets/Resources/Localization/en.json`、`zh.json` | 七个新增字幕 key |
| 新增 | `Docs/StreetChapterTwoIntro.md` | 场景挂载、故事映射与手动验收交接 |
| 复用 | `Assets/Resources/PreviewPics/ch2-p1.png`–`ch2-p8.png` 及 `.meta` | 原图保持 |

实际路径可在实现时按项目组织微调，必须记录到最终文件清单；不扩大到 PostOffice、Build Settings 或其他 change。任务不要求代理主动执行 Unity 编译、自动化测试或 Player 构建。

## 用户人工验收确认（2026-10-23）

用户在本次对话明确确认本 change 的人工验收已全部完成并通过（5.1–5.3）；据此将对应任务标记为完成。验收来源为用户确认，Codex 本次仅更新任务记录，未重新运行 Unity 编译、Play Mode、自动化测试或 Player 构建。此前实施记录中的“待用户验收／未验证”描述保留为历史记录，相关人工验收状态以本条确认为准。
