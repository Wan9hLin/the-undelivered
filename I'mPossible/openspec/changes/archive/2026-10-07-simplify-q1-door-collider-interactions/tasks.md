## 1. 目标绑定与旧场景依赖

- [x] 1.1 盘点最新 Q1 脚本、场景有效引用、已有告示牌／本地化和本地修改，确认具体改动清单；验收：记录新 Convenience Store 与旧 Conv 的区别、实际演出门／角色绑定以及本地源码和归档交接的差异，保留用户已有修改，写入已有受管文件前已确认 checkout。
- [x] 1.2 在现有 Q1 Controller 提供 Laundry Door Collider、Convenience Door Collider、Apartment Door Collider，保留 Mailbox Collider 和可选 Theatre Sign Collider；验收：字段直接接受用户场景 Collider，邮箱旧绑定兼容，新门不从旧 Conv 自动迁移，空／禁用／Trigger／重复绑定仅停用受影响目标而不阻止其他有效目标初始化。
- [x] 1.3 移除 Q1 自动生成的便利店／公寓敲门目标和 Laundry NPC 替代目标，清理其拥有的 marker 与旧名字查找，改用指定 Collider 的位置核对新门引用；验收：静态路径不生成额外敲门 BoxCollider，不通过 Conv／旧门名寻找新目标，不依赖旧 Renderer 判断命中，不移除用户 Collider 或覆盖新场景摆放。

## 2. 直接视线、提示与 E 行为

- [x] 2.1 将 Q1 目标检测改为一次镜头正前方 Raycast，只将首个命中的 Collider 与有效绑定比较；验收：Q1 不再走中心角度搜索或二次回退，默认距离沿用 3 米且可配置，非 Trigger 遮挡体阻止后方目标，其他 WorldInteractionQuery 调用方无改动。
- [x] 2.2 按当前命中显示／清空 E 提示，将目标选中与 Laundry／Convenience 对话顺序、Apt 交信解锁条件分开；验收：自由交互的 Searching／DoorReady 下四个有效目标均可提示，未看信箱也能看见 Apt 敲门提示，无命中／输入占用／完成／禁用时没有可启动新交互的残留提示。
- [x] 2.3 E 按下当帧分派到现有 Laundry 对话、新 Convenience Store 门口交互、Mailbox 检查与 Apt 敲门尝试；验收：未看目标按 E 不执行，看向但不按 E 不执行；店铺对话均非信箱前置；未查信箱敲 Apt 无回应、不开始交信，成功查信箱后按原演出／截图条件投递。
- [x] 2.4 核对 EN/ZH 的查看／对话／敲门提示并仅补齐必要的含 E 按键文本；验收：两语言文件可解析，提示包含 E 且切换语言刷新，用户已有告示牌、对白、信箱内容不被改回归档草稿，没有未解析的 key 显示给玩家。

## 3. 生命周期与交付

- [x] 3.1 使新绑定／提示沿用检查、对白、input gate、操作 token 与会话重开的清理机制；验收：静态核对无新回调绕过忙状态、截图或一次性提交，用户 Collider 不被销毁／复制，可选告示牌仍独立读取，Q2／Q3 与 Hub／信件查看逻辑不被修改。
- [x] 3.2 提供以下 Unity Editor 手动挂载与验收步骤，区分已交付步骤和用户实际运行结果；验收：四个绑定、距离／偏离／遮挡、无前置信箱、未解锁敲门、输入占用／重开均有明确预期，未执行的 Unity 验收不声称通过，不自动编译、测试或构建。
- [x] 3.3 交付实际改动文件清单、保留的本地修改、用户需 Assign 的字段、手动验收结果来源及未验证事项；验收：清单覆盖实际脚本、必要提示 JSON 和确有改动的 Scene／Prefab，无场景保存时明确说明，由用户运行、审核并提交。

## 4. Unity Editor 手动挂载与验收

下列是交付和用户验收清单，不是自动化执行任务。使用用户最新场景，退出 Play 后配置；用户自行确认场景 checkout 并保存。实施后的字段名称以实际脚本为准，若名称调整须同步本说明。

1. **配置四个目标**：在最新 Laundry、Convenience Store 和 Apt 的实际门面添加／选择 BoxCollider 或已有适合的 Collider，组件与对象启用，关闭 Is Trigger；Mailbox 使用已有有效 Collider。将它们分别 Assign 到 Q1 Controller 的四个对应字段，Collider 贴合实际门面。无需额外挂交互脚本，不要求对象命名 Conv，也不要求用户生成独立敲门区域。
2. **四个提示**：运行并结束入口便条，在约 3 米内依次看向四个 Collider。预期：看中就出现对应含 E 的提示，移开即消失；看 Laundry 门可对话，看新便利店门可执行既有店门交互，看邮箱可检查，看 Apt 门可尝试敲门。
3. **直接命中边界**：镜头稍微偏到 Collider 外、退到配置距离以外，或在墙／非交互 Collider 后看目标。预期：不显示该目标提示；前方另一个有效目标优先显示它的提示，没有 5° 角度吸附或穿墙选择。
4. **只有按 E 才执行**：对准门停留但不按 E；移开后按 E；最后重新对准按 E。预期：前两种不交互，最后只启动当前目标一次。
5. **新店独立于旧 Conv**：确保旧 Conv 停用／不存在，只绑定新店门，不先问 Laundry 就看新店门按 E。预期：新门有提示且能交互，不恢复旧 Conv，不生成额外敲门 BoxCollider。核对新门开合使用新场景的正确门／铰链引用。
6. **无辅助前置**：重开后不问 Laundry／Convenience、不读告示牌，先查信箱。预期：邮箱有 E 提示并能独立检查，按原有效检查／截图条件设置信箱标志，撤搜索范围并出现 Apt 导航标记。
7. **Apt 提示与解锁分开**：未查信箱先看 Apt 门并按 E，然后有效查信箱再来一次。预期：两次都能看见门的 E 提示；第一次仅敲门无回应，不开门／对白／完成；第二次允许已有老人交信，两张 CAP 与完成提交条件正常。
8. **占用与重试**：信箱／告示牌检查、辅助对白、开门或老人对白中重复按 E；在老人对白未完成时走出约 5 米，再返回重试。预期：无重复交互，输入按原机制恢复，取消不提交完成且保留有效信箱结果，返回仍能按 E 重试。
9. **绑定有效性与生命周期**：分别清空／禁用一个辅助 Collider、设 Trigger、停用对象；重开、禁用再启用 Q1。预期：受影响目标无提示，其他有效目标仍工作；没有自动目标／旧回调／残留提示，用户 Collider 保留，新局重新要求查信箱。
10. **语言与关联玩法**：切 EN/ZH 核对 E 提示；有独立告示牌绑定时检查其阅读；查看三信 Hub 与 `1/2/3`，按原自由顺序进入 Q2／Q3。预期：提示可读、语言正确，告示牌已有文字保留，其他任务及信件查看不因 Q1 检测简化改变。

## 5. 预期文件与未验证项

- 主要实现文件：`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`；仅在盘点证明有必要时调整 Q1 的 target 消费方。
- 提示缺失时才修改：`Assets/Resources/Localization/en.json`、`Assets/Resources/Localization/zh.json`，仅补充必要 E 提示。
- 场景 Collider 的添加、Assign 和保存默认由用户完成；本 proposal 不修改 `CompactDistrict_dev.unity`、`TownArt.unity` 或 Prefab。任何实际代理场景改动须在交付清单说明。
- 尚未验证：Unity 编译、Play 行为、最新门的实际 Collider／铰链／角色绑定、EN/ZH 画面、完整投递与关联玩法运行。OpenSpec 产物齐全不代表上述实现或运行验证已完成。

## 6. Apply 交付记录（2026-10-05）

### 盘点与保留

- 本次使用 `simplify-q1-door-collider-interactions`，实施前确认 Controller 已 open for edit，tasks.md 已 pending add；没有自动 checkout、提交或归档。
- 保存的场景中已有新 `ConvStore`，旧 `Conv` 停用；本次不读取或保存 Editor 中尚未保存的状态。新 Convenience Door Collider 必须指向新店门，本实现不按旧名称或旧门引用自动查找。
- `CompactDistrict_dev` 的已有公寓门引用为 fileID 836875801，父亲／女儿角色为 461885036／1294149720，邮箱 Collider 为 1378673561；已有演出角色、门和邮箱绑定保留，三个新门 Collider 与可选告示牌默认待 Assign。`TownArt` 保存的 Q1 公寓门、两个角色和邮箱引用仍为空；如使用该场景，还需先补齐 Player、World Camera、Spawn Point、Father Character、Daughter Character 等原有必需引用。
- 本地 Controller 实际仍有旧便利店路径，与上一项已归档记录存在差异；本次按当前源码修改，保留已有本地对白、敲门音效、老人演出、截图构图、取消重试、Hub 与信件查看。CompleteDoorAttempt、ValidAttempt、CancelAttempt、ApplyElderCue、BuildKnockAudio 和 Lines 与实施前快照一致。

### 实际改动文件

- `Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`：四个显式 Collider 绑定、可选告示牌绑定、单次首命中 Raycast、E 分派和提示清理；移除自动敲门目标、NPC 交互 CapsuleCollider 和旧 Conv 查找；以有效信箱结果独立解锁 Apt。辅助交互／信箱复查保留 DoorReady，便利店重试先恢复门的关闭姿态，避免重复叠加开门角度。
- `openspec/changes/simplify-q1-door-collider-interactions/tasks.md`：实施任务完成状态和本交付记录。
- EN/ZH 已有 E — Inspect／Talk／Knock 与中文对应文本，JSON 解析成功，未修改语言文件。`CompactDistrict_dev.unity`、`TownArt.unity` 和 `WorldInteractionQuery.cs` 也未修改；五个文件的 SHA256 与实施前一致。没有 Scene／Prefab 保存或新脚本／资源文件。
- 既有信箱检查仍使用检查模型副本并去除副本 Collider；不新增世界交互 Collider，也不删除、禁用或修改用户 Collider。没有修改 Q2／Q3、Hub 或信件查看脚本。

### Inspector 挂载补充

1. 在 Q1 Delivery Controller 的 **Scene interaction colliders** 区域 Assign：Laundry Door Collider、Convenience Door Collider、Mailbox Collider、Apartment Door Collider。每个字段使用不同的、启用且 Is Trigger 关闭的场景 Collider；不要拖入 Project 中的 Prefab 资源。可选 Theatre Sign Collider 可留空。
2. **Convenience Door** 和 **Apartment Door** 是开门演出的 Transform 引用。若门绕独立铰链旋转，Assign 正确的铰链／门轴父对象，且目标 Collider 必须处于该 Transform 的子层级；否则使用 Collider 所在对象作为门本体。新便利店的旧门引用不在新 Collider 层级内时不再复用；核对门轴、开门方向及模型位置。
3. Convenience Building 的朝向仅在它包含新门时使用；核对新店门与实际建筑的 forward 朝向。Father Character／Daughter Character 沿用原演出绑定，不用将 NPC Collider 当成交互目标。
4. 默认 Interaction Distance 为 3 米，可在 Inspector 调整。前方建筑总 Collider 若覆盖门，会挡住射线；按实际门面调整场景 Collider，射线不会穿透遮挡。

### 验证来源与待验收

- 已执行：源码静态审阅、分隔符完整性检查、单个 Physics.Raycast 路径核对、旧查找／自动目标创建路径移除核对、EN/ZH JSON 解析和提示 key 核对、未改文件哈希比较、OpenSpec strict validate。
- 未执行：Unity 编译、EditMode／PlayMode 自动测试、Player 构建及 Editor 手动运行。第 4 节十项手动验收均是交付步骤，尚无用户运行结果；实施任务勾选不代表这些运行验收通过。
- 用户须在最新场景完成上述 Assign，并按第 4 节核对偏离／距离／遮挡、无商店前置的信箱、未解锁 Apt 只敲门、查信箱后老人投递、忙状态／重开／禁用再启用、双语言及相关玩法。场景实际门轴和完整两张 CAP 投递闭环仍待确认；由用户审核并完成 Perforce 提交。
