## 1. 共用教学与检查生命周期

- [x] 1.1 整理两章共用的教学阶段、指定信件序列、居中／停靠布局及 Next 显隐，复用当前 Hub 动画；静态核对 Ch2 配置两封、Ch3 配置一封，且仅 ReadyNext 可以显示 Next。
- [x] 1.2 为两章现有读信控制器补充成功打开、玩家主动关闭与系统取消的区分，保留原信件实例及翻面／收起行为；核对切换、失败、重开、禁用及离场都不能作为练习完成通知。
- [x] 1.3 接入限于当前教学与指定信件的输入授权，兼容教学自有租约及可用鼠标；核对不全局放开普通查看资格，不释放暂停、剧情、错误或切场景的其他输入占用。
- [x] 1.4 实现新按键与点击释放门槛，关闭最后一封的输入不能确认刚出现的 Next；核对同次输入只推进一次、错序编号不触发信件切换、Next／停靠不接收读信操作。

## 2. Ch2 双封教学

- [x] 2.1 tut 开启时接入现有导览后的 Hub 开场：Next 初始隐藏，依次按 1 打开／关闭、按 2 打开／关闭，再显示 Next；静态核对教学分支进入探索的原完成回调仅由 Next 停靠结束调用一次，教学不写业务进度。
- [x] 2.2 调整 Ch2 Hub 显隐，使两章教学／普通检查时 Hub 约 0.25 秒平滑淡出、收起后从当前透明度平滑淡入，保留居中／角落布局；核对同一份保存 UI 被复用且不拦截信封拖动或信外点击。
- [x] 2.3 保留教学全程的世界输入锁与 Tab 菜单，接入取消及本次入口有效性；核对 tut 开启时重开从按 1 重新开始，暂停后回原步骤，洗衣店提醒仍由实际 Next 确认起算；关闭分支不伪造 Next 确认事件。

- [x] 2.4 在 Ch2 的 Q1DeliveryController 增加独立序列化 tut 开关，默认 true，在进入／显式重开时读取；关闭时于现有开场结束后直接恢复探索和角落 Hub，不居中、不显示 Next／停靠、不等待教学专用引用。核对与开场媒体设置、Ch3 tut 及已移除 Demo 模式互不联动。

## 3. Ch3 单封教学与开关

- [x] 3.1 在 Chapter3Foundation 加入序列化 tut 开关，默认 true，于进入／显式重开读取，并为教学 Next 使用独立引用；核对默认值、重开分派及暂停菜单 continueButton 未被复用。
- [x] 3.2 将 Ch3 单卡 Hub 与蓝屋信接入相同教学：按 1 真实打开并关闭后出现 Next，点击停靠后才开放探索；核对只配置蓝屋信，不等待 2，不写 DeliveryTaskId 或调查／结局状态。
- [x] 3.3 实现 tut 关闭时直接走既有探索、角落 Hub 和普通读信，及开启时的暂停／重开／离场清理；核对 tut 关闭不等待教学专用 UI，所有旧 generation 回调失效且 Ch2 会话保持。

## 4. 移除 Q1-only Demo

- [x] 4.1 移除单任务配置、Hub 隐藏 Q2 与原 5＋5 秒收尾订阅／计时，保留现有控制组件身份及 Tab 暂停、媒体开关和独立预览；用文本搜索核对不再有有效 DemoEnabled／EnabledFor／SetDemoOnlyQ1 调用或旧计时分支。
- [x] 4.2 清理 Q1、Q2 与双任务交接中单任务条件，统一原完整模式分支；静态核对 Q1 离开交谈范围才回屋、Q2 仍按自身资格开放、S07 仍须两项真实完成，未修改任务线索与故事内容。
- [x] 4.3 更新引用旧模式字段的场景配置工具及必要保存数据；核对不再读取已删除字段、无重新启用 Q1-only 的 Inspector 选项，重复配置不会创建第二份 Hub 或教学。

## 5. Scene 与本地化

- [x] 5.1 保存 Ch2_Dev 的默认勾选 tut、教学提示／Next／两封检查绑定，以及 Ch3_Dev 的单封教学引用、独立 Next 和默认勾选 tut；核对新增辅助脚本所需 meta 与场景引用齐备，玩家、NPC、房屋和原信封材质保持原设置。
- [x] 5.2 补充 EN／ZH 教学按键提示并沿用原检查提示和 Next 文案；核对 1／2 随步骤显示、Ch3 只显示 1、文本不新增地址或剧情信息，保存重开后布局及绑定保留。

## 6. Unity Editor 手动验收（由用户执行，记录实际结果）

- [x] 6.1 保持 Ch2 tut 默认勾选，运行 Ch2_Dev，从现有开场到 Hub：观察 Next 隐藏；先按 2 应无效；按 1 打开，试按 2 应不切换，收起后提示 2；按 2 打开时 Next 仍隐藏，收起才出现。两封均不翻面也应通过；Hub 保留居中布局，读信平滑淡出、收起后淡入，WASD／环顾／E 无效。
- [x] 6.2 分别用同数字键与信外点击关闭教学信封，长按数字键、连续点击及在最后一封关闭时按住鼠标；应无重复步骤或自动 Next。新点击 Next 后只执行一次平滑停靠，到位才探索；普通 1／2 查看恢复原切换与 Hub 隐藏行为。
- [x] 6.3 运行 Ch3_Dev，确认控制脚本 tut 默认勾选，走按 1 打开／关闭 → Next → 停靠；检查期间居中 Hub 平滑淡出，收起后平滑恢复，2／3／4 不推进。取消 tut 后重新进入／重开，应直接探索、无教学或 Next，普通读信仍可用；恢复勾选后新入口重新教学。
- [x] 6.4 在两章等待打开、信封拖动／吸附、等待 Next 与停靠阶段各暂停／继续；应恢复同一步骤或进度，菜单点击不穿透。中途重开／禁用／离场时旧信件归还隐藏、旧回调不完成，重新进入时 tut 开则从本章首步开始，关则直接探索；缺失当前信件或教学引用有具体诊断且不假记完成，菜单恢复仍可用。
- [x] 6.5 在 EN／ZH、1280×720、1920×1080、1024×768 检查两章 Hub、信封、当前提示及 Next；应完整可读，打开信件时 Hub 平滑淡出、收起后平滑淡入，快速开关不闪回、不截获信封输入，保存重开后相同角落布局和 Ch3 开关值保留。
- [x] 6.6 Ch2 教学后分别走 Q1→Q2 与 Q2→Q1，确认两项都可用且任务结果独立；仅完成 Q1 后等待超过旧 10 秒不自动暂停，离开范围按原完整规则回屋，只有两项真实完成才通知出口。核对 Tab 暂停、开发开场跳过及已有结尾预览仍有效，tut 开启时跳过开场不跳过教学，tut 关闭时也不会反过来跳过开场媒体。
- [x] 6.7 若当前章节接缝已接通，从 Ch2 连续到 Ch3 检查 tut 开／关两态：同一到达入口分别先单封教学或直接探索，不重复切场景，Ch2 结果和信件身份不变；蓝屋九句对话与渡轮信息仍需真实交互才推进。若接缝未实施，明确记录连续路径未验证，不据此勾选。

- [x] 6.8 在 Ch2 控制脚本核对 tut 默认勾选，取消后进入及重开：现有开场媒体仍按原配置播放，结束后直接探索、显示普通角落 Hub，无居中教学／Next／停靠，1／2 正常读信、双任务均可用。恢复勾选后新入口从第一封教学开始；组合切换 Ch2／Ch3 两个 tut，确认各自独立。

## 7. 交付审核

- [x] 7.1 提供实际改动文件清单，按脚本、两章 Scene／UI、本地化及新增 meta 列出，并说明与设计文档的已批准差异及与章节接缝 change 的衔接；核对不包含无关文档、Package、构建配置或场景摆放变更。
- [x] 7.2 提供上述手动步骤、实际用户验证结果与未验证事项；未执行的项目保持未完成；仅在明确授权后记录实际编译结果，不宣称未执行的自动化测试或构建，交由用户审核和提交。


## 8. 本次实施交付记录（2026-11-12）

- 已完成代码与场景接入；任务 6.1–6.8 均未执行，保持未勾选，等待用户在 Unity Editor 手动验收。没有进入 Play，没有运行 EditMode／PlayMode 自动化测试或 Player 构建。
- 用户明确授权本次脚本刷新／Unity 编译；Unity CLI recompile_status 返回 completed、failed=false、errors=[]。这只证明本次编译通过，不等于教学或跨章流程已运行验收。
- 两章 tut 默认值均在场景保存为 true。Ch2 双封、Ch3 单封；Ch3 教学 Next 使用独立引用，不复用暂停菜单按钮。两章教学提示、Next 与真实信件查看绑定均已检查。
- 呈现决定已于 2026-11-13 更新：检查时 Hub 约 0.25 秒平滑淡出、收起后淡入，保留居中／角落布局并取消 Canvas 层级临时切换。快速开关、具体可读性及暂停／画幅表现仍待 6.4／6.5 手动验收。
- 对照本批修改前记录，两个场景 34,541 个非 UI Transform 的本地位置、旋转、缩放完全一致；每个场景各有一个 EventSystem。未生成新信封、材质、Prefab、脚本文件或 meta。
- Q1-only 配置和调用已从运行脚本及直接引用它的配置工具中移除；两章保存场景中无 demoEnabled／demoOnlyQ1 字段。原媒体开关、开发预览与 Tab 暂停实现保留。
- 编辑器恢复到原先单独打开的 Ch3_Dev，未提交 Perforce 改动。检查前已有本地修改保存在 Library/CodexInstructionTutorialBaseline_20261112 作为本批对照；此目录不作为正式工程资源交付。

实际修改的工程文件（均为 Perforce edit）：

| 类别 | 文件 |
| --- | --- |
| 共用教学／Ch2 Hub | `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs` |
| Ch2 信封检查 | `Assets/Scripts/CompactDistrict/DistrictStampedLetterInspectionController.cs` |
| Ch2 tut 与入口／Q1 | `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs` |
| 暂停／开发呈现与模式移除 | `Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs` |
| Q2 模式分支清理 | `Assets/Scripts/CompactDistrict/Q2DeliveryController.cs` |
| 双任务出口分支清理 | `Assets/Scripts/CompactDistrict/DistrictDeliveryHandoff.cs` |
| Ch3 tut 与生命周期 | `Assets/Scripts/Chapter3/Chapter3Foundation.cs` |
| Ch3 信封检查／Hub | `Assets/Scripts/Chapter3/Chapter3LetterInspection.cs` |
| 双任务配置工具 | `Assets/Editor/CompactDistrict/ChapterTwo1026SceneSetup.cs` |
| Ch2 保存 UI 与默认值 | `Assets/Scenes/Ch2_Dev.unity` |
| Ch3 保存 UI 与默认值 | `Assets/Scenes/Ch3_Dev.unity` |
| 英文／中文教学文本 | `Assets/Resources/Localization/en.json`、`Assets/Resources/Localization/zh.json` |

本 change 的 tasks、design、两份 Hub 相关 delta spec 同步记录了实现状态与用户确认；它们沿用原 pending add 状态。其他 proposal 和 specs 没有在 apply 阶段增加实现范围。与主设计的差异仍为已批准的默认教学、tut 可关闭及 Q1-only 移除；Ch2→Ch3 接缝的到达行为由原 change 负责，进入 Ch3 后由本章 tut 分派。完整连续运行尚未验证。


2026-11-13 平滑显隐补充：本轮仅修改共用 Hub 渐变及两章读信接入这三份现有脚本，无 Scene／Prefab／材质变更。约 0.25 秒 SmoothStep 淡出／淡入，快速开关从当前 alpha 反向过渡。已完成静态核对及 OpenSpec 严格校验；本轮未重新编译或进入 Play，先前的编译结果不作为本次渐变修改的运行验证。6.1–6.8 仍待用户手动验收。


## 用户验收确认与归档准备（2026-11-13）

- 用户在本次对话明确确认本 change 已测试完毕，可以 archive；据此将手动验收任务 6.1–6.8 标记完成。验收依据为用户确认，Codex 本轮未重新进入 Play、运行编译、自动化测试或 Player 构建。
- 上文“待验收／未执行”的说明保留为当时的历史记录；本次用户确认更新当前验收状态。
- 保留已批准的默认教学、两章独立 tut 开关、Hub 约 0.25 秒平滑显隐及 Q1-only 移除决定；Ch2 → Ch3 视频接缝由同批归档的接缝 change 负责。
