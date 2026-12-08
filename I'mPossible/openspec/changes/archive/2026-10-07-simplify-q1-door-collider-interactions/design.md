## Context

见 proposal.md 的动机与范围。本地 `CompactDistrict_dev.unity` 已包含停用的旧 `Conv` 和新 `ConvStore`；这是场景文件的静态观察，不代表读取了当前 Editor 中尚未保存的状态。当前 Q1 仍查找 `Conv`／`Door_MapleMart_Right`，自动创建两个敲门 BoxCollider，把 Laundry NPC 作为目标，并组合共用中心角度搜索与直接射线回退。

上一项 change 已归档并同步主规格，但当前本地 Q1 源码仍有旧便利店实现，告示牌文本也已有用户修改。实施时先核对实际文件与用户新场景，保留本地修改，不按归档交接文字覆盖源码或恢复旧文本。新 Convenience Store 门交互以用户这次明确要求为准；可选告示牌的已有契约保留。

Editor 为 Unity `6000.3.23f1`，沿用已有 Input System、控制占用、检查、对白与会话接口。Q1 的核心信箱解锁符合主设计 §4 Q1、DevPlan K2 和 04b 的 Q1.1／Q1.2；E 提示及新店入口是本次用户明确的行为修订。

## Goals / Non-Goals

**Goals:**
- Collider 的 Inspector 绑定直接对应玩家看到的门，目标命中与提示容易核对。
- 仅简化 Q1 选中目标的路径，复用其现有故事执行能力。
- 有效新门绑定不受旧 Conv 是否存在、激活或有 Renderer 影响。

**Non-Goals:**
- 不重写共用交互查询，不改变办公室、Q2／Q3、Hub、信件查看或输入占用协议。
- 不创建通用交互框架、额外触发区域、自动绑定工具或新对白。
- 不自动更新／保存用户场景、移动新建筑、升级 Unity／Package 或运行构建。

## Decisions

### 1. Inspector 直接绑定目标 Collider

在现有 Q1 Controller 的 Scene interaction colliders 区域提供 `Laundry Door Collider`、`Convenience Door Collider`、既有 `Mailbox Collider` 与 `Apartment Door Collider`；可选 `Theatre Sign Collider` 保留。新门字段默认 null，邮箱沿用原字段及已有绑定，不把旧便利店序列化引用映射为新 Collider。

运行时只检查这些引用是否为当前场景、启用、激活、非 Trigger 的 Collider，并直接比较命中的 Collider 引用。对重复绑定给出配置诊断并停用冲突目标，其他目标继续可用；不对每帧无效字段重复输出日志。不需要在新门上另挂 Q1 marker 脚本或建立另一套注册／搜索系统。

移除 Q1 的运行时敲门目标 GameObject 创建与其 owned marker 注册／清理；不删除用户已有 Collider，也不删 NPC 因物理用途需要的 CapsuleCollider。移除 `Find("Conv")` 和旧门名回退。目标检测不依赖建筑或门 Renderer，相关位置读取采用已绑定 Collider 的 bounds／transform。

替代方案：依靠对象名称自动寻找、沿用 NPC 父级 marker、继续生成大范围敲门体。它们不能保证“门上的这个 Collider 就是交互目标”，不采用。

### 2. Q1 使用一次正前方 Raycast

自由交互时从 `worldCamera.transform.position` 沿 `worldCamera.transform.forward` 发出一次 `Physics.Raycast`，距离沿用 `interactionDistance`（默认 3f），沿用现有层范围和 `QueryTriggerInteraction.Ignore`。只处理首个命中；命中的 Collider 等于一个有效绑定时返回对应目标，否则没有目标。物理墙／非交互体自然阻挡后方目标。

Q1 不再调用中心 OverlapSphere／ClosestPoint／5° 筛选，也没有“找不到再换一种检测”的回退。共用 `WorldInteractionQuery` 保留给其他调用方；非 Q1 行为不受这次简化影响。可选告示牌在其既有搜索阶段也使用同一次命中结果。

替代方案：改变共用查询或保留角度容差。前者影响其他玩法，后者让“没看中门也有提示”，均不符合本次范围。

### 3. 命中提示与故事条件分开

Q1 处于 Searching 或 DoorReady、光标锁定、控制 gate 允许交互且没有检查／对白／演出占用时，按当前命中显示本地化 E 提示。Laundry／Convenience 的已对话标志不参与命中筛选；Mailbox 不以辅助对话为前置；Apt 门不因尚未检查信箱而隐藏提示。没有命中、占用输入或 Q1 完成／禁用时清空提示。

按下 E 的当帧使用同一命中结果分派：Laundry 门复用现有老板对白；新 Convenience Store 门复用现有店门／老板交互；Mailbox 复用检查；Apt 门复用敲门尝试。未查信箱时允许敲门反馈但不开始老人对白、开门或提交结果。有效查信箱、截图、老人取消／重试与完成仍由已有故事条件判断。

如现有 EN/ZH 文件缺少含 E 的提示键，仅补充必要的提示文本，不改变用户已有告示牌、信箱和对白。未看目标时按 E、持续看但未按 E，都不执行动作。

替代方案：把任务前置条件继续放进 target 筛选。它使可见门没有 E 提示，也把玩家引导和交信条件耦合，不采用。

### 4. 新门 Collider 是交互入口，演出引用沿用并核对

新店门的目标和交互位置以用户 Assign 的 Collider 为准。已有用于开门的 Transform／建筑朝向／人物引用只用于当前演出，不能把停用的旧 Conv 作为新门的必填目标；门本体 Transform 可从 Collider 的 transform 使用，不能按旧名称查找。如仍使用独立铰链或角色锚点，挂载说明必须明确它们的现有用途，并核对指向用户新门，不自动移动美术或制造替代角色。

单个无效辅助目标仅禁用该目标；不能因新店尚未绑定而让整个 Q1 停止初始化。邮箱／Apt 缺失时对应主流程交互不可进行，但有效辅助目标仍可检测。具体 scene 引用在 apply 时盘点，不把 proposal 的静态观察当成已完成场景配置。

## Risks / Trade-offs

- [直接射线要求确实看中门面] → 用户把 Collider 贴合门面，按实际门大小调整，不另外引入角度吸附。
- [墙或建筑总 Collider 比门更靠前] → 手动检查门面 Collider 的位置和遮挡，修正用户场景绑定；不穿墙选中后方门。
- [用户只新增 Collider 而未 Assign] → 提供四个清晰字段和挂载步骤，缺失只停用本目标，不自动恢复旧 Conv。
- [新门 Renderer／层级与旧模型不同] → 使用 Collider 的位置，不从旧 Renderer 推断命中；核对演出门／角色引用并保留用户场景摆放。
- [当前本地文件与上一项归档记录不完全一致] → apply 先盘点实际实现，只完成必要的交互路径与兼容修正；保留用户已修改的故事文本，避免扩大为剧情重做。
- [重复 E 或旧回调影响会话] → 沿用 input gate、操作 token 与 session generation，交互忙时不显示／接受新启动，保留两张 CAP 与一次性完成检查。

## Migration Plan

1. 用户非 Play 状态在最新 Laundry／Convenience／Apt 门上添加或选择启用、非 Trigger 的 Collider；邮箱使用已有 Collider。
2. 将四个 Collider Assign 到现有 Q1 Controller。可选剧院告示牌继续独立 Assign 或留空，无需按名称迁移旧 Conv。
3. 实施脚本只在确认 open for edit 后修改；默认由用户保存其场景。确需代理保存 Scene／Prefab 时先确认相应 checkout 与授权范围。
4. 按 tasks.md 的手动验收核对四个目标与原投递闭环，未实际执行的验收不勾为通过。
5. 回退由用户审核 Perforce 中的脚本／场景差异后恢复对应版本；不自动 revert、sync 或覆盖已有本地修改。
