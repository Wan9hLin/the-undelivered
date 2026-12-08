# 邮局背景工作同事

对应 `refine-postoffice-experience` 第 34 批，以及 GameDesign 的 S01 白天分信／S02 傍晚邮局。两位同事仅提供办公室氛围，没有新增对白、声音、交互或故事分支；S04 使用原有周事件角色。

## 已配置

- `S1 Opening/NPCs/Character_BusinessMan_Shirt_01`：4.8 秒整理桌面／手部工作循环。
- `S1 Opening/NPCs/Character_BusinessWoman_01`：6 秒轻微打字／工作循环。
- 坐姿按各自现有椅面和桌面高度调整；膝盖弯曲、脚落地、轻微前倾／呼吸／点头，人物根没有动画位移。
- `NPCs` 父对象上的 `PostOfficeAmbientWorkers` 与 `Animation` 分别播放两个骨骼子树。两位角色场景实例的空 Animator 已停用、Apply Root Motion 关闭；源 prefab 和 FBX 不变。
- S01、S02 傍晚／V02／门椅选择／留下工作时显示；V03、V04、S04 及其后隐藏。Restart 恢复不同的循环初始进度。暂停使用游戏现有 `Time.timeScale`。

## 手动验收

1. 打开已保存的 PostOffice 并进入 Play；进入 S01 后转头观察两位同事至少 12 秒：坐在椅子上，双手在各自桌面／键盘处小幅活动，头部有轻微动作，两人节奏不同。
2. 暂停 Editor：动作停止；继续后续播，没有站起来或滑动。进入 S02 后二人继续工作。
3. 选择跟随或留下并推进到 V04／S04：这两位背景同事隐藏，原 S04 同事演出保持。
4. Restart 回 S01：两位恢复坐姿工作，没有重复人物或旧循环残留。

## 调整动画

资源位于 `Assets/PostOffice/Animations/AmbientWorkers/`，两份 `.anim` 为原生骨骼关键帧，可选中 `NPCs` 后在 Animation 窗口查看／编辑。没有运行时 IK 或外部动画依赖。`PostOfficeAmbientWorkers` 的每位 Worker 可换 `Work Loop`、调整 `Start Offset`；两份循环只驱动自己的角色路径，不能直接交换给另一人物。

`Tools > PostOffice > Configure seated working NPCs` 会从原角色 prefab 重新烘焙并按当前椅面配置，覆盖这两份循环及场景坐姿。**手动改过动画后不要重跑该工具**；需要重烘焙前先按 AGENTS.md 确认资源与场景均 checkout。桌面高度／动作幅度在 Editor 工具中集中配置，家具和碰撞不会被移动。

本批验证证据位于实际 `Library/CodexPostOfficeAmbientWorkers_20261023/`，不纳入 Perforce。提交由 Henry 审核执行。
