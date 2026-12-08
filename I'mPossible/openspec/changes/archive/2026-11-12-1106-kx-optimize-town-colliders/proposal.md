## Why

`TownEnviroment.prefab` 的建筑装饰和植被保留了大量零碎碰撞体：本次对话前序只读检查得到总计 11,820 个 Collider，其中 11,051 个 BoxCollider、769 个 MeshCollider；按 Prefab 层级激活且组件启用计算为 8,636 个。优化重点是减少无用途的碰撞形状与重复接触面，在保持街区通行、实体遮挡和任务交互的前提下降低物理与查询开销；尚未有运行时采样证明它是帧率瓶颈。

## What Changes

- **最新追加决定：建筑 MeshCollider 清空，BoxCollider 由用户自行补配。** 范围包含 Town 的 Buildings、独立 TargetBuildings 以及引用场景额外添加的建筑。本轮保留已有 BoxCollider，不自动生成替代盒体；建筑碰撞覆盖交接给用户，完成补配后再验收通行、NPC 与遮挡。非建筑的地面／桥／植物／道具 MeshCollider 保留。此决定覆盖先前保留建筑复杂形状 MeshCollider 的策略。

- **2026-11-06 用户追加决定**：优化后将 Town 层级中所有 `Collider.enabled == false` 的组件实际移除，包括原先已禁用的组件；保留 GameObject、非 Collider 组件、所有启用碰撞和任务引用。此决定替代最初仅禁用并保留组件的实现策略。

- 先复核 Prefab 与引用场景的碰撞基线、任务绑定、现有实例覆盖，列出可替换的环境碰撞体与必须保留的目标／Trigger。
- 在 Town 外层 Prefab 中保留原美术层级、Transform、Mesh、材质、嵌套 Prefab 来源和任务引用，以少量按建筑体块／连续墙面布置的简单碰撞体替代窗框、檐口、壁柱等细碎碰撞；门洞、拱廊、巷道与 NPC 路线保留真实可通行空间。
- 取消确认无阻挡／查询用途的草与装饰碰撞；树木保留必要树干阻挡。地面、桥面与楼梯按现有角色控制器的实际通行需求简化；确需精确形状处保留低面数静态 MeshCollider。
- 先实施一栋典型建筑和一片植被样本，再推广到其余环境分组；提供按相同口径比较的 Collider 数量、Mesh 三角形实例数、保留例外以及用户在 Editor 中执行的前后性能采样步骤。
- 第一轮目标为可替换环境范围内的有效碰撞体数量减少至少 80%，这是待验证的优化目标，不是已测结果或 FPS 承诺。保护碰撞体独立计数；若空间保真使目标不可达，列出实际减少量、保留原因与未达标状态，不以破坏通道或交互换取数量达标。
- 此次按保持既有外部行为的资源重构处理，`.openspec.yaml` 设置 `skip_specs: true`；无需更改主规格或生成 delta specs。

## Capabilities

### New Capabilities

无。此次不增加玩家功能或通用碰撞系统。

### Modified Capabilities

无。`compact-district-graybox`、`street-world-interaction-tags`、`q1-delivery`、`rose-badge-delivery` 和 `player-sprint` 的既有要求保持；目标绑定保持；通行与遮挡在用户补配 BoxCollider 后作为最终回归项，当前交接版本不宣称碰撞覆盖完整。

## Impact

- **资源与场景**：主目标为 `Assets/Prefabs/TownEnviroment.prefab`（保持现有拼写与 GUID）。通过 GUID `e6792c04233332d4e86fb44f2d171475` 找到直接引用场景：`Assets/Scenes/CompactDistrict_dev.unity`、`Assets/Scenes/FPS-dev.unity`、`Assets/Scenes/TownArt3.unity`、`Assets/Scenes/SeashoreArt 1.unity`。优先只更改外层 Prefab 的碰撞组件／覆盖及新增的碰撞代理；只有实例覆盖确实阻止继承或与绑定冲突时才最小修改对应 Scene。不修改第三方源 Prefab，不批量重建场景。
- **脚本与设置**：复用现有 `CompactDistrictTestPlayer` 的 CharacterController 和 `StreetWorldInteractionTags` 的 Collider 最近点／实体遮挡查询。可增加小型只读 Editor 统计工具和离线报告以保证统计可重复；不添加运行时生成、距离开关、碰撞流式加载，不重构 Q1／Q2／Shared 逻辑，不改全局 Layer 矩阵、物理步长或角色参数。仅有明确安全用途的独立低面数碰撞 Mesh 才新增资源。
- **设计依据**：已参考 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` 第 1、4、7 节，`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 第 1–4 节及 K1–K4；对应 `../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 Q1 必要路线、公共入口、Q2 店铺绑定，以及 S07 通行接续。S05 为视频，S06 办公室接缝不在修改范围。
- **共享资源的潜在场景影响**：因 `SeashoreArt 1` 引用同一资源，额外参考 `../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md` 的 S08 空间、Noah／登船口 Trigger 与不可登船边界；尚不能仅凭场景文件名认定它已用于正式 S08。实施前核对实际用途，只保护现有边界，不增加或实现 S08／S09／S10 内容。
- **冲突与假设**：此次优化与上述通行和行为设计无冲突。主设计／开发计划禁止跑跳，而现有 `player-sprint` 主规格和脚本已经包含 Shift 加速；这是已有差异，本 change 保留当前控制并在可用时覆盖现有跑动碰撞，不调整该设计。04c 中旧三任务回忆映射与新版双任务不一致，按当前主设计保留待定，不在此次接线。屋顶、远景以及装饰是否参与相机／交互查询需逐项核查；未证明无用途的碰撞保留并列为例外。既有 Q1／Q2 未完成业务不由此次补齐或补认验收。
- **验证与范围**：兼容已读 `ProjectSettings/ProjectVersion.txt` 指定的 Unity 6000.3.23f1，不升级 Package，不改 UI、叙事、存档或构建配置。由用户在 Editor 中走访、检查任务与遮挡并使用 Profiler 比较同路线的物理／角色移动／交互查询耗时；数量下降不等于运行时提速。代理 apply 不主动执行编译、自动化测试或 Player 构建。