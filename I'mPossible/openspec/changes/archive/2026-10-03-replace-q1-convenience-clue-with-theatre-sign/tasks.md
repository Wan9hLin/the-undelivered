## 1. 绑定和便利店依赖替换

- [x] 1.1 盘点 Q1 脚本、Editor 消费方及 Scene/Prefab 旧字段引用，明确实际修改清单和当前本地修改；验收：记录所有便利店专用引用，确认本次不需要移动／生成告示牌或替用户保存场景，受管待改文件写入前已确认 checkout。
- [x] 1.2 新增默认 null 的 Theatre Sign Collider 序列化字段、清晰 Tooltip，移除旧便利店字段、初始化必填检查及目标注册；验收：静态检查无旧便利店必填／交互消费和旧 Collider 自动迁移映射，新字段未绑定不阻止必要 Q1 初始化。
- [x] 1.3 只对用户 Assign 的有效场景非 Trigger Collider 注册 Theatre 交互目标，处理重复启用与清理；验收：用户牌、Collider 和材质不被销毁或移动，缺失／禁用／Trigger 不产生替代物、旧便利店回退或重复 target。
- [x] 1.4 将搜索中心位置来源改为有效告示牌与信箱中点，缺牌时采用信箱／既有公寓门位置；验收：静态路径无 convenienceEntrance Renderer 访问，半径沿用既有配置且缺牌不会空引用。

## 2. 告示牌内容与阅读

- [x] 2.1 在 EN/ZH JSON 新增标题、历史正文和老放映员备注三个专用键，采用 design.md 的原因中立草稿；验收：两语言键齐全且 JSON 可解析，无具体年份、灾害原因、伤亡、302 或联系方式，旧 K1 标牌文本不被替换成长文。
- [x] 2.2 复用 Q1 E 目标检测、检查代理和输入占用，呈现独立标题／正文／较小备注；验收：源码走既有近距离和遮挡机制，三个字段随语言变化刷新，正常关闭恢复控制并只设置辅助 FLAG_Q1_SAW_LOGO。
- [x] 2.3 补齐阅读中重开／禁用的检查代理、输入及旧回调清理；验收：静态核对生命周期与会话检查，信箱标志、两张 CAP、老人投递和自由排序契约未新增告示牌前置或完成事件。

## 3. 手动挂载与交付

- [x] 3.1 交付可复现的手动挂载说明：在非 Play 状态为剧院内现有告示牌配置启用、非 Trigger、贴合牌面的 Collider，将其 Assign 到现有 Q1 Controller 的 Theatre Sign Collider；验收：说明明确字段可留空、无需额外模型自动生成、牌与信箱应在同一搜索片区，首次交付字段仍为空。
- [x] 3.2 交付以下 Unity Editor 手动验收步骤及预期结果，并明确哪些由用户尚待执行；验收：不把仅源码检查声称为 Play 验收，不主动运行 Unity 编译、自动化测试或 Player 构建。
  - 未 Assign 告示牌启动：Q1 能进入搜索；便利店没有旧阅读提示或交互；直接查信箱并敲门可完成。
  - 用户 Assign 后启动：走近、对准、按 E 才打开阅读；远处、偏离视线、墙后按 E 不打开；原牌位置不变。
  - EN/ZH 阅读：标题、正文和小备注均可读且无裁切；点击／Esc 关闭后移动、视角恢复；只读牌不会解锁 302。
  - 跳过告示牌和老板：有效信箱检查后仍显示 302 标记；完成老人投递，两张既有回忆图仍按原规则保存。
  - Collider 为空、禁用、对象未激活、Trigger：仅该辅助交互停用，没有替代牌和便利店回退；主流程可继续。
  - 阅读期间重开／禁用再启用：无残留输入锁、提示或重复目标，用户物件保留，新局重新要求查信箱。
  - 有牌／无牌两种配置：搜索圈位置合理，无旧便利店位置依赖；三信 Hub 和 Q2/Q3 各自入口不被此次修改影响。
- [x] 3.3 提供最终实际修改文件清单、用户 Assign 步骤和未验证项；验收：清单覆盖 Q1 脚本、两份本地化与必要的新增文档（有则含 meta），若实际修改 Scene/Prefab 明确列出路径和原因，未触及 H3、主设计文档或开发计划。

## 4. 本次实施与手动挂载交接（2026-10-03）

实施文件：
- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`：移除便利店三处字段及其初始化、目标注册、搜索中心依赖；新增可选 theatreSignCollider、精确命中该 Collider 的阅读、正文与小备注组合以及清理逻辑。
- `Assets/Resources/Localization/en.json`、`Assets/Resources/Localization/zh.json`：各增加标题、正文、备注三个专用键，原 K1 标牌文字保留。
- 本 `tasks.md`：进度与交接记录。没有新增源码／文档资源或 meta，没有保存任何 Scene/Prefab、改动 H3 或主设计／开发计划。

盘点与状态：便利店专用源码引用原来只存在于 Q1DeliveryController；旧序列化数据存在于 CompactDistrict_dev.unity、TownArt.unity，本次未修改这些场景。三个源码／文本文件开始时与 depot 一致；用户明确授权后执行 checkout 并核对 open for edit。新字段没有旧便利店的序列化迁移映射，场景默认仍为空。

手动挂载：
1. 退出 Play，在你的剧院遗址内摆好现有告示牌。
2. 使用贴合牌面的独立 BoxCollider（或其他 Collider），启用组件与对象，关闭 Is Trigger；避免与其他交互物共用同一对象上的 Q1InteractionTarget，确保玩家可到达并看见牌面。
3. 选中挂有 Q1DeliveryController 的对象（CompactDistrict_dev 现有 TestPlayer），将告示牌的 Collider 拖到 Scene interaction colliders 下的 Theatre Sign Collider。不要填入整个剧院的建筑 Collider。你负责保存／checkout 自己的场景改动。
4. 运行场景并完成未读入口便条。在 Q1 搜索阶段，约 3 米内对准牌面按 E 阅读；至少约 1 秒后点击或 Esc 关闭。用项目已有语言切换检查 EN/ZH。正常阅读会显示粗体标题、正文及较小斜体备注。
5. 未准备好告示牌时字段可继续留空，直接检查公寓信箱、完成老人投递。只读告示牌不会显示 302 标记。完整边界验收步骤见 3.2。

静态验证：EN/ZH JSON 均能解析，各包含三个新键，无重复键；全 Assets 的 C# 搜索不再包含 convenienceStore／convenienceEntrance／convenienceClueCollider。差异审阅确认核心信箱提交、两张 CAP、老人对白／取消与自由顺序逻辑未改。告示牌沿用共用检查 Cancel 清理，回调增加当前会话检查；自建 target 禁用时停用、重新启用时复用、销毁 Controller 时清除，不修改已有用户 target／Collider／物件。

尚未执行：Unity 编译、Play、EN/ZH 实际文字排版／字体显示、碰撞可达性／遮挡、重开与禁用再启用的运行时检查、Player 构建。任务 3.2 表示已交付手动步骤，不表示上述运行时验收通过；需用户按步骤验证。
