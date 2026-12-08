## ADDED Requirements

### Requirement: 第四与第八节点分别以两拍字幕显示
Q2 SHALL 保留原 13 个剧情节点及其语义顺序，将第 4、8 节点各拆为两个独立字幕节拍；第 2 节点的三个既有节拍保留，完整对白合计 17 拍。第 4 节点 SHALL 在英文 “with his family.” 后、中文“跟家人来这里度假。”后切换字幕；第 8 节点 SHALL 在英文 “all these years.” 后、中文“我一直带着那枚徽章。”后切换字幕。正文和引用的开闭引号 SHALL 按原有顺序连续保留，每拍均显示原说话人。

各拍 SHALL 按自己的文本长度计算默认阅读时长；若制作者已指定原节点总时长，两个子拍 SHALL 各使用该时长的一半。子拍 SHALL 各自接受既有左键推进，暂停及语言切换沿用现有行为。原节点的动作通知 SHALL 只在首拍开始时触发，后半句不重复动作；最终完成仍等待原第 13 节点及稳定持物。

#### Scenario: 第四节点分两拍
- **WHEN** Madeleine 回忆小男孩来度假
- **THEN** 先独立显示 “Of course! About fifteen years ago, a little boy came here on holiday with his family.”，再显示 “Such a shy child. Always keeping to himself, thinking he couldn’t do anything right.”，之后才进入原第 5 节点；中文在相应语义边界切换

#### Scenario: 第八节点分两拍
- **WHEN** Madeleine 读到 Theo 一直带着徽章的感谢信
- **THEN** 先显示 “You may not remember me, but I’ve kept that badge with me all these years.”，再显示 “Whenever I felt I wasn’t good enough, I remembered what you said.”，原引用开头保留在首拍、结束保留在次拍，之后才进入原第 9 节点；中文对应拆分

#### Scenario: 子拍时序与动作
- **WHEN** 玩家等待自动推进或单击推进这两个节点的子拍，或期间暂停、切换语言
- **THEN** 各子拍独立阅读和推进，原节点动作只在首拍触发一次；暂停冻结、语言切换刷新当前子拍，原剧情顺序和完成门槛保持
