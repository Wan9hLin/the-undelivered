# Post Office · Low Poly Interior

## 项目位置与目标

本项目位于 `C:\Shuaikx\GPT_modeling_demo\PostOffice`。
依据用户提供的复古办公室参考图，制作第一版可编辑的邮局内部空间。目标引擎为 Unity 6.4（6000.4.2f1）。

## 快速打开

- **Blender：** 双击 `Open-Blender.cmd`，打开 `Source/PostOffice_Interior.blend`。
- **Unity：** 双击 `Open-Unity.cmd`，打开独立 Unity 项目并载入邮局场景。
- 也可以在 Unity Hub 中添加 `UnityProject`，选择 6000.4.2f1，然后打开 `Assets/PostOffice/Scenes/PostOffice_Interior.unity`。
- 向已有项目导入：导入 `Exports/PostOffice_Unity64.unitypackage`，随后打开场景或拖入 `Assets/PostOffice/Prefabs/PostOffice_Interior.prefab`。
- Unity Scene 视图选中模型后按 F 聚焦；Alt+左键拖动旋转视角；Game 视图显示已配置的相机画面。

## 内容

- 开放前面与右侧的剖视室内，含地台、拼接地砖、两面墙、踢脚线与顶线。
- 两组办公桌、CRT 电脑、逐键建模键盘、鼠标、抽屉、红蓝办公椅、笔筒与信件。
- POST OFFICE 标牌、07 编号、邮件分拣柜、柜门、文件标签与分类邮件。
- 服务柜台、电子秤、印章与印泥盒。
- 三层包裹存放区、纸箱堆、带标签和条码的包裹、展开盖片的纸箱与邮袋。
- 饮水机、低面数绿植、垃圾桶、废纸、电线、公告栏、钟表、窗户与日历。

这是便于观察和摆放的静态剖视场景。第一版采用参考图的复古物件与暖色方向，并拓展了邮局功能布局。没有角色、动画或第一人称移动脚本。

## 文件结构

| 路径 | 内容 |
|---|---|
| `Source/PostOffice_Interior.blend` | 可编辑 Blender 源文件，含渲染灯光和相机 |
| `Exports/PostOffice_Interior.fbx` | 网格和对象分组，可供其他软件导入 |
| `Exports/materials.json` | 材质颜色、粗糙度和金属度清单 |
| `Exports/PostOffice_Unity64.unitypackage` | Unity 场景、Prefab、模型与原生材质资源包 |
| `UnityProject/Assets/PostOffice/Scenes/` | Unity 场景 |
| `UnityProject/Assets/PostOffice/Prefabs/` | 可拖入场景的室内整体 Prefab |
| `UnityProject/Assets/PostOffice/Materials/` | Unity 原生 Standard 材质 |
| `Previews/PostOffice_Hero.png` | Blender Cycles 全景预览 |
| `Previews/PostOffice_Detail.png` | Blender Cycles 近景预览 |
| `Previews/PostOffice_Unity.png` | Unity 原生相机实际渲染图 |
| `Reports/` | 构建日志、网格统计和 Unity 验证结果 |
| `References/User_Reference.png` | 用户提供的参考图 |

## Unity 使用说明

- **渲染管线：Built-in。** 用户尚未指定 URP/HDRP，本版以 Unity 自带 Standard 材质实现。导入 URP/HDRP 项目时需要转换材质，并重新调整灯光。
- 采用纯色材质和几何细节，没有外部贴图依赖。纸箱条码、电脑终端线条等均为几何元素。
- 单位为米，占地约 8.4×6.5 米；FBX 以 -Z Forward / Y Up 导出，相机定位点随模型转换。
- 模型按家具与道具分组，可在层级中独立移动。小细节仍保留为独立对象，便于修改。
- 为墙体、地台、桌面、柜体及纸箱等主要体块添加 BoxCollider，属于基础碰撞配置；尚未进行角色通行、移动端帧率或导航网格测试。
- Blender 使用 Cycles，Unity 使用实时灯光，两者的阴影、色调和间接光效果存在差异，请以 `PostOffice_Unity.png` 或实际 Unity 场景为准。
- 叶片已经添加实际厚度，避免 Unity 单面材质下背面消失。

## 验证方法

Unity 构建脚本位于 `UnityProject/Assets/Editor/BuildPostOffice.cs`：

1. 实际导入完整 FBX。
2. 创建并映射 Unity 原生材质，检查每个 MeshRenderer 均使用指定材质文件。
3. 检查网格数量及整体占地，避免导入丢失与单位错误。
4. 实例化模型、添加基础碰撞并保存 Prefab 和场景。
5. 用 Unity Camera.Render 输出真实渲染图进行视觉检查。
6. 输出 `Reports/unity_scene_validation.json` 并导出 Unity 资源包。

实际统计以 `Reports/model_stats.json` 和 `Reports/unity_scene_validation.json` 为准。

## 过程记录 · 2026-09-15

1. 复用此前安装的 Blender 4.5.14 LTS 与现有 Unity 6000.4.2f1。
2. 建立邮局场景生成脚本，完成结构、家具与邮局道具。
3. 生成 FBX 和两张 Cycles 预览；检查构图后补充左墙窗户、日历与画面对比度。
4. 建立独立 Unity 项目，完成材质映射、灯光、相机与基本碰撞。
5. 检查 Unity 实际画面后修正植物叶片背面；细化脚本支持重复运行并替换旧的墙面补充内容。
6. 保存源文件、最终预览、Unity 项目、资源包与报告。

## 重新生成

在项目根目录 `C:\Shuaikx\GPT_modeling_demo` 中依次运行：

```powershell
./blender.ps1 --background --factory-startup --python-exit-code 1 --python scripts/build_post_office.py
./blender.ps1 --background --factory-startup --python-exit-code 1 --python scripts/refine_post_office.py
Copy-Item PostOffice/Exports/PostOffice_Interior.fbx PostOffice/UnityProject/Assets/PostOffice/Models/PostOffice_Interior.fbx
Copy-Item PostOffice/Exports/materials.json PostOffice/UnityProject/Assets/PostOffice/materials.json
```

然后在 Unity 菜单选择 `Post Office > Rebuild Scene`。这些重建操作会重写生成文件和场景；如已手工修改，请先另存副本。

### 最终验证结果

- Blender/Unity 一致：672 个网格对象，32,648 个三角面。
- Unity 6000.4.2f1：导入、所有材质映射、场景保存、Prefab 保存和相机渲染均通过。
- 20 个基础 BoxCollider；总体几何包围盒约 8.44×4.47×6.59 米（包括墙体、地台与边缘细节）。
- Blender 使用 24 种材质；Unity 调色板生成 25 个材质资源，其中包含一个预留未使用的 Note_Pink。
- 最终 FBX SHA256：CDBC2321172FEEF750C5FC8BF3ABF758324FEA3D5320D1122F82BCF0BB5C610A，交付文件与 Unity Assets 中的文件一致。
- 已检查 Blender 全景与 Unity 实际渲染；叶片背面问题已修复。
