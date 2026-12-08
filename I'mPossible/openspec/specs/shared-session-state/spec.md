# shared-session-state Specification

## Purpose

为多个场景提供同一局内可读写的剧情标志和明确的新局边界，使办公室、街区及后续消费模块能够交接状态，同时在重开时清除旧结果并阻止先前会话的异步操作污染新的游戏过程。

## Requirements

### Requirement: 标志在当前会话内可跨模块读取
系统 SHALL 允许调用方按已声明的稳定 FLAG ID 读写布尔值，未设置值默认为 false；同一会话内模块重新绑定或切换场景 SHALL 保留值。写入同值 SHALL 不重复发布变更通知，未知 key SHALL 返回明确诊断而非创建拼错状态。

#### Scenario: Q1 结果交接
- **WHEN** 某模块设置 FLAG_Q1_SAW_MAILBOX 与 FLAG_Q1_COMPLETE 后，另一模块绑定同一会话
- **THEN** 另一模块可读取这些值；绑定本身不清空它们，也不重复发布完成结果

### Requirement: 只有显式新局清除会话并使旧代结果无效
系统 SHALL 在显式新局时推进会话代数、清除已声明标志并通知关联资源清理；旧代异步结果 SHALL 被拒绝提交。新的 Play 会话 SHALL 初始化干净，即使开发者关闭 Domain Reload；普通场景初始化 SHALL 不隐式重开。

#### Scenario: 旧截图在重开后返回
- **WHEN** 旧局异步捕获在新局开始后才完成
- **THEN** 旧结果不写入新局存储，新局标志保持初始状态且不会收到旧局完成通知

### Requirement: S01 新局与教程状态接入共享会话
S01 SHALL 保留既有分信计数、信件定义和重开流程，并在五封教程有效完成后设置 FLAG_S01_TUTORIAL_DONE；显式 Restart S1 SHALL 清除共享旧局结果再从 V00 开始，而不保留旧 Q1 标志。

#### Scenario: 第二局重新教程
- **WHEN** 玩家在 S01 终点选择 Restart S1
- **THEN** V00、首封 CLOSE、纸鹤和待盖状态恢复；共享教程与 Q1 标志清除，第五封重新有效完成后教程标志才变为 true
