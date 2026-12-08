# The Undelivered 仓库指引

- Unity 工程位于 `I'mPossible/`。先查阅 `I'mPossible/ProjectSettings/ProjectVersion.txt`，使用其中的 Editor 版本。
- 回答当前游戏行为时，从正式构建场景、场景中绑定的组件、运行代码和实际资源引用查起。入口集中在 [技术索引](docs/engineering-notes.md)。
- 设计依据见 [游戏设计](docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划](docs/ImPossible_TheUndelivered_DevPlan_Simple.md)和 `docs/undelivered-design-bible/`。早期方案可能已被替代。核对实现时使用场景和主规格，归档用于追溯。
- 在 `I'mPossible/` 下运行 OpenSpec。主规格在 `openspec/specs/`，规划和验收在 `openspec/changes/`。工作流入口为 [impossible_dev](.agents/skills/impossible_dev/SKILL.md)。
- 此 GitHub 检出使用 Git 和 Git LFS。修改资产时保留并相应更新 `.meta`，资源与引用一同提交。验证和推送按用户请求执行。Perforce CL 号和原工作区规则可见 [历史工作流参考](docs/workflow-reference/)。
