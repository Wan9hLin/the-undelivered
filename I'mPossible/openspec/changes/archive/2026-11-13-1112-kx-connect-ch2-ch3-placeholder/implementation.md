# Ch2 → Ch3 视频接缝交付

当前开发跳过规则（2026-11-13 用户追加确认）：画面始终隐藏 Enter 跳过提示；`StreetChapterThreeHandoffController` Inspector 的 **Allow Development Skip**（`allowDevelopmentSkip`）默认关闭。只有开发者主动开启，且处于 Editor／Development Build 时，主 Enter／小键盘 Enter 才可跳过。下方历史记录中的默认开启和屏幕提示描述由本条覆盖。

## 2026-11-13 更新：接入 V08.mp4（当前行为）

按用户新要求，原 10 秒 Placeholder 已替换为 `Assets/Resources/Video/V08.mp4`。默认通过 `Resources.Load<VideoClip>("Video/V08")` 取得资源，无需手动重新挂场景。`StreetChapterThreeHandoffController` 的 `videoClip` 可保存 Inspector 覆盖；`presentationFont` 兼容原 `placeholderFont` 序列化名，继续用于开发提示与加载界面。

当前流程为：真实双任务完成 → 原有效等待／淡黑 → 准备并完整播放 V08 → 视频自然结束或有效开发 Enter → 原同局 Ch3 入口。移除原占位标题与十秒计时，以播放器实际结束事件推进。画面用 RenderTexture／RawImage 保持素材宽高比，视频音轨使用独立 AudioSource 并沿用现有 VO 总线；街区静音明确排除这些音源。

静态读取 MP4 容器信息：1920×1080，约 31.278 秒，一条视频轨和一条音轨。修改后的 C# 在普通发行及 Editor／Development Build 两种预处理条件下均通过 Roslyn 语法解析，OpenSpec 严格校验通过；这些检查不包含 Unity 类型绑定、实际解码或播放验证。

Tab 暂停同时暂停视频和音轨，恢复后继续原位置；视频准备与解码停滞的超时只累计有效未暂停时间。自然结束／Enter 仍使用同一单次交接，资源缺失或解码失败走可恢复诊断，不回退十秒黑卡。取消、重开、离场时解绑播放器事件并释放音轨／RenderTexture。

本轮运行代码只修改 `Assets/Scripts/CompactDistrict/StreetChapterThreeHandoffController.cs`，Ch3 加载器、Scene、Prefab、视频文件及其导入设置保持不变；同步当前 change 的 proposal、design、两份 specs、tasks 和本说明。未主动执行 Unity 项目编译、Play 自动化测试或构建；视频实际画面、声音、暂停恢复和自然结束／Enter 进入 Ch3 仍待用户在 Editor 验收。

以下保留 **2026-11-12 十秒占位阶段的历史交付记录**；其中占位时长、字段与素材缺口描述已由上述 2026-11-13 更新覆盖。

---

日期：2026-11-12。Unity：6000.3.23f1。实施完成，Unity Editor 手动验收待用户执行。

## 运行入口与行为

正常运行 `Assets/Scenes/Ch2_Dev.unity`，按现有任务合同完成 Q1／RoseBadge，完成顺序不限。确认最后成功提示后，沿用原 5 秒有效等待及约 0.6 秒淡黑，显示黑底 `S07 / V08`、`Placeholder`。

占位可见后默认计 10 秒有效时间；Tab 暂停时停止计时，恢复后接续。Editor／Development Build 显示 `Enter to skip`，主 Enter 和小键盘 Enter 的新按下均可跳过；开始前按住、暂停输入、恢复当帧和连按不会重复交接。普通发行条件禁用该开发接口。

自然到时与有效跳过共用唯一完成入口，自动加载 `Assets/Scenes/Ch3_Dev.unity`。目标复用已有 Player／Camera、蓝屋信与章节组件；正式同局进入不调用全局新局方法，只清理蓝屋调查、岛屿线索和本章最终选择。既有 Ch3 读信教程配置继续由现有 Foundation 管理，本接缝不增加另一套取信／读信／确认流程。场景激活且 Foundation／Player 引用就绪后才发布 S08 到达，旧 S08／S10 数据不映射成新选择。

## 挂载与 Inspector

Q1 的 `Awake` 优先使用序列化 `chapterThreeHandoff`，其次取得同物体上的 `StreetChapterThreeHandoffController`，都不存在时在 Q1Controller 本物体运行时添加一个。沿用 Ch3 FerryCostNote 安装最终选择组件的既有模式，不需要用户手动挂载，也不会在每次进度通知时再创建组件。

如需在编辑状态保存自定义配置，脚本被 Unity 正常导入后，可在 Q1Controller 添加 `StreetChapterThreeHandoffController`；Q1 会自动取得它，已有配置不会被默认值覆盖。字段：

| 字段 | 默认／用途 |
| --- | --- |
| `placeholderSeconds` | 10 秒，仅占位有效播放时长 |
| `allowDevelopmentSkip` | true，仍受 Editor／Development Build 条件限制 |
| `chapterThreeScenePath` | `Assets/Scenes/Ch3_Dev.unity` |
| `placeholderFont` | 可不填；正式调用取 Q1 已有成功提示／交互提示的 TMP 字体 |
| `owner` | 正式开始时绑定当前场景 Q1，不查找其他场景对象 |
| `state`／`diagnostic` | 当前播放状态及配置诊断 |

`RequestDevelopmentSkip()` 为开发接口，与自然结束汇入同一个状态受控的加载入口。旧 `Show Ending` 仅控制旧十图的显式预览，关闭该选项不会关闭正式 S07 占位。

## 文件清单

新增：

- `Assets/Scripts/CompactDistrict/StreetChapterThreeHandoffController.cs` 及 `.meta`：占位 UI、计时、开发跳过、源场景输入／声音所有权与取消。
- `Assets/Scripts/Chapter3/Chapter3StreetEntry.cs` 及 `.meta`：跨卸载的单次加载、同局请求消费、目标初始化／到达核对与恢复。
- 本交付说明 `implementation.md`。

修改：

- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`：运行时取得组件，在原淡黑终点调用正式占位，加入输入／HUD／清理边界。
- `Assets/Scripts/CompactDistrict/CompactDistrictDemoController.cs`：占位输入仲裁、接受加载后的菜单锁与失败释放；旧十图选项说明。
- `Assets/Scripts/Chapter3/Chapter3Foundation.cs`：同局请求初始化、到达诊断、Enter 松开与重开恢复；保留现有教程、暂停与世界引用。
- 本 change 的 `tasks.md`：实施／交付任务完成记录，手动验收任务仍未勾选。

Scene／Prefab／资源／配置：**本次均未保存或修改**。Ch2_Dev、Ch3_Dev、EditorBuildSettings 与实施前本地快照的 SHA-256 一致；不改作者摆放、序列化引用、旧十图、字体、音频、视频、Package 或 ProjectVersion。所有已有本地修改保留。

## 生命周期与恢复

- 就绪事件不直接播放；最后提示、5 秒有效等待和淡黑仍由原 Q1 出口管理。
- 播放时租用同一个 PlayerControlGate，源场景声音以保存的 mute 值恢复；HUD 由已有 Q1 呈现管理。暂停菜单仍在占位之上。
- 播放期重开／reset／禁用取消计时并释放本段租约，后续没有计时协程回调；同局代次检查阻止过期完成。
- 到时／Enter 先领取 Loading 状态，再锁源菜单并提交一次异步加载。加载被接受后不声称可以撤销；源场景正常卸载只清理源对象，持久加载承载负责到达与失败恢复。
- 加载前配置错误会恢复源控制并打开现有暂停菜单，保留真实投递结果；可离场，或通过原开发重开接口恢复。目标入口错误使用 Ch3 现有诊断／重开界面；若目标根本没有 Foundation，则复用共用暂停菜单外观，Resume 返回源场景，Quit 离开。
- `1109-kx-ch3-chapter-handoff` 后续须复用本唯一出口／入口，不再次安装 S07 接收器，不因本次完成自动勾选其 PostOffice 全链路或正式媒体验收。

## 已做核对与未验证事项

已做：阅读并比对原出口／通知、控制门、暂停菜单、Ch3 调查与选择初始化的调用链；核对当前运行时场景列表已有 Ch3_Dev；静态审阅自然／Enter 共用加载位置、发行条件、代次与清理分支；比对上述三个 Scene／配置文件哈希；核对 OpenSpec 结构及 Perforce 开单。用当前 Editor 附带的 Roslyn 仅解析五份新增／修改 C# 源文件，在普通发行和 Editor／Development Build 两种预处理条件下均为 0 个语法错误；这是语法解析，不包含项目编译、类型／程序集绑定或运行验证。

未做：未主动执行 Unity 脚本编译、进入 Play 验收、自动化测试或 Player 构建。开始实施时 Editor 正处于 Ch2 Play，已退出 Play 以避免修改运行中的章节；留在 Ch2 编辑场景。新增脚本须经 Unity 正常导入后再开始下一次试玩，本说明不宣称已通过编译或运行。

请按 `tasks.md` 第 2 节手动验收：两种任务顺序 × 自然／Enter 四种组合、暂停冻结、主／小键盘 Enter／长按、占位重开与无效配置、Ch3 同局状态和独立开发／旧预览隔离。结果尚未收到，2.1–2.5 保持未完成。

素材缺口：正式 V08 蒙太奇、蓝屋信与便签特写、正式音轨和最终片长尚未交付；10 秒黑底卡仅验证临时接缝。本次未验证或重写 Ch3 → PostOffice 联合结局。
