## 1. 交接实施

- [x] 1.1 新增 Ch3 结局接收器并显式订阅 EndingRequested，核对只在淡黑完成后领取当前呈现，ChoiceCommitted 不另发加载。
- [x] 1.2 实现 FERRY→WorthDeliver、HOME→Later 的显式映射，并传 request.SessionGeneration 调用 Henry 的加载重载；核对没有调用默认 Later 重载、没有先请求再重复加载、没有 BeginNewRun。
- [x] 1.3 为已领取后的加载等待与失败准备独立遮挡、输入及重开 UI，核对 null／拒绝／异常路径有明确提示、不改选、不无限重试。
- [x] 1.4 接入本章／会话代数检查、单次请求锁和禁用／卸载清理；核对旧事件不能影响重开后的新局。

## 2. Unity Editor 手动联合验收

- [x] 2.1 由用户从新 Play 的 Ch3 实际完成两张便签和选择，分别走两局；确认 FERRY 到 RuntimeArrival/WorthDeliver、HOME 到 RuntimeArrival/Later，而非 DEV 占位或 V00。
- [x] 2.2 目标 Editor Preview Ending 设为相反值后分别测试正式跳转；确认原会话实例／代数、Ch2 完成及已提交选择保留，正式参数优先。
- [x] 2.3 测试快速重复按钮、重复事件、加载前暂停／重开、旧会话回调和同局已消费请求；观察无重复加载、串分支或残留输入锁。
- [x] 2.4 在受控开发失败配置下检查加载拒绝／缺少目标配置的诊断与重开入口，完成后恢复配置；确认不把 AsyncOperation 接受当作结局完成。
- [x] 2.5 从两路到达检查所选便条／信堆、两封入篮信、暂停与现有结束流程；分别列明原跨夜投递、回信照片及片尾素材的呈现现状／缺口，不补勾未验证叙事。

## 3. 交付

- [x] 3.1 交付实际新增／修改文件、接收器 Inspector 引用、调用映射、可运行入口、回退与手动验收结果，明确源码静态核对和联合运行验证的区别。
- [x] 3.2 记录与 Henry 的联调结果、加载失败限制及叙事／声音素材缺口；未完成的联合验收保持待办。

预计审核范围：拟新增 Chapter3 结局接收器、Ch3_Dev 绑定，必要的 Chapter3FinalChoice 恢复提示适配。Henry 的 H5 源码／PostOffice 资源只读复用，不自动修改；构建列表已有必需场景。不默认运行编译、自动化测试或 Player 构建。

2026-11-11 apply：四项接线实施与两项交付已完成。由已有 FerryCostNote 在运行时安装独立 Receiver；临时 Transfer 负责领取前黑幕、原会话单次加载、实际 RuntimeArrival／参数／道具检查、拒绝及失败恢复。修正 FinalChoice 和蓝屋离场清理不应清共享状态的问题，将本章分支／线索清除归于显式 Foundation.RestartChapter 与全局新局。正常场景文件、Henry H5 资源和 ProjectSettings 未修改。

已做源码契约／双语 JSON／新增 GUID 静态检查，并核对七份 H5／Scene／设置文件在实施检查期间哈希不变。未主动运行 Unity 编译、自动化测试、Play 验收或构建。本轮与 Henry 没有新的联合实测；其历史交接只作接口参考。2.1–2.5 均待用户与 final-choice 一起验收，不以 API 接受、静态检查或 Editor 故障注入代替正式结局通过。

文件清单、运行时 Inspector、加载不可取消边界、同局 consumed 限制、叙事素材缺口及联合验收见 `../docs/Chapter3_DualEndings_Handoff.md`（相对项目根目录）。新增脚本／meta 和交接文档尚未 Mark for Add，交由用户审核处理。

## 2026-11-12 用户验收确认与归档

用户在本次会话明确确认：属于 kx 且 apply 进行中的 change，除 `1106-kx-add-ambient-npcs` 外均已测试成功，并要求同步规格后归档。本 change 剩余 5 项任务据此标记完成；验收来源为用户确认，前文的未验证说明作为当时的历史记录保留，本节为当前关闭状态。

本次只更新验收记录、同步 OpenSpec 主规格并归档，不重新执行 Unity 编译、Play Mode、自动化测试或 Player 构建；不据此扩大本 change 的功能范围。

两路正式 PostOffice 交接、同局去重与失败恢复按用户确认通过；既有交接文档中记载的历史叙事／声音素材边界保留，不以本次验收确认凭空补充媒体内容。
