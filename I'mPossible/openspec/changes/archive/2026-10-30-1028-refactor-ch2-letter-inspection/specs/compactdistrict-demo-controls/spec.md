## RENAMED Requirements

- FROM: `### Requirement: ESC 暂停与继续保留原进度`
- TO: `### Requirement: Tab 暂停与继续保留原进度`

## MODIFIED Requirements

### Requirement: 展示行为由街区 demo 配置限定
系统 SHALL 在街区完整双任务模式和显式 Q1-only Demo 模式中共用现有暂停能力，暂停／继续热键 SHALL 为 Tab，Esc SHALL 不再切换暂停。Q1-only 的 Hub 限定与完成后自动收尾 SHALL 继续由 demo 配置控制，不因热键迁移而开放隐藏的 Q2 世界任务或改变投递结果。关闭 demo 配置 SHALL 使用当前完整双任务的 Hub 与出口规则；PostOffice 的正常入口与其输入规则 SHALL 不被本次街区热键修改。

#### Scenario: 完整模式与 Demo 的热键一致
- **WHEN** 制作者分别启用与关闭 Q1-only Demo 配置进入街区
- **THEN** 两种模式均使用 Tab 暂停和继续，Esc 不打开暂停；Demo 仍只开放其既有世界任务范围，完整模式沿用双任务规则

#### Scenario: 关闭 demo 配置
- **WHEN** 制作者关闭 demo 配置并开始街区游玩
- **THEN** Hub 与出口沿用当前双任务规则，Q1-only 自动收尾不启动；Tab 仍可暂停／继续，Esc 用于既有检查关闭，不切换暂停，也不影响 PostOffice 入口

### Requirement: Tab 暂停与继续保留原进度
街区 SHALL 在搜索、读信、其他特写、对白／NPC 演出与完成后接受 Tab 暂停，再次 Tab SHALL 继续。暂停 SHALL 停止移动、镜头、世界交互、检查操作、剧情计时、NPC／门动画、相关声音及既有完成后计时，同时允许暂停菜单交互。继续 SHALL 从原位置、镜头、当前信及其展示阶段、其他特写内容、对白与演出进度恢复，不重复对白、不提交新任务结果。同一次 Tab SHALL 仅触发一次暂停或继续，不关闭信封、不切换信件、不释放底层查看的输入占用。暂停中 Esc SHALL 不关闭底层信封，也不作为继续键。

#### Scenario: 在信封翻面过程中暂停并继续
- **WHEN** 玩家展示或翻转信封时按 Tab，等待后再按 Tab
- **THEN** 暂停期间角度与动作不推进，继续后沿原进度完成拖动／吸附；不得把暂停前的残留按压误判为信外关闭

#### Scenario: 在特写中暂停并继续
- **WHEN** 玩家查看信箱／告示牌等既有特写时按 Tab 后再按 Tab
- **THEN** 暂停菜单正常工作，底层不接收操作；恢复同一检查与控制状态，不错误标记线索或关闭特写

#### Scenario: 在老人演出中暂停
- **WHEN** Henry 或 Madeleine 的对白／接信／回屋动作中按 Tab 并等待后继续
- **THEN** 字幕、声音与动作暂停并接续原阶段，不中断重试或重复完成

#### Scenario: Esc 保持读信关闭职责
- **WHEN** 玩家未暂停且正在稳定读信时按 Esc
- **THEN** 只关闭信封并恢复街区控制，不同时进入暂停；未打开信封时 Esc 仍不触发暂停

### Requirement: 暂停 Canvas 可保存且提供两个按钮
系统 SHALL 使用 `CompactDistrict_dev` 随场景保存的暂停 Canvas，在 Edit 模式可调整布局；暂停时显示且鼠标可点击，游玩时隐藏。Canvas SHALL 保留“重新开始街区”和“前往邮局”两个按钮，不新增第三个继续按钮；Tab SHALL 为继续热键。菜单与已有操作说明中的暂停／继续提示 SHALL 使用 Tab，不能继续指引玩家按 Esc 暂停。菜单 SHALL 覆盖底层交互、拦截点击，文字在支持的 EN／ZH 下可读；画面中 SHALL 只有一份暂停菜单。

#### Scenario: 编辑后重开场景
- **WHEN** 制作者在 Edit 模式调整菜单并保存、重新打开场景再进入 Play
- **THEN** 调整保留，菜单初始隐藏，Tab 打开后两个既有按钮可用，Tab 说明正确且不被 Hub／检查对象遮挡

#### Scenario: 暂停期间输入
- **WHEN** 玩家暂停时移动鼠标、按 WASD／E／数字键／Esc 或点击菜单空白处
- **THEN** 世界、镜头及底层特写均不响应；鼠标可选择菜单按钮，恢复当帧的菜单点击不穿透至场景
