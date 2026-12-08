## Purpose

为 Ch3 玩家已经提交的去岛或回家选择提供可靠的 PostOffice 双结局交接合同，保证选择与下游结局一致、同一局进度保留，并明确异步加载接受、演出启动及实际完成的区别，以及重复请求、旧回调和失败时的可恢复行为。

## ADDED Requirements

### Requirement: 直接进入对应邮局结局

系统 SHALL 在双便签选择提交并完成淡黑后直接进入 PostOffice 对应结局；去岛 SHALL 对应 WorthDeliver，回家 SHALL 对应 Later。系统 SHALL 不在 Ch3 先播放独立 V10_A／V10_B，不默认覆盖为另一结局。

#### Scenario: 去岛选择
- **WHEN** 玩家在当前局提交去岛并完成淡黑
- **THEN** 单次进入 PostOffice 的 WorthDeliver 结局

#### Scenario: 回家选择
- **WHEN** 玩家在当前局提交回家并完成淡黑
- **THEN** 单次进入 PostOffice 的 Later 结局

### Requirement: 同局单次交接

系统 SHALL 保留原会话代数、已完成投递和 Ch3 已提交分支；正式到达 SHALL 优先于目标场景的 Editor 预览。重复、旧代或已经消费的请求 SHALL 不覆盖已接受选择或再次进入。

#### Scenario: 目标预览设置相反
- **WHEN** PostOffice 的 Editor 预览为相反结局时正式提交
- **THEN** 仍进入玩家选择的 RuntimeArrival 结局且不开始新局或播放 V00

#### Scenario: 重复与旧回调
- **WHEN** 收到重复请求、重开前的回调或已经消费的同局请求
- **THEN** 不产生第二次加载，不改变已接受分支

### Requirement: 加载失败可恢复

系统 SHALL 区分加载请求已接受与目标演出实际启动；交接等待时维持遮挡和输入隔离。请求被拒绝或加载失败 SHALL 保留已选分支、给出明确诊断和重开入口，不自动改选或伪造完成。

#### Scenario: 请求未接受
- **WHEN** 当前入口返回未接受或必需配置缺失
- **THEN** 显示交接失败而不永久困在无提示黑屏，玩家可重开，无另一分支被启动

#### Scenario: 正式到达
- **WHEN** 场景异步加载结束
- **THEN** 验证目标从 RuntimeArrival 使用相应结局启动，而不把场景名或加载完成本身当作整段结局完成

### Requirement: 下游结局所有权和验证边界

系统 SHALL 将邮局演出交给既有结局流程，切换中清理 Ch3 所拥有的提示、UI、声音与输入状态，不重写邮局道具或剧情。素材与叙事差距 SHALL 单独记录，不以入口可用冒充全部故事和片尾验收完成。

#### Scenario: 场景切换和两套道具
- **WHEN** 从 Ch3 正式到达任一邮局结局
- **THEN** Ch3 UI 不残留，目标只启用所选便条／信堆组，并能按现有流程继续至完成
