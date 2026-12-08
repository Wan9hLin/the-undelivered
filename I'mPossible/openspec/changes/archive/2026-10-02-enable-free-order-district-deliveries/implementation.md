# 自由顺序投递实施与手动验收

## 会话契约

| QID | 可尝试条件 | 交信／拒收结果 | 允许街区收尾的条件 | S08 图像 |
| --- | --- | --- | --- | --- |
| Q1 | BagEquipped；仍须检查信箱 | 原 FLAG_Q1_COMPLETE；原信已交出 | 原门口完成 | CAP_Q1_MAILBOX；CAP_Q1_DOOR 保留备用 |
| Q2 | BagEquipped；不读取 Q1Complete | FLAG_Q2_COMPLETE；原信已交出 | FLAG_Q2_BRANCH_SETTLED；实际留／走截图成功且门关闭 | FLAG_Q2_STAYED 决定 CAP_Q2_STAY／CAP_Q2_LEAVE |
| Q3 | BagEquipped；不读取 Q1／Q2Complete | FLAG_Q3_COMPLETE；拒收，信仍在手 | FLAG_Q3_LETTER_RETURNED、FLAG_BAG_HAS_MARIN_LETTER、FLAG_Q3_DOOR_SETTLED | CAP_Q3 |

GameSessionState 保留既有 Q1 标志。SharedStateStore 是 Q2／Q3 和新增收尾标志的唯一状态来源；DistrictDeliverySession 是读取／写入适配，没有第二套完成数或库存。每局初始化三信只执行一次，不覆盖恢复结果。新增 FLAG_Q2_BRANCH_CHOSEN、FLAG_Q2_TELEPHONE_CUED、FLAG_Q3_GAP_LINE_STARTED 用于取消／重新启用时避免重复结算或重复电话／门缝台词。

## 实际代码与场景接线

- Q1DeliveryController.BuildRuntime 添加独立 Q2DeliveryController、Q3DeliveryController、DistrictDeliveryHandoff。原 Q1 信箱、两张截图、取消重试和 302 门保持自己的局部条件。
- Q2／Q3 门、Capsule 人物、信件、可命中目标由各自 runtime 持有；没有 Emilia 模型。Q3 相机手中信、玩家身体上的包／便条由 Q3 单独清理。禁用原 Q1 后这些流程退出，保留 K1 单纯走访方式。
- Q2 使用 q2HoldStamp 引用既有 Assets/PostalOfficeART/Textures/hold.png，门口 HOLD 可选检查复用 ObjectInspectionPresenter，设置 FLAG_Q2_SAW_STAMP。检查不复制 Q1 邮局业务。
- q2DoorstepAnchor／q3DoorstepAnchor 指定两处独立门前；为空时从已有洗衣店／便利店门 bounds、building.right 和正面方向生成外部占位锚点。用户可在场景调整这些锚点；Hub 不给出精确位置。
- 新建 Editor/CompactDistrict/DistrictDeliverySceneSetup.cs。源码导入后执行 Tools → ImPossible → CompactDistrict → Setup Three Deliveries：确认场景已 checkout，再创建两个独立锚点、绑定已有 HOLD 图像并保存当前场景；重复执行保留用户已调整的锚点。它不自动 checkout、不启动 Play／测试／构建。已在获授权的源码导入后执行成功，保存了当前场景的 HOLD 和两个锚点引用。Q2 锚点为 (-4.34, 0.10, -16.94)，Q3 为 (-4.34, 0.10, -10.10)；两者各一个。已核对磁盘场景的三个字段均持久化。Unity 子进程未继承 shell 的 P4CONFIG，工具现从上级目录已有 p4config.txt 读取工作区配置后执行只读 checkout 检查。
- Q2 未交信时锁步行，可环顾并按 E 交信；交信后保留交互占用，释放步行。离开门前 2.5m 会打断后续对白，留下不需按钮。两路截图后门分别约 0.45s／1.8s 关闭，结算各一次。只有留下路线在离门 2.5–5m 时发出一次 TelephoneCue；q2Telephone 可绑定正式声源。
- Q3 门前对白自动进行；拒收关门约 1s 后提示完成且信仍在手。低头看包或便条，以 E 亲手回包／重读，移动继续锁定、环顾可用。数字键不能绕过此阶段。回包后恢复步行，约 2s 后门开 15°，DLG_Q3_11 播完再关闭。
- MemoryCaptureService 增加 Q2Leave／Q2Stay／Q3 ID。门口截图用临时启用的独立世界相机同步拍摄实际占位演出，拍完即禁用；隐藏世界导航和检查代理，屏幕叠加 Canvas 不进入 URP 世界相机截图。不使用伪造或预先提供的图像。
- DistrictDeliveryHandoff.CanEnterS07 只在三项收尾齐备后为 true；Q1 的 districtReadyForS07 发出一次通知。正式 S07 所有者调用 TryEnterS07；当前不擅自加载不存在的正式剧情场景。TryGetMemory(QID)／MemoryFor(QID) 供 S08 按身份读取，与实际完成顺序无关。
- 正式 S06 交出包后调用 Q1DeliveryController.EnterDistrictFromS06 或 DistrictDeliverySession.EnterFromS06；不调用 BeginNewRun。原独立入口 F5／F6 显式新局并初始化同样三信状态。
- EN／ZH 追加 Q2／Q3 台词、完成提示和交信／回包提示；来源为主设计 S06、Q2、Q3 及 06_dialogue_and_text 原文。主设计的 Bodhi“没关系”、Marin“别勉强她”和父亲关系优先于旧机器译文；没有新增剧情台词。

## 六种顺序的验收表

以下每个 QID 表示完成该任务全部收尾，不能仅以角落完成提示判断。

| 顺序 | 最后一个允许出口的动作 | 回忆对应 |
| --- | --- | --- |
| Q1→Q2→Q3 | Q3 回包及门缝收尾 | 固定 Q1／Q2 实际分支／Q3 |
| Q1→Q3→Q2 | Q2 分支图和关门结束 | 同上 |
| Q2→Q1→Q3 | Q3 回包及门缝收尾 | 同上 |
| Q2→Q3→Q1 | Q1 门口完成 | 同上 |
| Q3→Q1→Q2 | Q2 分支图和关门结束 | 同上 |
| Q3→Q2→Q1 | Q1 门口完成 | 同上 |

表为按代码条件核对的预期；六条路线尚未在 Play 中运行。

## Unity Editor 手动验收

1. 打开 CompactDistrict_dev，确认 TestPlayer 上 Q1 的 q2HoldStamp、q2DoorstepAnchor 和 q3DoorstepAnchor 已绑定。进入 Play，关入口便条；三行待处理，数字键和所有门口同时可用。F5 开新局，F6 切 Q1 入口便条是否已读。
2. 先找 Q2：E 敲门，未读 memo2 补一次特写；关掉后门打开，E 交信。确认姐妹台词／三年前／HOLD 与一次完成提示，Q1／Q3 不变。可选查看 HOLD；Esc 恢复并保留原对白时间。
3. Q2 离开路线：交信后移出门前 2.5m，正在播放的后续话语中断，只播 DLG_Q2_LEAVE；保存 CAP_Q2_LEAVE，门正常关闭。返回不重播，Q2Stayed=false；不触发电话。
4. Q2 留下路线：新局交信后留在区域至完整对白结束；可环顾，Bodhi 只说“没关系”。保存 CAP_Q2_STAY，门慢关，Q2Stayed=true；离门 2.5–5m 电话 cue 仅一次。如未绑定声音，核对 Cue 回调；正式声音需另验收。
5. 先找 Q3：未读 memo3 补特写，两段便条均可读。门口自动对白，DLG_Q3_09 保存带 Marin 占位脸的 CAP_Q3。拒收关门后完成提示与手中未盖章信同屏，Hub 显示信待收回。
6. Q3 此时 WASD 不能离开，鼠标可环顾，数字键不打开普通检查。低头看纸条按 E 可以重读，关闭后仍需回包；看包按 E，手中信收起，包中信标志保留，Hub 已处理·未送达。门缝台词之后才允许最终出口。
7. Q1 未读信箱就敲 302 门仍不完成；读信箱后完成，核对 CAP_Q1_MAILBOX 和 CAP_Q1_DOOR。分别按上表走六种顺序，并对 Q2 留／走各验证。第三项之前、Q2 分支未结算时或 Q3 未回包时，CanEnterS07=false；最终 districtReadyForS07 只一次。
8. 在检查、Q2 后续对白、Q3 持信和门缝中 F5 重开；旧门／人物／信／字幕／输入占用／回调和截图不进入新局。禁用再启用原 Q1 组件后从同局状态恢复，已交出的信不再实体交出。
9. EN／ZH 切换不重新计时。1280×720 和另一常用比例检查 Hub／字幕／E／完成提示。检查与视频无 Hub，所有记忆图无 UI／任务标记。
10. 捕获服务报错时对应任务不伪造截图或提前结算；恢复相机后使用对应 Controller 的 Retry Pending Capture 或 E 重试。正式 S06／S07／S08 控制器接入后再验收连续主线。

## 文件清单和边界

已有改动：Q1DeliveryController.cs、CompactDistrictTestPlayer.cs、SharedStateStore.cs、MemoryCaptureService.cs、en.json、zh.json；三个 change 的 tasks.md。GameSessionState.cs 已 checkout，但目前不需要内容改动。CompactDistrict_dev.unity 已通过 live Editor 保存 HOLD／锚点接线；保存包含当前已打开场景的原有改动，没有重置场景。

新增源码：DistrictDeliverySession.cs、DistrictDeliveryUI.cs、DistrictDeliveryInspectionController.cs、DistrictDeliveryHub.cs、DistrictDoorInteractionTarget.cs、DistrictDoorPresentation.cs、DistrictOwnedMaterial.cs、DistrictDoorTask.cs、Q2DeliveryController.cs、Q3DeliveryController.cs、DistrictDeliveryHandoff.cs、Editor/CompactDistrict/DistrictDeliverySceneSetup.cs；对应 .meta 已由 Editor 导入生成；同时生成 Assets/Editor/CompactDistrict.meta。新增三个 change 的 implementation.md。没有新增 Prefab，模型／UI 为明确占位。

经用户授权，已在 Unity 6000.3.23f1 导入源码并完成编译；Editor 当前 compilationFailed=false、compiling=false，当前控制台错误／警告均为 0。新类型与序列化字段已加载，场景缺失脚本数为 0。未运行 Play、自动化测试或 Player 构建。正式 S06/S07 连续串场、音频、最终美术、信件正文／KO 及跨重启存档尚未验证。只读 p4 opened 查询确认 12 个新增源码、对应 12 个 .meta 及 Editor/CompactDistrict.meta 已处于 pending add；三个 implementation.md 尚未纳入 Perforce。本轮未执行 p4 add、revert 或 submit，用户审核并提交。
