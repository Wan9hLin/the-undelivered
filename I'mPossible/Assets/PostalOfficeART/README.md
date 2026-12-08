# Postal Office 模块场景

- 场景：`Assets/Scenes/SampleScene.unity`，新内容统一放在 `PostalOffice_Imported` 根节点下。原有 `Desk` 和其他根节点保留。
- 可复用 Prefab：`Assets/PostalOffice/Prefabs/`，共 44 个道具模块与 1 个房间外壳。信封、包裹、邮件堆和植物各有多个变体。
- 纯色材质：`Assets/PostalOffice/Materials/Solid_*.mat`，共 24 个 Unity URP Lit 材质，仅用 Base Color，不使用 Base Map。
- 图案、文字和叶片：使用已有的 `Assets/PostalOffice/Textures/New Material.mat` 与 `postal_detail_atlas.png`。该材质在导入过程中不会被重建。
- 布局数据：`Assets/PostalOffice/Data/unity_layout.json`。FBX 的实际坐标换算为 Unity `(-Blender X, Blender Z, -Blender Y)`，水平朝向为 `-Blender Z rotation`。
- Unity 菜单 `Tools > Postal Office > Frame Scene For Review` 可恢复检查视角。

`Tools > Postal Office > Build Modular Prefabs And Place In SampleScene` 可以重新映射材质并摆放模块。再次运行会按照布局数据重置 `PostalOffice_Imported` 中模块的位置和朝向，请先保留你之后手动调整的布局数据或场景版本。
