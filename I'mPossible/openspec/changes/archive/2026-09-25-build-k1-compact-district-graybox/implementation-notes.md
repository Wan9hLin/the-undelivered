# K1 街区白模交付说明

## 直接测试入口

在 Unity `6000.3.23f1` 中直接打开 `Assets/Scenes/CompactDistrict.unity` 并进入 Play。此场景不在 Build Settings 中，也没有从办公室场景进入的正式转场。

- `W/A/S/D`：步行；鼠标移动：第一人称环顾。
- `Esc`：释放光标；在 Game 视图左键点击：重新锁定光标。
- `1`：切回英文；`2`：切换中文。热键只挂在本场景的 `TestPlayer` 上，没有可见的语言菜单。

## K2 / H4 可复用锚点

- 出生点：`World/TestSpawnPoint`，与当前 `TestPlayer` 初始位置重合，位于主街南端，面向北。
- 任务 1 地点：`Landmarks/ConvenienceStore_OldTheatreSite`、其子对象 `OldCentralTheatreRemnant`，以及 `Landmarks/ApartmentFourStorey_Mailboxes/GroundFloorMailboxes`；洗衣店为 `Landmarks/Laundromat`。
- 三处独立门口：`TaskDoorways/Task1_Apartment302_Doorway`、`TaskDoorways/Task2_Doorway`、`TaskDoorways/Task3_Doorway`。
- 其他地点：`Landmarks/EastAlleyLandmark`、`Landmarks/BusStop`。世界空间标牌统一位于 `Signs` 下。

门口目前只有可走近的视觉占位。K2 可在这些锚点下加入线索检查、NPC、交信和任务状态；H4 可复用出生点接入主线。当前场景没有上述逻辑，也没有视频、任务完成提示、正确门箭头或办公室转场。

## Unity Editor 手动验收

1. 只打开 `CompactDistrict.unity`，进入 Play。预期从主街南端固定出生点开始，光标锁定，视角能水平环顾与俯仰；按 `Esc` 后光标可用，左键点击 Game 视图可重新锁定。
2. 沿主街及支路步行到便利店、旧中央剧院痕迹、四层公寓及底层信箱、洗衣店、三处门口、小巷和公交站，再回主街。预期每处可到达，无明显阻断或跌出场景边界；三处门口都能走近。
3. 走近公寓信箱。预期可读到 `Central Theatre — Projection Room / Room 302`，并能观察它与旧剧院痕迹及公寓的空间关系；没有指向 302 室的导航箭头或高亮路线。走近标牌、门口不会弹出交互、NPC 对话或 `QUEST COMPLETE`。
4. 同一局按 `2`，再按 `1`。预期所有七块临时标牌立即在中文／英文间切换，不需重载场景；中文信箱显示“中央剧院——放映室／302 室”，字符完整、没有方框或溢出。
5. 在**临时测试副本**中移除 `zh.json` 的 `k1.sign.mailbox` 条目，重新进入 Play 并按 `2`。预期只有该标牌回退显示英文基准文本，而非空白。结束后恢复原始 `zh.json`，确认最终文件仍含该中文条目。

本轮仅完成场景静态视图、层级、绑定、JSON 与字体字符检查；未执行 Play 走访、自动 EditMode／PlayMode 测试或 Player 构建。上述步骤供用户在 Unity Editor 中手动验收。

## 供用户处理的 Perforce 文件清单

新增文件：

```text
Assets/Scenes/CompactDistrict.unity
Assets/Scenes/CompactDistrict.unity.meta
Assets/Scripts/CompactDistrict.meta
Assets/Scripts/CompactDistrict/CompactDistrictTestPlayer.cs
Assets/Scripts/CompactDistrict/CompactDistrictTestPlayer.cs.meta
Assets/Scripts/CompactDistrict/CompactDistrictLanguageHotkeys.cs
Assets/Scripts/CompactDistrict/CompactDistrictLanguageHotkeys.cs.meta
Assets/Materials.meta
Assets/Materials/CompactDistrict.meta
Assets/Materials/CompactDistrict/ApartmentWall.mat
Assets/Materials/CompactDistrict/ApartmentWall.mat.meta
Assets/Materials/CompactDistrict/BlueAccent.mat
Assets/Materials/CompactDistrict/BlueAccent.mat.meta
Assets/Materials/CompactDistrict/DarkTrim.mat
Assets/Materials/CompactDistrict/DarkTrim.mat.meta
Assets/Materials/CompactDistrict/Pavement.mat
Assets/Materials/CompactDistrict/Pavement.mat.meta
Assets/Materials/CompactDistrict/RedAccent.mat
Assets/Materials/CompactDistrict/RedAccent.mat.meta
Assets/Materials/CompactDistrict/Road.mat
Assets/Materials/CompactDistrict/Road.mat.meta
Assets/Materials/CompactDistrict/Sidewalk.mat
Assets/Materials/CompactDistrict/Sidewalk.mat.meta
Assets/Materials/CompactDistrict/SignBoard.mat
Assets/Materials/CompactDistrict/SignBoard.mat.meta
Assets/Materials/CompactDistrict/SignPaper.mat
Assets/Materials/CompactDistrict/SignPaper.mat.meta
Assets/Materials/CompactDistrict/StoreWall.mat
Assets/Materials/CompactDistrict/StoreWall.mat.meta
Assets/Materials/CompactDistrict/Wall.mat
Assets/Materials/CompactDistrict/Wall.mat.meta
```

修改文件：

```text
Assets/Resources/Localization/en.json
Assets/Resources/Localization/zh.json
openspec/changes/archive/2026-09-25-build-k1-compact-district-graybox/tasks.md
```

本说明文件 `openspec/changes/archive/2026-09-25-build-k1-compact-district-graybox/implementation-notes.md` 也是新增文件。项目已有且本轮复用的字体与授权文件为 `Assets/Fonts/NotoSansSC-VF.ttf`、`Assets/Fonts/NotoSansSC-S1-Dynamic.asset`、`Assets/Fonts/OFL-NotoSansSC.txt` 及各自 `.meta`；源字体覆盖本轮中文文案所需的全部 28 个不同字符，无需复制或修改。`PostOffice.unity`、S1 脚本、包清单和 Build Settings 均未修改。用户自行检查并处理 Perforce 跟踪与提交；本轮未运行 Perforce 命令。
