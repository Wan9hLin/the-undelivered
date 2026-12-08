## MODIFIED Requirements

### Requirement: 搜索线索只以信箱作为开门条件
Q1 SHALL 显示半径约 20 米的搜索范围，允许玩家离开范围而不自动失败；剧院内告示牌、洗衣店老板与用户指定的最新 Convenience Store 门口交互 SHALL 作为可跳过的辅助线索。FLAG_Q1_SAW_MAILBOX 为 false 时，302 门 SHALL 提供 E 敲门提示但不推进交信；查看或完成其他线索 SHALL 不代替检查信箱。检查信箱 SHALL 不要求先与 Laundry 或 Convenience Store 交谈，最新便利店入口 SHALL 不要求先与 Laundry 交谈。

#### Scenario: 直接敲门与跳过老板
- **WHEN** 玩家未检查信箱就敲 302，随后跳过老板而有效检查信箱再敲门
- **THEN** 第一次显示 E 提示并允许敲门，但无回应且不开始对白；第二次允许推进，是否问过老板不影响有效投递

#### Scenario: 搜索时走远或敲错门
- **WHEN** 玩家超出搜索范围或敲其他尚未解锁的门
- **THEN** 仍可自由行走并返回，范围继续可见，其他门不因这次操作推进 Q1、Q2 或 Q3；Q2/Q3 各自入口继续遵守自由顺序规格

#### Scenario: 跳过告示牌直接查信箱
- **WHEN** 玩家没有阅读剧院告示牌，却有效检查公寓信箱
- **THEN** 仍按既有信箱检查与截图条件解锁 302，告示牌阅读不是新增前置条件

#### Scenario: 只读告示牌
- **WHEN** 玩家阅读告示牌但尚未有效检查信箱
- **THEN** 搜索仍继续，不显示 302 门导航标记，不提交 Q1 完成或信箱已检查结果；看向已绑定的 Apt 门仍有 E 敲门提示

#### Scenario: 辅助入口无强制顺序
- **WHEN** 玩家未与 Laundry 交谈就看向并按 E 操作最新 Convenience Store 门，或跳过两家店直接检查信箱
- **THEN** 便利店可执行已有门口交互，信箱可独立检查；辅助对话完成与否不阻止信箱检查或有效交信

### Requirement: 剧院告示牌由用户手动指定 Collider
系统 SHALL 提供默认为空、可由用户 Assign 的剧院告示牌 Collider 引用，并只在 Q1 搜索阶段对有效绑定的告示牌提供近距离、镜头正前方直接命中且未遮挡时的 E 阅读交互。有效引用 SHALL 指向场景中激活、启用且非 Trigger 的 Collider。系统 SHALL 不自动寻找、生成、摆放或移动世界告示牌，不沿用旧便利店引用作为新告示牌绑定。可选告示牌引用与最新 Convenience Store 门 Collider SHALL 独立配置，缺失告示牌 SHALL 不停用有效绑定的四个基本交互目标。

#### Scenario: 用户绑定已有告示牌
- **WHEN** 用户把剧院内已有告示牌的有效 Collider Assign 到预留字段，玩家在搜索阶段走近并对准它按 E
- **THEN** 显示告示牌阅读内容；仅靠近、超出交互距离或被其他物件遮挡时不自动打开阅读

#### Scenario: 场景尚未挂载告示牌
- **WHEN** 告示牌字段为空，或指定 Collider 被禁用、所属对象未激活、设为 Trigger 或不是场景对象
- **THEN** 该辅助阅读不启用，Q1 的其他必要绑定有效时仍可初始化、操作已绑定的新便利店门、查信箱和交信；不出现替代告示牌、旧 Conv 自动回退交互或残留阅读提示

#### Scenario: 保留旧场景便利店引用
- **WHEN** 旧场景仍包含此前便利店线索的序列化数据而未 Assign 告示牌或最新便利店门 Collider
- **THEN** 旧引用不自动产生告示牌或便利店交互目标，新的告示牌引用仍为空；便利店对象本身保留，用户显式绑定的新门才作为新便利店入口

## ADDED Requirements

### Requirement: 四个交互目标由用户指定场景 Collider
系统 SHALL 为 Laundry 门、最新 Convenience Store 门、Mailbox 与 Apt 门提供可在 Inspector Assign 的 Collider 绑定。有效绑定 SHALL 是场景中所属对象激活、组件启用且非 Trigger 的 Collider；各绑定 SHALL 指向独立目标。系统 SHALL 直接使用用户添加的 Collider，不自动生成替代敲门区域，不依赖旧 Conv／旧门名称，也不使用 Laundry NPC 的其他碰撞体代替已指定的门。单个目标绑定为空或无效 SHALL 仅停用该目标交互，不阻止其他有效目标工作，不自动补建物件。

#### Scenario: 新便利店门替换旧 Conv
- **WHEN** 用户在最新 Convenience Store 门上添加有效 Collider，并将其 Assign 到便利店门绑定，旧 Conv 已删除、停用或改名
- **THEN** 新门成为便利店交互目标，旧 Conv 的名称与状态不影响新门选中，运行时不额外生成敲门 BoxCollider

#### Scenario: Laundry 使用门而不是 NPC 碰撞体
- **WHEN** 用户绑定 Laundry 门 Collider，玩家看向门或看向旁边未绑定的 NPC 碰撞体
- **THEN** 门可显示 E 提示并触发现有 Laundry 对话；未绑定的 NPC 碰撞体不会作为门的替代交互目标

#### Scenario: 单个无效绑定
- **WHEN** 四个目标中的一个 Collider 为空、禁用、所属对象停用、设为 Trigger，或引用不是场景对象
- **THEN** 该目标没有 E 提示或交互，其他有效目标继续工作，系统不生成替代 Collider，不销毁用户 Collider

### Requirement: 正前方直接命中显示 E 提示
Q1 尚未完成且玩家处于允许自由行走与交互的状态时，系统 SHALL 仅在镜头正前方视线直接命中交互距离内最近的有效已绑定 Collider 时显示对应 E 提示。默认交互距离 SHALL 为现有 3 米，可在 Inspector 调整。提示 SHALL 在命中时出现、视线移开或失去有效命中时消失，不要求连续注视、不以目标中心附近的角度范围代替实际命中、不穿过其他非 Trigger Collider 选择后方目标，也不要求玩家／Camera 的物理碰撞体与目标发生碰撞。

#### Scenario: 四个目标的提示
- **WHEN** 玩家依次在交互距离内直接看向已绑定的 Laundry 门、最新 Convenience Store 门、Mailbox 和 Apt 门
- **THEN** 当前目标显示含 E 按键的本地化交互提示；切换目标时提示随当前命中变化，移开视线时提示隐藏

#### Scenario: 偏离门口或站得过远
- **WHEN** 目标处于视线附近但正前方未命中它，或命中点超过配置的交互距离
- **THEN** 不显示 E 提示；靠近但不看向目标不会自动交互

#### Scenario: 最近物件遮挡
- **WHEN** 镜头正前方先命中墙、其他非交互物件或另一个目标，指定门位于其后
- **THEN** 不选中后方门；只有最先命中的 Collider 本身是有效绑定时才显示它的提示

### Requirement: E 输入执行当前目标且遵守输入占用
系统 SHALL 仅在按下 E 的当帧执行当前视线命中的交互。Laundry 门 SHALL 触发现有 Laundry 对话，最新 Convenience Store 门 SHALL 触发现有便利店门口交互，Mailbox SHALL 打开既有信箱检查，Apt 门 SHALL 尝试既有敲门／交信流程。阅读、入口便条、对白、开门演出或其他输入占用期间 SHALL 不显示可启动第二次交互的 E 提示，不重复启动流程。Q1 完成、禁用或重开后 SHALL 按原会话规则清理提示，保留用户配置的场景 Collider；本次交互变化 SHALL 不替代信箱有效检查、两张 CAP 或一次性完成提交条件。

#### Scenario: 看向门不自动执行
- **WHEN** 玩家看向有效目标而没有按 E，然后在视线已移开后按 E
- **THEN** 看向时仅显示提示，两次都不自动执行该目标交互；只有当前命中有效目标时按 E 才启动

#### Scenario: 阅读或对白中重复按 E
- **WHEN** 玩家正在信箱／告示牌检查、辅助对白或老人交信流程中，再次按 E
- **THEN** 不启动第二次门口交互或重复提交结果；正常结束或取消后恢复可用目标的视线提示

#### Scenario: 完成与重开
- **WHEN** Q1 完成、Controller 禁用，或显式开始新局
- **THEN** 对应旧交互提示与操作清理，不销毁／复制／移动用户的 Collider；新局按已有会话状态重新允许视线交互，不被旧回调推进
