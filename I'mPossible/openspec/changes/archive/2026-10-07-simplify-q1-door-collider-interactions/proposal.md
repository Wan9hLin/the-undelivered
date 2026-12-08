## Why

用户已在最新场景中用 Convenience Store 替换旧 Conv，只希望给目标门加 Collider 后，看向门就能得到 E 交互提示。当前 Q1 仍包含旧名称查找、运行时敲门区域、NPC 碰撞体目标、视角容差搜索和线索顺序筛选，使场景配置与提示行为难以对应。

## What Changes

- Laundry 门、最新 Convenience Store 门、Mailbox、Apt 门统一使用用户在 Inspector 指定的场景 Collider；看向目标显示对应 E 提示，移开就隐藏，按 E 才执行交互。
- Q1 使用镜头正前方的一条视线检测，命中最近的指定 Collider 才选中；移除 Q1 的 5° 容差搜索与二次检测回退。沿用现有可配置交互距离，默认 3 米，不要求注视停留。
- **BREAKING** 门口交互需要用户显式绑定 Collider；不再自动创建 Convenience Store／Apt 的敲门 BoxCollider，也不以 Laundry NPC 的 CapsuleCollider 代替用户指定的门。旧 `Conv` 名称、旧门名与建筑 Renderer 不再决定交互目标。
- 提示显示不依赖 Laundry／Convenience 对话先后，也不因尚未查信箱而隐藏 Apt 门的 E 提示。剧情执行仍保留查信箱后才能交信的条件，未查信箱敲门无回应；阅读／对白占用输入时不叠加新交互。
- 按用户最新指示，最新 Convenience Store 门是有效 Q1 可选交互入口，复用已有门口交互与本地化内容，不作为检查信箱或完成投递的前置条件。旧 Conv 不作为自动回退目标。
- 保留上一项 change 的可选剧院告示牌阅读及内容；存在有效用户绑定时也遵循直接视线检测，不要求用户为了这次四个目标配置额外告示牌。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `q1-delivery`：明确四个场景 Collider 的视线命中、E 提示与交互绑定；将提示可见性与交信解锁分开，并以最新 Convenience Store 入口替代旧 Conv 依赖。

## Impact

- 主要脚本：`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`；按实施盘点结果调整其 Q1 target 消费方。共用 `WorldInteractionQuery` 的其他调用方不在本次修改范围。
- 场景／Prefab：由用户给最新目标门添加或选择启用、非 Trigger 的 Collider，并 Assign 到 Q1 Controller；proposal 不保存场景，不移动美术，不批量改 Prefab。实施时场景写入必须先确认 checkout。
- 叙事／状态：沿用已有 Laundry／Convenience 内容；信箱有效检查、两张 CAP、老人演出／离开取消、三信自由排序和完成提交条件保持。新增交互框架、Package、构建配置与素材不在范围。
- 参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` §4 Q1、§7 物件检查；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` K2／K3；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` Q1.1／Q1.2。
- 冲突与优先级：旧主规格刚同步的“便利店不再提供 Q1 剧院线索交互”与用户最新 Convenience Store 门交互要求不一致；本 change 明确更新该条款，恢复的是用户指定的新场景入口，不是按旧 Conv 名称恢复旧物件。设计圣经 Q1.1 原先不显示“调查”提示、共用规则采用点击检查，本次按用户明确要求使用 E 提示／E 交互。辅助线索可跳过与信箱解锁要求仍符合主设计和开发计划；三任务自由排序沿用开发计划的后续修订。
- 已确认 Editor 为 `6000.3.23f1`。只进行规划与 OpenSpec 校验，不运行 Unity 编译、自动化测试或 Player 构建；实施验收采用 Unity Editor 手动步骤。
- 假设：交互距离沿用现有默认 3 米；四个目标使用启用、激活且非 Trigger 的 Collider。具体 Scene 的有效绑定及最新门铰链引用由实施盘点／用户 Assign 确认，不按对象名称推断。
