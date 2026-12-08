# S02 留下分支的可忽略手机消息

2026-10-26，Henry确认在implement-h3-postoffice-chapter-one实施。本项覆盖旧的“第5～10秒自动显示Emilia正文”：留下工作仍约15秒，正文现在须点击手机才可见。对应GameDesign S02.4b；S04周五手机演出保持独立。

## 已配置对象

- H3 Chapter Flow上的PostOfficeS02PhoneMessage；S02Controller.phoneMessage绑定该组件。
- H3 Chapter Flow/S02 Message Phone：复制当前S04手机的Nokia可见模型，保留其网格和材质资源；独立实例，初始隐藏，位置与当前S04手机一致。BoxCollider为Trigger、Ignore Raycast层，仅用于本组件的点击查询，不增加实体行走碰撞。
- Presentation/S02 Phone Notification：底部浅黄色来信通知，正文不在这里泄露。
- Presentation/S02 Phone Reading Overlay：遮罩外部点击区、沿用的S02 Message面板和右上角X；无关闭操作提示。原messageText继续使用OST_S02_MSG，通知按2026-10-27修订固定英文，原HINT_S02_EMILIA_MESSAGE本地化key保留。

手机在Stay开始时显示，约第5秒开始轻微震动，通知持续到打开或阶段结束。点击拿起即停震，约0.3秒浮到相机前后显示原英文正文；X或面板外点击约0.25秒放回且不可再次打开。打开手机的同次鼠标按压不会误关闭新面板。忽略手机不显示正文；一直阅读也不暂停工作，进入V04时自动清理手机和自身控制占用。

没有新增声音或语音；时间轴、消息文字内容、分支互斥及原S04手机保持。实际验收证据在本地Library/CodexH3S02Phone_20261026，结果以H3 tasks第18节为准。

点击查询忽略玩家本座位的chairCollider代理，其他实体遮挡仍有效；保留所有原家具碰撞。阅读卡重挂父节点后显式保持局部缩放为1，手机拿起朝向已按实际截图校准，震动使用可暂停时钟。

本轮回归发现S04原自然坐姿的注视射线也会被椅子代理遮挡，禁用新S02组件后仍相同；无遮挡预览视角下原手机震动和语音UI正常。该原有坐姿问题保留在H3原9.2待办，未在本项改动S04逻辑。

## 2026-10-27 修整

手机仅在未读通知时震动，点击拿起即停震，拿起／阅读／放回均保持稳定。底部固定只显示英文 `New message from Emilia.`，字体与S01信件教程一致；点开收起通知，消息正文、关闭操作和15秒工作时钟保持。

进入S02的5:47前在黑幕下隐藏已绑定的 `S1 Opening/Emilia Coffee Cup`，整个S02均隐藏；S04准备白天时恢复原显隐。Restart仍由S01原逻辑控制咖啡杯出现，不影响其他咖啡杯、原S04手机或美术摆放。场景通知字体引用已同步，当前配置无需重建。

## 调节与重建

当前场景已由Editor工具配置并保存，无需用户手工挂载。Pickup Seconds／Return Seconds控制拿放时间，Inspection Distance／Scale控制镜头前显示，Vibration Metres控制轻微震动。模型是S02稳定根下的子对象，以后可替换Visual而保留逻辑根。

新场景需要重建时，先确认场景checkout，在非Play的PostOffice执行菜单ImPossible/PostOffice/H3/Configure optional S02 phone message。工具检测到现有配置会拒绝重复创建，不自动覆盖。保留原S04对象，配置新根BoxCollider覆盖当前模型的局部包围盒。

## 手动验证

1. 跟随分支不出现S02手机通知。留下时手机立即就位，前5秒不能打开；第5秒震动且只见New message from Emilia.。
2. 点击手机立即停止震动，确认浮到当前镜头中心并保持稳定，原文Emilia: Found it. Someone's there.可读。先点消息面板内部应保持；再分别试右上角X和面板外关闭，两种方式需不同新局验证。底部通知使用与S01教程相同的字体，且只有New message from Emilia.。
3. 关闭后手机回原位、不再震动、不能再次点击。忽略手机不显示正文；一直不关闭则仍在原约15秒工作结束后进入V04，UI／模型不残留。
4. 拿起／阅读／放回时Restart、禁用或取消，应清旧模型与输入占用。暂停不误触关闭或继续动画。进入S04后检查原手机显示、周五震动及注视语音UI仍正常。
