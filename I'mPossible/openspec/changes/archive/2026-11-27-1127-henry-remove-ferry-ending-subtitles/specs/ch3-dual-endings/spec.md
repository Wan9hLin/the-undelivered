## MODIFIED Requirements

### Requirement: 直接进入对应邮局结局

系统 SHALL 在当前局提交双便签选择并完成淡黑后，按该分支进入对应的 PostOffice 结局。Take Ferry SHALL 播放现有岛屿视频及音轨，播放中 SHALL 不显示 Unity 生成的影片字幕或字幕底板，影片完成后单次进入 Worth Delivering。回家 SHALL 直接单次进入 Later。系统 SHALL 维持已选分支和原暂停、重开与失败呈现。

#### Scenario: 去岛选择

- **WHEN** 玩家在当前局提交去岛并完成淡黑
- **THEN** 岛屿视频与原音轨照常播放，整个播放期间无字幕叠层或字幕底板，影片结束后只进入一次本局的 Worth Delivering

#### Scenario: 回家选择

- **WHEN** 玩家在当前局提交回家并完成淡黑
- **THEN** 单次进入本局的 Later，期间不播放岛屿视频，Later 自身的对白照常显示

#### Scenario: 岛屿视频暂停或重开

- **WHEN** 岛屿视频播放中暂停、恢复或重开
- **THEN** 暂停与恢复保持影片和音轨的播放位置，恢复时不显示字幕层，重开后旧影片和音轨清理
