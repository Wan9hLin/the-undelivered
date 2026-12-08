# S1 实施记录

## 工程基线（任务 1.1）

- Unity Editor：`6000.3.23f1`；2026-09-23 在已运行 Editor 中核对项目路径为 `I'mPossible`，PostOffice 为已打开的活动场景。
- 场景：`Assets/Scenes/PostOffice.unity`，六个根对象；现有相机、灯光、场景美术，以及桌面附近的 `Stamp_Set`、`Envelope_2` 和四个分类篮 `Sorting_Bin_Deliver`、`Sorting_Bin_Hold`、`Sorting_Bin_Return`、`Sorting_Bin_Close`。四篮分别在世界坐标 x=-0.25/-1.00/-1.75/-2.50、y=0.81、z=2.27。美术前台桌面已搭建，但没有 S1 交互组件。
- 可复用资源：`Assets/PostalOfficeART/Prefabs` 下的四类 Bin、`Stamp_Set`、Envelope、Coffee_Cup、Desk 等。未见 Emilia 人物、纸鹤及 S1 游戏脚本；`Assets/Scripts` 为空。
- 输入：`Assets/InputSystem_Actions.inputactions` 已有 Player 的 Interact、Look 和 UI 的 Point、Click、Cancel；这些是绑定资产，尚未构成 S1 操作。
- Build Settings：已启用 `Assets/Scenes/PostOffice.unity`。
- Editor 检查：`editor_status` 为 ready、非编译／非 Play；`console_status` 报 `compilationFailed=false`、Console 错误 0。活动场景在开始实施前已是 dirty，后续保存需保留其现有编辑状态。

## Perforce（任务 1.2、5.3）

- 初次从父目录执行 `p4 info` 与 `p4 opened` 报：`Failed client connect, server using SSL. Client must add SSL protocol prefix to P4PORT.` 后改用 `-p ssl:perforce:1666 -c henlinwan_ETC-Desktop`，连接成功；该 client 的 root 为 `D:\p4`，`p4 where` 确认 change 文件映射到本工作区。
- `p4 opened` 确认 `Assets/Scenes/PostOffice.unity` 已是 `move/add`（与 `SampleScene.unity` 的既有 move/delete 配对，实施前即存在）。新增的 S1 脚本、测试及其 `.meta`、目录 `.meta` 已开为 `add`。此 change 下的 `.openspec.yaml`、proposal、design、spec、tasks、implementation-notes 六个文件已用 `p4 add` 开单。
- 导入 TMP 资源后，删除不使用的 Examples & Extras 曾产生 285 个 `delete` 开单；已经用 `p4 revert -k` 只清理开单记录，维持本地未导入示例文件的状态。最后复查本项目开单没有这些删除。`Assets/TextMesh Pro.meta` 是 `add`；TMP Essentials 内容在 depot 已有版本，本地已导入。
- 此 client 的默认 change 还含已有的 URP 设置和 ProjectSettings 编辑；本任务未回退、提交或声称拥有这些改动。**没有执行 `p4 submit`。**

## 分信数据与状态（任务 2.1、2.2）

- `Assets/Scripts/PostOffice/S1/S1PrototypeContent.cs` 提供 6 封可调整的 S1 原型信，前 3 封触发来访，后 3 封继续工作；四个分类都有实例。每封都有正反面和档案线索，分类仅用于本轮原型。
- `Assets/Scripts/PostOffice/S1/S1RunState.cs` 将查看、盖章与有效入篮分开；错误分类不提交，按稳定 ID 防止重复提交；本局重开清空进度和纸鹤结果。
- Unity Editor 编译完成且无错误；`Assets/Tests/Editor/S1RunStateTests.cs` 的 4 个 EditMode 测试通过（4/4），覆盖取消、错章／错篮、重复提交、来访一次性、纸鹤两条结果及新局清零。

## 场景与交互（任务 1.3、2.3、2.4）

- 已在现有 `Assets/Scenes/PostOffice.unity` 保存 `S1 Opening` 根物体并挂载 `S1OpeningController`，关联相机、六封可点的信件、四枚印章和覆盖原有四篮的热点。原素材第二篮写着 HOLD，因此在该篮模型正面加了跟随世界坐标的 DEFER 盖板与文字。四枚彩色占位印章与四篮左右对齐，运行时界面注明分类。
- 运行时创建 uGUI/TMP 操作界面；左键拿信，点击 Back、Archive、Return，再点对应印章和篮子。Esc 可取消检查。盖章和有效入篮播放不同短音，信堆只在正确入篮后减少，错误章／篮均可更正。
- 本项目没有 Emilia 角色模型和纸鹤模型：场景中已用 Capsule、简单几何体占位，咖啡使用现有 `Coffee_Cup` prefab。**Henry 无需手动创建 GameObject、挂脚本或连 Inspector 字段。**

## Emilia、时间和纸鹤（任务 3.1、3.2、4.1、4.2）

- 第三封有效入篮后只触发一次 Emilia 来访。占位角色走近、转身回望并离开；纸鹤出现、咖啡落到桌上，S1 核心对白依 GameDesign S1 p.9–10 的顺序播放。演出期间信件操作锁住。
- 之后继续分信时，时钟按进度显示 8:43、9:16、10:48、12:03，并不依现实等待计时。
- 纸鹤可展开看空白内页；Leave it 返回桌上，确认 Fold and put in drawer 才写入 `Drawer`。若继续分信，第四封有效入篮时它落到桌与墙之间的地板，结果为 `Floor`。两种结果由 `S1SessionMemory.CraneForS6` 供同局后续章节读取。忽略路线的 S1 结束镜头转向地板纸鹤所在位置。

## 完整 Play 验证与构建（任务 5.1、5.2、5.3）

- 直接打开 PostOffice 并 Play，不需要手动调用剧情。场景对象射线检查中，首封信和四枚印章、四篮均可被相机命中；Input System 左键事件曾实际使首封信进入检查状态。后续以场景热点和已绑定的 uGUI Button 回调连续走完两局，每局 6/6 封：第 1 局选择抽屉，第 2 局重开后忽略至落地。两局的来访都仅一次，结束 UI 显示对应结果；错误印章和错误篮不增加进度，取消纸鹤后仍可收藏。
- `Assets/Tests/Editor/S1RunStateTests.cs` 最终复跑：4/4 通过。Editor 编译无错误；PostOffice 是构建列表里唯一启用的场景，`StandaloneWindows64` 模块已安装。
- Windows 64 位构建成功，0 error、1 warning，输出在 `Temp/S1Build/ImPossible.exe`（约 173 MB）。唯一 warning 是没有 Pipeline RuntimeConfig，表示调试 Pipeline 不进入 Player；不影响游戏逻辑。以隐藏的 `-batchmode -nographics` Player 启动后进程存活并记录 Unity 引擎、Input System、PhysX 初始化；验证后手动结束，因此该次退出码为 -1，不代表自然退出或图形化试玩通过。Unity Editor Play 的两条图形化流程已单独验证。

## Henry 的手动验收步骤与 GameDesign 对照

1. 在 Unity 打开 `Assets/Scenes/PostOffice.unity` 并点 Play：应立即看到四篮、6 封待分信、四枚印章、8:43 和提示。这是 GameDesign S1 p.7–9 的 Bodhi 日常分信入口（任务 1.1、1.3）。
2. 点信件，再点 Back、Archive、Return，选择与信件线索一致的印章和篮。六封原型正确顺序：Deliver、Return、Close、Defer、Deliver、Close。任意错章／错篮应仍显示同封信、进度不变；改正后才递增。这是 GameDesign 玩法 1 p.10 的完整分信链（任务 2.1–2.4）。
3. 第三封入篮后 Emilia 出现；用 Continue 或 Space 读完对白。期间不能分信，离开后可以继续；第四至第六封会让时间依次前进。这是 GameDesign S1 p.9–10 的来访与工作节奏（任务 3.1、3.2）。
4. 来访后可点桌上纸鹤，先选 Leave it（应仍在桌上），再打开选 Fold and put in drawer；分完后应显示 Drawer。或重开后不碰纸鹤，完成第四封后纸鹤应落地，分完后显示 Floor 并切到地板视角。这是 GameDesign 玩法 1 p.10–11 与 S6 回收线索（任务 4.1、4.2）。
5. 在完成页点 Restart S1：应回到 0/6、8:43、没有 Emilia 或纸鹤，能够选另一条路径。这是 DevPlan S1 可演示版本的重开与双路径验收（任务 5.1–5.3）。
