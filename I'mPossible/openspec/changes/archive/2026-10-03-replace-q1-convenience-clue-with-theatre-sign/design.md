## Context

动机与文档对照见 proposal.md。当前 Q1 Controller 同时要求 `convenienceStore`、`convenienceEntrance`，把 `convenienceClueCollider` 注册为 Theatre 目标，并通过 `k1.sign.old_theatre_site` 显示一张文字代理。便利店位置还参与搜索圈中心计算，不能只替换检查文字。

项目为 Unity 6000.3.23f1。现有 `Q1InteractionTarget`、`WorldInteractionQuery`／直射目标回退、`ObjectInspectionPresenter`、`InspectionInputAdapter`、控制门和 EN/ZH JSON 已具备所需机制。无需新增包或通用检查框架。

## Goals / Non-Goals

**Goals:**
- 世界告示牌由用户负责制作、摆放和 Assign；代码提供空 Collider 插槽和阅读内容。
- 彻底解除便利店对 Q1 的初始化、阅读和搜索位置依赖，未绑定辅助牌时主流程仍可用。
- 用简短历史正文与备注连接遗址和公寓信箱，保留注意环境而非照着精确导航走的体验。

**Non-Goals:**
- 不删除便利店建筑或其通用 K1 标牌，不移位剧院、信箱、公寓、NPC 或门。
- 不制作实体牌模型／贴图，不自动绑定名称相似的物件，不要求额外介绍牌 Transform 或 Renderer 插槽。
- 不增加强制读牌、历史收集日志、地图、配音、遗址截图或新任务。
- 不改 Emilia 便条、老人对白、邮务亲手交付规则、Q2/Q3 或主线排序。

## Decisions

### 1. 空字段是全新的显式绑定契约

使用新的 `[SerializeField] private Collider theatreSignCollider`，Inspector 显示 Theatre Sign Collider，默认 null，Tooltip 说明由用户拖入场景中启用且非 Trigger 的告示牌 Collider。移除旧便利店专用字段及其初始化条件，不使用 `FormerlySerializedAs("convenienceClueCollider")`，避免旧便利店被偷偷当成告示牌。保留 Theatre 目标枚举和辅助状态 ID，减少消费者迁移。

只在有效场景 Collider 上注册运行时交互组件；无效绑定只报告简洁开发诊断并略过该目标，不抛异常、不使整个 Q1 失效。重复启用／新局确保不重复添加 target；清理只移除本任务创建的组件，不销毁用户物件、Collider 或预存组件。绑定应在非 Play 状态完成；不新增运行时 Inspector 热切换支持。

选择 Collider 插槽而非整个建筑 Transform，可以让用户准确决定哪块牌可交互；不提供自动寻找或生成代用品，因为用户明确要求自行 Assign。

### 2. 阅读复用检查能力，正文和备注保持可辨认层次

延用现有 E 目标检测和检查输入生命周期，保持至少约 1 秒展示、点击／Esc 关闭、阅读时锁移动和视角。使用专用 `OST_Q1_THEATRE_SIGN_TITLE`、`OST_Q1_THEATRE_SIGN_BODY`、`OST_Q1_THEATRE_SIGN_NOTE` EN/ZH 键；旧 `k1.sign.old_theatre_site` 留给 K1 标牌，不改成新长正文。

运行时只生成用于阅读的代理，世界空间不创建新牌。可扩展 Q1 的局部文字代理模板以显示标题、正文、较小字号备注；语言变化时同步三个字段并确保长英文和中文不溢出。优先保持在 Q1 内组合呈现，不为此修改共用检查服务。代理不借用用户原牌的材质所有权，也不修改其 Transform。

原型中文文案：

> 中央剧院旧址
>
> 中央剧院于二十年前毁损，如今仅存部分墙体，墙上的旧名称仍依稀可辨。
>
> 想了解更多剧院的历史，可以联系仍住在剧院后方公寓的老放映员。

原型英文文案：

> Central Theatre Site
>
> Central Theatre was damaged twenty years ago. Only parts of its walls remain, with its old name still faintly visible.
>
> To learn more about the theatre's history, contact its former projectionist, who still lives in the apartments behind the theatre.

相对时间取自原设定；“毁损／残墙”是用户提供遗址资产与本次需求的叙事补充。不采用上一轮建议中的“停止使用后拆除”，因为拆除原因尚未确定。备注的“小信息”通过较小字号／分隔呈现，本次不强制另制手写纸片美术。

### 3. 告示牌只记录辅助观察，不改变信箱提交

正常关闭有效阅读后沿用 `FLAG_Q1_SAW_LOGO`，不设 `FLAG_Q1_SAW_MAILBOX`，不撤搜索范围、不显示 302、不计完成。继续沿用当前 Searching 限制；到 DoorReady 后不新增反复查牌入口。重开和禁用通过既有生命周期清理检查，防止旧回调写入新会话。

不将介绍牌设为必读：玩家从任何方向进入街区，直接找到信箱仍应能完成；洗衣店仍是独立可跳过的提示。

### 4. 搜索中心不再读取便利店

有有效告示牌时，沿用现有圈中心计算方式，用信箱和告示牌的位置中点；未绑定时使用信箱位置（信箱未绑定时沿用既有公寓门位置来源），保持既有约 20 米 searchRadius，不加精确导航。仅改初始化位置计算，不让辅助牌的缺失影响必要门、NPC、信箱条件。

## Risks / Trade-offs

- [旧场景保留旧序列化键] → 新字段使用全新名称，不迁移旧 Collider；源码不再消费旧键。用户下次主动保存场景时由 Editor 清理旧数据，不主动改 YAML。
- [牌的 Collider 太大、被遮挡或不可达] → 手动步骤要求独立贴合牌面、非 Trigger、启用、玩家可达；在 Editor 中验证近距离视线命中和墙体遮挡。
- [备注太长难读] → 控制正文长度，检查代理给正文与小备注留独立布局，EN/ZH 分别人工验收；不使用小到难辨的字号。
- [告示牌距离信箱过远导致搜索圈不覆盖线索] → 挂载说明提示把牌摆在同一 Q1 搜索片区，手动验收圈的位置；不擅自移动美术或扩大圈。
- [未绑定牌导致测试人员误认为主流程损坏] → 可选绑定诊断和说明明确未绑定仅跳过该辅助线索，信箱与敲门照常可做。

## Migration Plan

1. 实施前盘点 Q1 相关源码、本地 Scene/Prefab 的旧引用和待改文件，已有受管文件须先确认 checkout；不自动改 Perforce checkout 状态。
2. 修改 Q1 局部代码和 EN/ZH 文本，留下新字段为空；提供手动 Assign 与内容预览验收说明。若有 Editor 工具消费旧字段，一并做最小兼容清理。
3. 用户在自己的剧院告示牌上准备 Collider，并 Assign 到现有 Q1 Controller。默认不保存 Scene/Prefab；需要代理保存时先明确目标且确认 checkout。
4. 用户按 tasks.md 在 Editor 验证未绑定、绑定、跳过牌、信箱解锁、阅读关闭／重开和便利店无旧交互。不主动编译、运行测试或构建。
5. 回退由用户审核并恢复本次 Q1 脚本及文本版本，保留其美术；代理不自动 revert 或恢复旧便利店绑定。

## Open Questions

- 精确世界年份、毁损原因和正式牌面美术可在后续内容修订中确定；本轮相对时间与原因中立的草稿已足够实施，不作为新前置。
