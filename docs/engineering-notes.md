# 技术索引

判断正式版本的行为时，以启用场景中的实际绑定为准。Unity 场景里的序列化配置可以覆盖 C# 默认值。 [正式场景列表](../I'mPossible/ProjectSettings/EditorBuildSettings.asset)

| 系统 | 代码与场景入口 |
| --- | --- |
| S01 开场与分信 | [PostOffice 场景](../I'mPossible/Assets/Scenes/PostOffice.unity)、[S1OpeningController](../I'mPossible/Assets/Scripts/PostOffice/S1/S1OpeningController.cs)、[S1RunState](../I'mPossible/Assets/Scripts/PostOffice/S1/S1RunState.cs)、[PostOfficeMailDeck](../I'mPossible/Assets/Scripts/PostOffice/Common/PostOfficeMailDeck.cs) |
| S02/S03 演出与出门选择 | [InGameFlowBridge](../I'mPossible/Assets/InGameAnimation/Flow/InGameFlowBridge.cs)、[章一控制器](../I'mPossible/Assets/Scripts/PostOffice/H3/PostOfficeChapterOneController.cs)、[视频交接](../I'mPossible/Assets/Scripts/PostOffice/H3/PostOfficeChapterVideoController.cs) |
| S04 工作周 | [WeekGame](../I'mPossible/Assets/InGameAnimation/Week/Scripts/WeekGame.cs)、[工作周交接](../I'mPossible/Docs/H3S04AutomaticMontage.md) |
| S05/S06 取包和离开邮局 | [V06 接桥](../I'mPossible/Assets/Scripts/PostOffice/H4/PostOfficeS05V06Bridge.cs)、[S06 控制器](../I'mPossible/Assets/Scripts/PostOffice/H4/PostOfficeS06Controller.cs)、[取包交接](../I'mPossible/Docs/H4SimplifiedS06.md) |
| 街区问路与两条投递任务 | [正式街区场景](../I'mPossible/Assets/Scenes/Ch2_Dev_withNPCs.unity)、[Q1](../I'mPossible/Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs)、[Q2](../I'mPossible/Assets/Scripts/CompactDistrict/Q2DeliveryController.cs)、[街区入口](../I'mPossible/Assets/Scripts/CompactDistrict/StreetChapterTwoIntroController.cs) |
| 蓝屋、码头和选择 | [正式第三章场景](../I'mPossible/Assets/Scenes/Ch3_Dev_withNPCs.unity)、[蓝屋调查](../I'mPossible/Assets/Scripts/Chapter3/Chapter3BlueHouseInvestigation.cs)、[最终选择](../I'mPossible/Assets/Scripts/Chapter3/Chapter3FinalChoice.cs)、[岛屿影片](../I'mPossible/Assets/Scripts/Chapter3/Chapter3IslandCutscene.cs) |
| S10 两条尾声 | [第三章发送端](../I'mPossible/Assets/Scripts/Chapter3/Chapter3PostOfficeTransfer.cs)、[邮局接收端](../I'mPossible/Assets/Scripts/PostOffice/H5/PostOfficeS10Entry.cs)、[尾声状态](../I'mPossible/Assets/Scripts/PostOffice/H5/PostOfficeS10Controller.cs)、[最终 Anim02 呈现](../I'mPossible/Assets/InGameAnimation/Anim02/Scripts/Anim02Bridge.cs) |
| 共用状态、暂停与本地化 | [GameSessionState](../I'mPossible/Assets/Scripts/Shared/Session/GameSessionState.cs)、[SharedGameSession](../I'mPossible/Assets/Scripts/Shared/State/SharedGameSession.cs)、[邮局暂停](../I'mPossible/Assets/Scripts/PostOffice/Common/PostOfficePauseMenu.cs)、[本地化资源](../I'mPossible/Assets/Resources/Localization/) |
| 声音与对白 | [Timeline 声音清单](../I'mPossible/Assets/InGameAnimation/Anim01/Audio/CH1_SoundCues.json)、[邮局事件音](../I'mPossible/Docs/PostOfficeEventAudio.md)、[NPC VO 素材](../I'mPossible/Assets/Resources/Sounds/NPCDialogue/) |

## 章节交接

- S01 正确盖章后信件自动飞入对应篮子，进度在落篮时更新。开场第五封落篮后接入 V01、Anim01 和 V02 场内演出。
- S04 正式工作周由新版 WeekGame 推进，周五结算可进入周六或按 R 重玩。历史 OpenSpec 记录中也保留过自动蒙太奇方案。
- V06 接 S06，收起三封信后门打开，到出口加载街区。街区两个任务结束后经 V08 进入第三章。
- 搭船先播放 V10_A，再进入 Worth Delivering。回家进入 Later。两个尾声使用同一邮局场景，发送和消费请求与当前游戏代次绑定。最终 Anim02 Timeline 响应 S10 的事件，协调镜头、手部和信件画面。

[开发工作流](development-workflow.md) · [完整项目事实总结](../I'mPossible/Docs/Henry_TheUndelivered_FinalSummary.md)
