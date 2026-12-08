# ch2 Tram 实施与手动验收

日期：2026-11-08。Change：`1108-kx-add-ch2-tram-patrol`。

## 当前交付

控制器与场景绑定已完成。2026-11-08 用户反馈“测试成功”，并要求同步规格后归档；据此确认4.1–4.3，任务12/12完成。验收依据为用户的整体手动确认，代理未重跑，也未收到逐项测量数据或日志。Perforce提交仍由用户审核执行。

新增独立 `StreetTramPatrol`，不接入任务状态或玩家输入。有限线段上往返、固定朝向；以定向车体盒与真实玩家胶囊最近表面距离约束移动，正常目标间距2m（计算另留0.001m容差）。每步查整个候选位移区间的最小距离，再取安全前缀；停车后保存原方向，直到前方路线让开。支持暂停、无效配置停驶和选择相关对象时的 Scene 辅助线。

没有调用 Play、自动化测试、项目 recompile 或 Player 构建命令。为完成组件绑定，对新增脚本做了定向资源导入，由 Editor 正常加载；这不构成独立编译验证或运行验收。也没有执行控制器运动／几何代码作为自动化测试。

## 场景结构与使用

目标场景：`Assets/Scenes/CompactDistrict_dev.unity`，已从当前 live Editor 保存。

```text
TramMotion                    世界缩放1；StreetTramPatrol、Rigidbody、BoxCollider
  Tram                        用户原模型实例，保留材质／子节点／世界位姿
TramRoute                     独立于运动根
  EndpointA
  EndpointB
```

| 参数 | 当前值／设置方式 |
| --- | --- |
| EndpointA | 世界位置 `(-45.34, 0.11, 0.03)` |
| EndpointB | 世界位置 `(-25.34, 0.11, 0.03)`，占位行程约20m |
| Speed | `TramMotion > StreetTramPatrol > Speed`，默认2m/s |
| Stop Distance | 默认2m，车体碰撞盒与玩家胶囊的最近表面距离 |
| Release Margin | 默认0.1m，仅横向退出判定使用 |
| Player | 当前 Scene 中的 `Player` CharacterController，已显式绑定 |
| Vehicle Body | `TramMotion` 上的 BoxCollider，已显式绑定 |

退出 Play 后直接挪动 EndpointA／B，再进入 Play 即使用新路径。端点标记运动根参考点，不是车头；车体会越过参考点一定长度，摆放时检查完整车体范围。选中 TramMotion、原 Tram、TramRoute 或任一端点，打开 Scene Gizmos 可看连线、端点标签、车体、前方检测体积与2m参考线。保持 `TramMotion` 世界缩放为1，只对视觉子对象调整模型缩放；本次未改变原模型缩放。

进入 Play 从 A 朝 B 开始，到端点直接反向，不掉头、不设置到站等待。运行中动态改端点不是本次支持的路径编辑方式。

## 已做的编辑状态检查与保留边界

- 原 Tram live instanceId `-8490866`；原始 globalId `GlobalObjectId_V1-2-2eb8b555af5018247a6959cb6024c141-919132149155446097-804165665`；来源 `Assets/TownART/tram.fbx`。原父级为空，本次改为 TramMotion 子对象，未重建模型。
- 修改前与保存后世界位置均约 `(-45.34,0.11,0.03)`，朝向Y=270°，世界缩放约76.884。
- 原 Tram 无 Collider；新增单位缩放运动根上的实体 Box，中心约 `(0,1.7541,0)`，尺寸约 `(7.5209,3.9185,1.9979)`。Rigidbody 为 kinematic、无重力、Interpolate、ContinuousSpeculative。
- 编辑状态空间查询：在原位置至+X20m的5个位置，用接近车体宽度的上部盒体查询均未命中实体环境 Collider。此为占位路线初查，不代表实际行走或沿线所有高度／细节运行验收通过。
- 两个端点均不属于运动根层级，所有必要引用已从 live Scene 读回确认；保存后 Scene dirty=false，未进入 Play。
- 本地场景快照保存在 `Library/CodexTramPatrol/Before.unity`（含用户原未保存编辑，不加入 Perforce）。按 Unity 对象区块比较，原427个区块全部保留，新增12个区块，3个原区块有变化：Tram PrefabInstance的父级及局部位置、SceneRoots清单、已有洗衣店controller序列化字段。
- 洗衣店controller出现的 `laundryReminderAfter: 240` 和 `laundryReminderSeconds: 6` 是当前另一 change 脚本的字段随 Scene 保存写入，未在本功能中设置或还原。其他原有对象区块与快照一致。本次不覆盖并行 change 的修改。
- 未修改原 FBX、材质、TownEnviroment Prefab、玩家／任务／对白脚本、Package 或构建设置；没有额外 Editor 配置脚本。

## 用户手动验收

2026-11-08：用户整体确认测试成功；以下保留交付时的手动步骤与验收口径，不补造逐项执行日志、精确测距值或额外构建证据。

| 对应任务 | 操作 | 应观察的结果 |
| --- | --- | --- |
| 4.1 基础往返 | 在 ch2 清空车道后运行，观察至少两个 A→B→A 往返；可将玩家先放到车道边以便观察 | 车体只沿直线平移、保持原朝向，端点不移动；不越界、瞬移或掉头 |
| 4.1 编辑路径 | 停止 Play，挪动A／B并改Speed，再次Play | 从新的A开始，按新线段与速度运行；注意整车外缘不穿入建筑 |
| 4.2 两方向停车 | 两个方向分别提前站在路线中央和车体扫过的侧缘，等待车辆靠近 | 接近后停车，车体不接触／推走玩家，间距约2m |
| 4.2 测距 | 车辆停下后暂停 Editor，查看控制器的 Player Surface Gap（运行观察），在Scene检查车体Box与CharacterController胶囊外缘 | 正常静止挡路间距2m±0.1m；不是Tram pivot到相机／Player中心距离 |
| 4.2 等待与恢复 | 停车后仍沿车道向前走，再横向走出车体扫过范围；两方向重复横穿 | 在线路内向前走远仍等待；身体完全让开并超过至多0.1m退出余量后沿原方向继续，无边缘反复启停 |
| 4.2 排除误停 | 分别处于路边、车后、无车体高度交集的位置、目标端点车体与额外2m之外 | 不因这些位置无故停车；端点附近会占据的车体与前方安全空间仍受检测 |
| 4.2 突然贴近 | 在车已接近时主动进入2m内或与车体重叠 | 停止继续朝玩家推进，不瞬移玩家、不自动倒车；玩家主动缩短的距离不能追溯保证仍是2m |
| 4.2 大步长 | 暂停后将运行时Speed提高到每物理步大于剩余停车空间（必要时超过玩家到车体的距离），再恢复；之后恢复默认速度 | 位移裁剪在首次到达安全距离处，不先穿过玩家再回拉；大步长也不越过端点 |
| 4.3 暂停 | 在运行与等待两种状态分别按Tab暂停／恢复 | 暂停不动，恢复不补走暂停时间，先判断当前是否挡路 |
| 4.3 无效绑定 | 临时清空端点／Player或令A／B重合后进入Play；再退出并恢复原配置重试 | 安全停止、Console有可定位诊断，无逐帧刷屏；恢复有效配置能继续使用 |
| 4.3 章节回归 | 走访洗衣店→便利店→坏信箱→公寓公共入口及Q2店主，分别进行原对白与交互 | 原任务前置、交付、完成与提示保持；Tram不抢控制或提交进度 |

4.1／4.2／4.3已依据本次用户确认勾选。若后续调整端点、速度或模型尺寸，应重新核对路线与停车效果；没有新增自动化测试或Player构建验收。

## 文件与 Perforce 状态

| 文件 | 本次状态 |
| --- | --- |
| `Assets/Scripts/CompactDistrict/StreetTramPatrol.cs` | 新增，Add |
| `Assets/Scripts/CompactDistrict/StreetTramPatrol.cs.meta` | 新增，Add |
| `Assets/Scenes/CompactDistrict_dev.unity` | 已checkout，Edit；保留当前其他change的工作 |
| `openspec/changes/1108-kx-add-ch2-tram-patrol/tasks.md` | 已有pending Add，本次更新任务进度 |
| `openspec/changes/1108-kx-add-ch2-tram-patrol/implementation-notes.md` | 新增，Add |

proposal、design、spec及.openspec.yaml继续保留上一轮pending Add，无本轮内容更改。未执行delete、revert、sync、reconcile或submit；提交由用户审核完成。

## 回退

仅停用行为可禁用 StreetTramPatrol。完整移除本功能时，保持原 Tram 世界位姿将其移回原父级，移除本次运动根、代理、路线标记与控制脚本，保留用户及其他change的Scene编辑。快照用于精确比较／恢复相关对象，不能整份覆盖当前Scene。

## 2026-11-08 同步与归档记录

- 用户确认测试成功，4.1–4.3验收记录已补齐，任务12/12完成；验收来自用户反馈，未由代理重跑。
- 新增主规格 `openspec/specs/street-tram-patrol/spec.md`，含6条需求、16个场景；与delta逐项一致，保留Purpose正文并转换为主规格格式。全部28份主规格校验通过。
- 归档目标为 `openspec/changes/archive/2026-11-08-1108-kx-add-ch2-tram-patrol/`，保留包括.openspec.yaml在内的全部6份文件。旧路径均为pending Add，取消旧Add后移到归档目录并重新Add，没有源路径Delete；主规格亦为Add。此记录更新上方实施阶段的Perforce状态说明。
- 相对proposal无新增范围偏差；开发计划中“无电车玩法”的既有差异已在proposal说明，本次仅环境往返与避让，不恢复第三章电车剧情，也不修改主设计或开发计划。
- 本次仅验收记录、规格同步与归档，不修改Unity代码或场景，不执行新的编译、自动化测试或构建，不提交Perforce。
