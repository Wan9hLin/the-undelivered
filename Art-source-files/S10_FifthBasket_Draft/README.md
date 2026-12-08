# S10_FifthBasket — 第五只旧金属收信篮（草稿）

S10 尾声用的静态道具：四只正式分类公篮旁那只较小、较旧的铁皮收信篮，前缘夹着 Emilia 的便条，下方是 Bodhi 的批注纸。只有道具本身，没有接入场景、脚本、Collider 或 OpenSpec，也没有做任何 Perforce 操作（本目录文件都还没有 add）。

## 文件

| 文件 | 内容 |
|---|---|
| `S10_FifthBasket.blend` | 可继续编辑（Blender 5.2.3）。`S10_FifthBasket` 集合是道具本体；`Preview_Stage` 集合里是预览相机、中性光与暖光两套灯光和地面，不参与导出 |
| `S10_FifthBasket.fbx` | Unity 导入用。只包含道具层级（Empty + 5 个 Mesh），不含灯光和相机 |
| `scripts/S10_FifthBasket_build.py` | 程序化建模 → 材质 → 保存 .blend → 导出 FBX → 回读校验。全部参数在文件顶部 `P` / `PALETTE` 里 |
| `scripts/S10_FifthBasket_render.py` | 生成 `previews/` 下的全部预览图 |
| `S10_FifthBasket_validation.json` | 自动校验报告，包括尺寸、面数、回读对比，以及 Unity 端会收到的轴向、单位和变换 |
| `previews/` | 预览图，见下文 |

## 尺寸（米，最终值）

参照数据只读取自 `PostOffice.unity`：正式公篮（`box2/boxempty*`）为 0.628 × 0.463 × 0.230，最大的信封 `Envelope_1` 为 0.371 × 0.255 × 0.016，游戏中的信 `letternew` 为 0.336 × 0.187，主桌面高 y = 0.808。

| 项 | 数值 | 说明 |
|---|---|---|
| 外形宽（Unity X） | 0.470 | 公篮的 75%；右侧弯曲处实测外鼓到 0.472 |
| 外形深（Unity Z） | 0.340 | 公篮的 73%；连同便条和夹子为 0.353 |
| 后沿高 | 0.146 | 公篮的 63% |
| 前沿高 | 0.098 | 前低后高，坐姿能看到篮内；被压扁的左前角再低约 1 cm |
| 板厚 | 侧壁 6 mm，底 10 mm | 上沿卷边截面约 10.5 × 14 mm；侧壁外倾约 5.7° |
| 内底平面 | 0.416 × 0.291，底面高 0.010 | `Envelope_1` 平放后每侧还余约 2.3 cm（宽）和 1.8 cm（深） |
| Emilia 便条 | 0.108 × 0.054（2:1） | |
| Bodhi 纸片 | 0.076 × 0.038（2:1） | |
| 夹子 | 0.030 × 0.026 × 0.025 | 只夹住卷边和便条顶部约 11 mm |

## 三角面

| Basket_Body | Basket_Rim | Note_Emilia | Note_Bodhi | Note_Clip | 合计 |
|---|---|---|---|---|---|
| 482 | 378 | 76 | 44 | 96 | **1076** |

所有网格都是闭合实体（non-manifold 边为 0），法线朝外，没有退化三角面。FBX 内已经三角化。

## 对象结构（Unity 坐标：+Y 向上，篮子正面朝 +Z）

```
S10_FifthBasket      根节点，原点 = 篮底面中心，旋转 0，缩放 1
  Basket_Body        localPosition (0, 0, 0)
  Basket_Rim         (0, 0, 0)                 上沿简化卷边，独立对象
  Note_Emilia        (0.012, 0.099, 0.170)     轴心在便条顶边中点（夹子处）
  Note_Bodhi         (0.000, 0.051, 0.161)     轴心在纸片顶边中点
  Note_Clip          (-0.014, 0.1015, 0.162)   轴心在夹子铰轴中心
```

PostOffice 里玩家相机朝 −Z 看，现有公篮的 rotY 约为 0。所以第五篮用 rotY ≈ 0 放到桌面上（y = 0.808），正面和便条就朝向玩家。

## 材质（9 个纯色，Metallic 全为 0，没有贴图和程序化节点）

| 材质 | sRGB | Roughness → Unity Smoothness | 用途 |
|---|---|---|---|
| `S10_FifthBasket_Paint` | `#3C5250` | 0.88 → 0.12 | 外侧旧漆。以 `Solid_metal_green` #1F3D3D 为基准，略调灰、调浅 |
| `S10_FifthBasket_Paint_Inner` | `#2F4240` | 0.90 → 0.10 | 内侧和内底，稍暗 |
| `S10_FifthBasket_Paint_Faded` | `#4F625F` | 0.92 → 0.08 | 两块大面积褪色 |
| `S10_FifthBasket_Bare_Iron` | `#585A59` | 0.78 → 0.22 | 边缘露出的暗灰裸铁 |
| `S10_FifthBasket_Rust` | `#6A5143` | 0.95 → 0.05 | 极少量低饱和锈 |
| `S10_Note_Clip_Steel` | `#6E7170` | 0.75 → 0.25 | 夹子 |
| `S10_Note_Emilia_Paper` | `#E0CFAA` | 0.95 → 0.05 | Emilia 便条正面，空白 |
| `S10_Note_Bodhi_Paper` | `#E2D9C4` | 0.95 → 0.05 | Bodhi 纸片正面，空白 |
| `S10_Note_Paper_Back` | `#D2C4A6` | 0.95 → 0.05 | 两张纸的背面和纸边 |

各对象的材质槽：

- Body：Paint / Inner / Faded / Bare_Iron / Rust
- Rim：Paint / Inner / Bare_Iron
- 两张便条：槽 0 是正面，槽 1 是 Paper_Back
- Clip：Clip_Steel

篮子本体只用前 5 个材质。

## 旧损（只用几何和纯色表达）

- **左前上角轻微压扁**：下沉 10 mm，向内 8 mm。角上有一块 V 形露铁，角底有一点锈。
- **右侧上沿轻微弯曲**：中段外鼓 5 mm、下沉 7 mm，弯曲处卷边顶部露铁。
- **两块褪色**：前壁右上方和右侧壁上部。
- **卷边露铁**：左前角延伸到前沿一段，右后角延伸到后沿一小段。刻意做得不对称，避免看起来像护角。
- **锈**：内底左前角一小块。
- 篮内是空的，没有放信，也没有任何标签、数字或高亮。

## 便条 UV（之后换手写图用）

- 两张纸的正面都是完整 0–1 UV，方向正确：u 向观看者右侧，v 向上，不镜像。`previews/S10_FifthBasket_NotesUVCheck_Neutral.png` 用色格贴图验证过。
- **Emilia**：建议 1024×512。夹子挡住约 u 0.60–0.88、v 0.78–1.0 这一块，这里不要放关键字。
- **Bodhi**：建议 512×256。顶边压在 Emilia 便条后面，左侧被挡约 10%，右侧约 24%，顶部 1/4 请留白。
- 背面和纸边用独立的 `S10_Note_Paper_Back`，正面换图不会出现在背面。
- 篮体、卷边、夹子的 UV0 是盒式投影（1 UV ≈ 0.5 m，有重叠），纯色材质用不到。如果要烘焙光照贴图，请在 Unity 里勾选 *Generate Lightmap UVs*。

## Unity 导入注意

- **单位与轴向**：Scale Factor 1，*Convert Units* 保持默认勾选。文件的 UnitScaleFactor 为 100，导入后缩放为 1、单位是米。轴向在 Blender 端已经烘焙，所有节点旋转为 0、缩放为 1，不需要 *Bake Axis Conversion*。
- **Cameras / Lights**：文件里没有，可以关掉这两项导入。
- **Normals**：选 Import。篮体、卷边、夹子是平直着色的低多边形面感；便条是平滑着色，纸边是硬边。
- **材质**：URP 导入时会把 FBX 颜色转成上表的 sRGB 值，Smoothness = 1 − roughness。可以直接用、Extract，也可以按名字 Remap 到项目材质。
- **相互包裹**：卷边包住侧壁顶部，这是有意的，重叠部分在内部看不到。便条、夹子和壁面之间留了 0.5–1 mm 间隙，避免 Z-fighting。
- **之后接 Collider 的参考**：篮内容积大约是中心 (0, 0.06, 0)、尺寸 (0.41, 0.10, 0.28)。本次没有添加。

## 预览（`previews/`，Blender EEVEE，Standard 视图变换，不是 URP 实机截图）

| 图 | 说明 |
|---|---|
| `S10_FifthBasket_34_Neutral.png` / `_34_Warm.png` | 左前三分之四视角，中性光 / 暖光 |
| `S10_FifthBasket_PlayerPOV_Neutral.png` / `_PlayerPOV_Warm.png` | 与游戏坐姿相机同方向：前方 1.79 m、高出桌面 1.046 m，长焦放大 |
| `S10_FifthBasket_Rear34_Neutral.png` | 右后视角，能看到右侧上沿的弯曲 |
| `S10_FifthBasket_FitCheck_Top_Neutral.png` | 顶视，最大的 `Envelope_1` 平放在内底 |
| `S10_FifthBasket_FitCheck_POV_Warm.png` | 坐姿视角看落入的 `letternew` |
| `S10_FifthBasket_DeskContext_Warm.png` | Unity Main Camera 位姿 + 四只 `boxempty`（场景实测变换）+ 项目里纸箱、桌垫、信封的原色。第五篮摆在行尾 Unity (−2.90, 0.808, 2.42)、rotY 8°，只用于比较；实际场景里那个位置现在是台灯 |
| `S10_FifthBasket_NotesUVCheck_Neutral.png` | 便条 UV 方向检查 |
| `S10_FifthBasket_ContactSheet.png` | 前 8 张拼图 |

中性光是白色主光和补光加灰色环境光，受光面大致接近材质本色。暖光是橙色窗光、暖色台灯和暖色环境光。

## 重新生成

```powershell
$bl = "E:\Steam\steamapps\common\Blender\blender.exe"
$d  = "D:\p4\depot\etc\projects\2026_semester_3\Im_Possible\Art-source-files\S10_FifthBasket_Draft"
& $bl -b --factory-startup --python-exit-code 1 --python "$d\scripts\S10_FifthBasket_build.py" -- $d
& $bl --factory-startup -b "$d\S10_FifthBasket.blend" --python-exit-code 1 --python "$d\scripts\S10_FifthBasket_render.py" -- $d "D:\p4\depot\etc\projects\2026_semester_3\Im_Possible\I'mPossible"
```

- 构建脚本会覆盖 .blend、.fbx 和校验报告。如果在 .blend 里手工改过，请不要再跑构建脚本，直接从 .blend 导出。
- 渲染脚本从 Unity 工程**只读**导入 `Envelope_1.fbx`、`letternew.fbx`、`boxempty.fbx` 作参照，从不保存 .blend，也不写入 Unity 工程。
- 从 .blend 手动导出时用这组 FBX 设置：Selected Objects；Object Types 选 Empty 和 Mesh；Apply Scalings 选 FBX All；Forward −Z、Up Y；勾选 Apply Transform；Smoothing 选 Face；勾选 Triangulate Faces；不导出动画和叶骨骼。

## 校验结果（`S10_FifthBasket_validation.json`）

- **回读 FBX**：对象名、父子关系、三角面数、包围盒（误差 0）、体积、材质槽、便条 UV 范围和方向全部一致。文件里没有灯光和相机。
- **直接解析 FBX，看 Unity 会收到什么**：UpAxis = Y，FrontAxis = +Z，UnitScaleFactor = 100（文件缩放 1.0），所有节点 Lcl Rotation 为 0、Lcl Scaling 为 1。Unity 中整体尺寸为 X 0.472 × Y 0.146 × Z 0.353（含便条和夹子），便条位于 +Z 一侧。
