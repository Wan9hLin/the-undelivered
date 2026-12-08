## Why

ch2 已摆放的 Tram 目前静止，缺少用户要求的往返移动与遇人停车行为。本变更让它成为街区中持续运动、会给玩家让路的环境对象，并让设计者直接在 Scene 中调整行程。

## What Changes

- 在 `CompactDistrict_dev` 现有 Tram 上接入直线往返：两个独立端点 A／B 可拖动，到端点后反向平移，车身始终保持原朝向。
- 实施时先放置并绑定两个可用的占位端点，用户后续自行挪动；速度可调，初始假设为 2m/s，无到站等待与转向动画。
- 仅检测当前前进方向上、剩余行程内会与车体经过区域相交的玩家；Tram 接近后停在车体与玩家碰撞体最近表面约 2m 的位置。用户已明确确认该距离口径，不按对象中心计算。
- 停车后等待玩家离开前方行进区域，再沿原方向继续；玩家在路边、车后、不同高度或本次行程范围之外不会无故停车。返回时使用另一端车体作为行进前端。
- 提供端点、车体范围和检测区域的 Scene 辅助显示；随既有暂停冻结，恢复后重新判断挡路，配置缺失时安全停止并给出诊断。

## Capabilities

### New Capabilities

- `street-tram-patrol`: ch2 Tram 的可编辑直线路径、固定朝向往返、玩家阻挡识别、2m 停车和让路后恢复。

### Modified Capabilities

无。保持既有双投递任务、玩家控制、对白、导览、章节出口与街区交互合同。

## Impact

- **Scene／资源**：目标是 `Assets/Scenes/CompactDistrict_dev.unity` 中用户现有 `/Tram`。2026-11-08 只读 live 查询确认该 Scene 为 dirty，Tram 尚未写入磁盘；其来源是 `Assets/TownART/tram.fbx`，当前位置约 `(-45.34, 0.11, 0.03)`，朝向约 Y=270°，缩放约 76.884，当前无 Collider。实施必须保留当前 Editor 中的对象、材质、子节点与其他未保存改动，不能重新从磁盘载入替代。`TownArt3` 中同源 tram 仅作现状参考，不是本次改动场景。
- **脚本／碰撞**：新增独立街区 Tram 控制器，利用现有 `CompactDistrictTestPlayer` 的 CharacterController 识别玩家；车体使用简化移动碰撞代理，距离按世界米数计算。原 FBX、材质、共享 TownEnviroment Prefab 不需修改。
- **玩法／叙事／UI**：属于用户本次明确提出的环境移动与避让增量；无乘坐、开门、伤害、任务、对白或新 UI。到站即时反向、不掉头；暂停沿用现有规则。
- **文档依据**：已查阅 `../docs/ImPossible_TheUndelivered_GameDesign_ZH.md` 第1节、第4节 S06／Q1／Q2／S07、第7节；`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md` 第1–3节（K1 街区、K2 Q1、K3 Q2）；`../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md` 的 S06、Q1、Q2、S07。保护问路、坏信箱、公寓公共入口、Madeleine 站位及双任务自由顺序；S05 视频和 S06 邮局演出不受影响。
- **差异与冲突**：DevPlan 第1节写有“无电车玩法”，本次用户要求是对此范围的显式增量，只限环境往返与避让，不恢复已删除的第三章六号电车／南站剧情。04b 的旧 S07“今年最后一班／9:10”与最新主设计／DevPlan 不一致，遵循后两者；本变更不涉及渡轮或时刻表，也不修改上述参考文档。
- **技术与验收**：已读取 `ProjectSettings/ProjectVersion.txt`，保持 Unity 6000.3.23f1，不新增 Package 或改变构建配置。交付 Editor 手动验收步骤；本轮不实施代码，不运行 Unity 项目编译、自动化测试或 Player 构建。未来修改已有文件仍需先确认 checkout，当前未获得自动 checkout 授权。
