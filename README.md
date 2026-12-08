# The Undelivered

《The Undelivered》是 Carnegie Mellon University Entertainment Technology Center 的 2026 年秋季团队项目，Unity 工程代号为 **I'mPossible**。玩家扮演邮局职员 Bodhi，接手 Emilia 未完成的投递，在三章故事中检查、分拣并送出信件，最后由码头选择决定回到邮局看到的尾声。

![从实机盖章和自动入篮接入场内演出](media/post-office-gameplay.gif)

## 在另一台电脑运行

1. 安装 Git、[Git LFS](https://git-lfs.com/) 和 [Unity Hub](https://unity.com/download)。在 Hub 中安装 **Unity 6000.3.23f1**。下载需要登录有权访问本私有仓库的 GitHub 账号。
2. 检出工程并下载大文件。GitHub Desktop 也可用于 Clone。

   ```powershell
   git lfs install
   git clone --no-checkout https://github.com/Wan9hLin/the-undelivered-portfolio.git
   cd the-undelivered-portfolio
   git checkout main
   git lfs pull
   ```

3. 在 Unity Hub 选择 **Add project from disk**，添加仓库内的 **`I'mPossible`** 文件夹。首次导入需要联网解析 Packages 并生成 `Library/` 缓存。
4. 打开 [PostOffice.unity](I'mPossible/Assets/Scenes/PostOffice.unity)，进入 Play Mode 后点击游戏开始界面的 **Play**。
5. 如果需要 Windows 可执行文件，在 **File → Build Profiles** 选择 Windows x64，检查正式场景列表后执行 **Build And Run**。正式顺序是 `PostOffice → Ch2_Dev_withNPCs → Ch3_Dev_withNPCs`，尾声重新加载 `PostOffice`。 [EditorBuildSettings.asset](I'mPossible/ProjectSettings/EditorBuildSettings.asset)

工程包含约 4 GiB 的原始资源，首次下载和导入需要时间及额外磁盘空间。若 GitHub 下载的 ZIP 中大文件只有指针，请使用上面的 Git LFS 检出命令。 [Git LFS 说明](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-git-large-file-storage)

## 技术资料

| 查找内容 | 入口 |
| --- | --- |
| 完整 Unity 工程 | [Assets](I'mPossible/Assets/)、[Packages](I'mPossible/Packages/)、[ProjectSettings](I'mPossible/ProjectSettings/) |
| 邮局、街区、码头与双结局源码入口 | [技术索引](docs/engineering-notes.md) |
| OpenSpec、项目技能和测试 | [开发工作流](docs/development-workflow.md) |
| 设计、范围与历史 | [游戏设计](docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划](docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[主规格](I'mPossible/openspec/specs/)、[变更及归档](I'mPossible/openspec/changes/) |
| 分工与个人项目记录 | [Henry 项目总结](I'mPossible/Docs/Henry_TheUndelivered_FinalSummary.md)、[旧作品集代码摘选](samples/) |

让 AI 帮你解释游戏技术时，在 Codex 或其他编辑器中打开**整个仓库根目录**。根目录的 [AGENTS.md](AGENTS.md) 指向正式场景、关键脚本、规格与设计文档。

## 团队

Henry Wang 负责邮局玩法与系统整合。Kexiang Shuai 负责街区、投递及码头。Felix Choi 负责叙事、UI/UX 和场内演出。Ivy Hu 负责美术与环境。Zhimiao Sun 负责制作、音效与视频。 [项目官网](https://projects.etc.cmu.edu/im-possible/) · [CMU ETC 项目页](https://etc.cmu.edu/our-work/projects/finder/impossible)
