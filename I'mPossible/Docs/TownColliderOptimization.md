# Town Collider 优化交接

Change：`1106-kx-optimize-town-colliders`。Unity：6000.3.23f1。最新实施：2026-11-06。

## 当前交付：建筑 MeshCollider 全部移除，BoxCollider 由用户补配

用户最新要求为“所有建筑上的 MeshCollider 都删去，我会自行 assign BoxCollider”。本轮实际移除 **670 个组件**：

| 修改资源 | 移除 MeshCollider | 范围 |
| --- | ---: | --- |
| `Assets/Prefabs/TownEnviroment.prefab` | 590 | `Environment/Buildings` 所有子物体，含未激活层级 |
| `Assets/Prefabs/TargetBuildings.prefab` | 15 | 任务建筑组；全部位于 RoseHotel |
| `Assets/Scenes/SeashoreArt 1.unity` | 65 | 海岸场景额外添加的建筑实例 |

嵌套模块通过外层 Prefab／Scene 的 Removed Component 覆盖移除，第三方源 Prefab 不改、不 unpack。保留所有既有 BoxCollider、GameObject、Transform、MeshFilter、Renderer、材质、任务目标引用及其他组件；本轮没有新增 BoxCollider。地面、人行道、桥、植物、道具等非建筑组的 MeshCollider 保留。

**当前处于用户补配 BoxCollider 的交接阶段。** 屋顶、门框、拱洞等原 MeshCollider 已按要求删除；不能再把历史版本的通行／遮挡保持结论当作当前碰撞覆盖验收。补配后再验证墙面、门口、通道、NPC 站位与任务遮挡。

## 当前统计

| 指标 | 本轮开始时 Town | 本轮完成后 Town |
| --- | ---: | ---: |
| Collider 组件总数 | 5,769 | 5,179 |
| 有效 Collider | 2,586 | 2,198 |
| BoxCollider 组件数 | 5,001 | 5,001 |
| Buildings 子树 MeshCollider | 590 | 0 |
| 全 Town MeshCollider，含非建筑 | 768 | 178 |
| 有效 Mesh 三角形实例数 | 241,008 | 73,748 |

TargetBuildings 资源剩余 **320 个 BoxCollider、0 个 MeshCollider**。场景自有 BoxCollider 覆盖继续保留。本轮开始时 Town 的统计为 5,769 个组件，低于此前交付的 5,862；按本轮实际本地状态备份和实施，没有恢复或覆盖这部分既有差异。

| 场景 | Town Buildings MeshCollider | TargetBuildings MeshCollider |
| --- | ---: | ---: |
| `Assets/Scenes/CompactDistrict_dev.unity` | 0 | 0 |
| `Assets/Scenes/FPS-dev.unity` | 0 | 0 |
| `Assets/Scenes/TownArt3.unity` | 0 | 0 |
| `Assets/Scenes/SeashoreArt 1.unity` | 0 | 0 |

上表按完整子树统计，包含未激活对象。当前四场景两个建筑范围均为 0。其他三个场景文件与两个 Prefab meta 字节未改；海岸场景仅记录额外建筑的组件移除覆盖。

## 保留项与结构核对

- Town 的 5,001 个既有 BoxCollider、TargetBuildings 的 320 个 BoxCollider，以及海岸 Town 实例的 5,426 个 BoxCollider，身份和已记录属性逐项保持；这些是不同资源／实例口径，不能简单相加为独立总数。
- Town 资源 15,028 个 GameObject、TargetBuildings 497 个 GameObject、海岸 Town 实例 15,636 个 GameObject 的非 Collider 属性和其他组件保持。只移除指定 MeshCollider，没有删除美术物体。
- 四个场景全部 MonoBehaviour 场内对象引用保持。Q1 洗衣店／便利店／信箱／公共入口与 Q2 NPC 原有 Collider 绑定均保持；其余建筑遮挡和地面覆盖由用户补配后手动确认。
- 用户已有本地修改保留。没有更改运行时脚本、角色参数、Layer 矩阵、物理步长、UI、任务逻辑或 Package，没有新增 Rigidbody。
- 检查在编辑状态进行，没有进入 Play、运行项目编译、EditMode／PlayMode 自动化或 Player 构建。实际 FPS、CPU 耗时与运行时碰撞覆盖均未验收。

## 前期优化记录

第一阶段将 Town 有效形状从 8,636 降至 2,679：用 253 个简单 BoxCollider 代替 1,825 个连续盒面，处理 3,612 个由墙体支撑的装饰碰撞，以及 556 个草／197 个盆栽叶片碰撞；20 个 Dirt 的规则 121 顶点／200 三角形平面改为共享 4 顶点／2 三角形平面。

随后按用户指令实际删除全部 6,211 个未勾选组件（6,210 Box、1 Mesh），当时组件总数 12,073→5,862，有效形状仍 2,679，disabled 为 0。最新建筑 MeshCollider 移除阶段已进一步改变建筑覆盖，统计以本页“当前统计”为准。历史 68.98% 整体有效形状减少和 95.62% 固定候选减少，属于第一阶段，不能当作当前手工补配阶段的性能结论。

原墙面合并只在同来源建筑、相同 Layer／材质、原先有效且朝向可对齐的盒面间进行，两个轴范围匹配、第三轴连续，容差 0.0005 来源局部单位；没有用整栋外包围盒填满门洞或缺墙。装饰简化曾允许墙面附近的美术浮雕近似，具体效果应在用户完成补配后再走访。

`TownEnviroment/Collision/Buildings/Building_NN` 的 253 个代理继续保留。每个 `Surface_NNN` 对应 [proxy-surfaces.json](TownColliderOptimization/proxy-surfaces.json) 的零起始行序号，范围为来源建筑局部坐标，`ids` 是已替代的历史组件身份。移动／缩放／隐藏建筑时需同步其匹配的碰撞分组及实例覆盖，避免空气墙；NN 是来源 Buildings 子节点原零起始 sibling index。

## 修改清单与可重复审计

[changed-colliders.csv](TownColliderOptimization/changed-colliders.csv) 保留原 GlobalObjectId、带 sibling index 的路径、同 GameObject 上 Collider 顺序、修改前 enabled 和资源／Scene 路径。`removeDisabledComponent` 是上一阶段删除；`removeBuildingMeshForUserBoxAssignment` 是本轮删除。旧 ID 用于追溯，不应在当前组件中解析到；不能只按同名物体定位。

完整当前数据和历史阶段数据见 [results.json](TownColliderOptimization/results.json)。在项目根目录运行只读审计：

```powershell
unity command eval_file (Join-Path (Get-Location) 'Docs/TownColliderOptimization/audit.cs') 120000 --format json --result-only
```

依赖已连接的 Unity Pipeline。脚本只读 Prefab／Preview Scene，关闭预览，不保存资源或运行 Play，只写 `Library/TownColliderAudit-latest.json`。输出 Town 与 TargetBuildings 数量、两个建筑范围的 MeshCollider 数量及代理位姿 `placement.needsReview`。位置参数 120000 是 eval 的毫秒超时。

本机记录：`Library/CodexTownColliders_20261106/`（初次优化）、`Library/CodexTownColliderRemoval_20261106/`（删除禁用组件）、`Library/CodexBuildingMeshRemoval_20261106/`（本轮）。

## 用户补配与手动验收

1. 为需要阻挡／承载的建筑部分手动 assign BoxCollider。保留已有任务 Collider，不将门洞、小巷、拱廊和 NPC 路线用整栋盒体封住；按连续墙段和平台拆分，注意屋顶／台阶／栏杆。
2. 在 CompactDistrict_dev 从既有入口走主街→墙角→洗衣店→便利店→坏信箱→公寓公共入口→小巷→Q2 店铺→原可达桥／台阶→返回主街；覆盖现有 Shift 加速。观察穿墙、落地穿透、空气墙、卡边与楼梯抖动，原封闭区域仍不可进入。
3. 复查现有 Q1 顺序、NPC 出门／落地／站位／回屋、取消重试和信箱／门提示。隔实体墙不能选到目标，前置未齐不能敲门；已接入的记忆截图保持无 UI。Q2 复查靠近、交付、超距取消重试、读信、暂停和重开。原缺失业务仍作为基线限制，不由本轮补齐。
4. 另外三场景检查建筑隐藏／移动、桥与岸边通路；无玩家入口的美术场景只做 Scene 视图检查，不宣称玩家走访通过。若已有 S08 Trigger，仅复查现有范围与不可登船边界。

## 用户性能 A/B

**待用户补配 BoxCollider 后再采样；运行时提速未测量。** 使用同一机器、Unity 版本、场景、分辨率、质量、VSync／帧率限制、物理步长和 Profiler 模块；固定导览结束、自由探索且未完成任务的相同状态与上面路线。热身约 10 秒后采样约 60 秒，各版本重复 3 轮，排除加载／首次导入，不开 Deep Profile。

保存到 `Library/TownColliderBenchmarks/Before`／`After`，记录 Physics 和 CPU Timeline 中实际可见的物理模拟、CharacterController.Move／地面查询及目标选择／遮挡调用链中位数、P95 和尖峰。无独立 marker 时说明调用链口径，不加总不同线程时间；FPS 仅作辅助。重复波动内写“收益未证实”，未采样写“待验证”，持续回退超过基线波动再定位。未补齐碰撞覆盖的版本不能作为等价玩法的优化成品验收。

## 本机备份与回退

本轮备份目录：`C:/Users/kshuai/.codex/backups/BuildingMeshRemoval-20261106T222538Z`，内含删除前 TownEnviroment、TargetBuildings 和 SeashoreArt 1 资源，保留本轮开始时的本地状态。源模块 Prefab 未改，可对照组件清单精确恢复嵌套移除覆盖；恢复前比较后续美术修改并确认目标已 checkout，不整文件覆盖用户后续工作。

之前的备份仍保留在用户目录：`C:/Users/kshuai/.codex/backups/TownColliders-20261106T212942Z/before-resources.zip`（优化前）和 `C:/Users/kshuai/.codex/backups/TownColliderRemoval-20261106T215633Z/TownEnviroment-before-removal.prefab`（删除未勾选组件前）。已删除组件无法只通过 enabled 恢复，需恢复对应组件／移除覆盖。仍有引用时不删除共享 Mesh。

本轮资源 Edit：TownEnviroment.prefab、TargetBuildings.prefab、SeashoreArt 1.unity。同步本说明、审计脚本、修改 CSV、结果 JSON 与当前 OpenSpec 规划／tasks。用户负责补配 BoxCollider、手动验收与 Perforce 提交；没有自动归档或提交。
