# Q1：从中央剧院旧址找到老放映员

依据：2026-10-03 用户确认的新路线及对白。取代旧的“剧院告示牌／手写信箱直接提供 302”流程。

路线：洗衣店老板 → 便利店敲门问路 → 查看信封确认住宅 302 → 黄色公寓坏信箱 → 公寓公共入口敲门 → 老放映员回忆并收信。

## 场景接线

- Convenience Building / Convenience Door 支持旧场景字段迁移；若为空，Awake 只查找已提供模型 Laundry 同级的 Conv 及其 Door_MapleMart_Right。其他场景应显式绑定 Inspector；不创建替代建筑。
- Apartment Door 仍绑定 Apart/Door_House_Left，作为公寓公共入口，而不是三楼 302 的独立房门。
- 便利店老板在运行时复制现有洗衣店角色模型，只创建本次任务的演出实例，不改其 Prefab。
- Mailbox Collider 使用用户已绑定的场景信箱。检查展示实际模型的副本，不再展示剧院名牌纸片；已有信箱门片在运行时倾斜，禁用时恢复。
- Emilia 便条改为“从老中央剧院附近问起”；信封把 302 明确列为住宅房号，其余地址模糊。

## 对话

动作：便利店门前按 E 后等待短暂回应，门打开，老板走到门外。第一段末尾博迪说“应该是……302”，随后显示信封；点击或 Esc 收起后继续确认与道谢。完整问路结束才记录 FLAG_Q1_TALKED_CONVENIENCE。

坏信箱展示后收起，博迪说两句独白；独白结束后记录 FLAG_Q1_SAW_MAILBOX 并允许敲公寓入口。CAP_Q1_MAILBOX 记录这次实际看到的坏信箱。

老人出门后先确认身份，看寄件人停顿约三秒，再讲过去。持信画面保存成功后才提交投递结果。离开对话范围取消未完成尝试，可返回重试；完成后离开关门。

### LAUNDRY

| ID | 说话人 | 中文 | English |
|---|---|---|---|
| DLG_Q1_LAUNDRY_01 | 博迪 | 打扰一下。您知道中央剧院在哪儿吗？ | Excuse me. Do you know where Central Theatre is? |
| DLG_Q1_LAUNDRY_02 | 洗衣店老板 | 中央剧院？早就没了。 | Central Theatre? It has been gone for years. |
| DLG_Q1_LAUNDRY_03 | 洗衣店老板 | 就是这儿。我们这家洗衣店，建在它原来的地方。 | Right here. This laundry was built where it used to stand. |
| DLG_Q1_LAUNDRY_04 | 博迪 | 我在找以前在那里工作的放映员。您知道他现在住哪儿吗？ | I am looking for its former projectionist. Do you know where he lives now? |
| DLG_Q1_LAUNDRY_05 | 洗衣店老板 | 那位老人啊……我不清楚。 | The old gentleman? I am not sure. |
| DLG_Q1_LAUNDRY_06 | 洗衣店老板 | 你问问隔壁便利店的老板吧。 | Try the convenience store next door. |
| DLG_Q1_LAUNDRY_07 | 洗衣店老板 | 他在这条街上待得久，应该认识。 | The owner has been on this street a long time. He should know him. |
| DLG_Q1_LAUNDRY_08 | 博迪 | 好，谢谢您。 | All right. Thank you. |

### CONVENIENCE

| ID | 说话人 | 中文 | English |
|---|---|---|---|
| DLG_Q1_CONVENIENCE_01 | 便利店老板 | 来了。有什么事吗？ | Coming. What can I do for you? |
| DLG_Q1_CONVENIENCE_02 | 博迪 | 我想问一下，中央剧院以前的放映员，现在住在哪儿？ | Do you know where the former Central Theatre projectionist lives? |
| DLG_Q1_CONVENIENCE_03 | 便利店老板 | 哦，他还住在老剧院对面那片街区。 | He still lives across the street from the old theatre. |
| DLG_Q1_CONVENIENCE_04 | 便利店老板 | 看见那栋黄色的老公寓了吗？他就住那儿。 | See that old yellow apartment building? That is where he lives. |
| DLG_Q1_CONVENIENCE_05 | 便利店老板 | 不过具体哪一间，我就不知道了。 | I cannot tell you which apartment, though. |
| DLG_Q1_CONVENIENCE_06 | 博迪 | 应该是……302。 | It should be... 302. |

### CONVENIENCE_END

| ID | 说话人 | 中文 | English |
|---|---|---|---|
| DLG_Q1_CONVENIENCE_END_01 | 博迪 | 嗯，信封上写着 302。 | Yes. Room 302, on the envelope. |
| DLG_Q1_CONVENIENCE_END_02 | 便利店老板 | 那就去那儿问问吧。我前几天还见过他。 | Go and ask there. I saw him just a few days ago. |
| DLG_Q1_CONVENIENCE_END_03 | 博迪 | 谢谢。 | Thank you. |

### MAILBOX

| ID | 说话人 | 中文 | English |
|---|---|---|---|
| DLG_Q1_MAILBOX_01 | 博迪（自言自语） | 信箱坏了。 | The mailbox is broken. |
| DLG_Q1_MAILBOX_02 | 博迪（自言自语） | 敲敲门吧。看看有没有人应。 | I should knock. See if anyone answers. |

### ELDER

| ID | 说话人 | 中文 | English |
|---|---|---|---|
| DLG_Q1_ELDER_01 | 老人 | 找谁啊？ | Who are you looking for? |
| DLG_Q1_ELDER_02 | 博迪 | 您好。我找住在 302 的那位先生。他以前是中央剧院的放映员。 | Hello. I am looking for the gentleman in room 302. He used to be the projectionist at Central Theatre. |
| DLG_Q1_ELDER_03 | 老人 | 我就是。 | That is me. |
| DLG_Q1_ELDER_04 | 老人 | 有我的信？ | Is there a letter for me? |
| DLG_Q1_ELDER_05 | 博迪 | 是。有一封一直没能送到您手里。 | Yes. This one never made it to you. |
| DLG_Q1_ELDER_06 | 老人 | ……是她啊。 | ...It is from her. |
| DLG_Q1_ELDER_07 | 博迪 | 您认识她？ | You know her? |
| DLG_Q1_ELDER_08 | 老人 | 认识。以前一起在剧院工作。 | I do. We used to work at the theatre together. |
| DLG_Q1_ELDER_09 | 老人 | 我在楼上的放映室，她在楼下卖票。 | I ran the projector upstairs. She sold tickets below. |
| DLG_Q1_ELDER_10 | 老人 | 最后一场散了，她就到楼梯口喊我。 | After the last show, she would call for me from the stairs. |
| DLG_Q1_ELDER_11 | 老人 | 放映机一响，我什么也听不清。她得喊好几遍。 | I could never hear her over the projector. She had to call a few times. |
| DLG_Q1_ELDER_12 | 博迪 | 她在等您下班？ | She waited for you to finish? |
| DLG_Q1_ELDER_13 | 老人 | 嗯。等我把机器关了，一起锁门。 | Yes. She would wait for me to turn it off, then we would lock up together. |
| DLG_Q1_ELDER_14 | 老人 | 那时候，从我这扇窗户还能看见剧院的招牌。 | Back then, I could see the theatre sign from my window. |
| DLG_Q1_ELDER_15 | 老人 | 后来拆了，我倒一直没搬。 | They tore the theatre down. I never moved away. |
| DLG_Q1_ELDER_16 | 老人 | 好久没见过她的字了。 | It has been so long since I saw her handwriting. |
| DLG_Q1_ELDER_17 | 老人 | 总算来了。 | Here at last. |

## Unity Editor 手动验收

1. 进入 CompactDistrict_dev，按 F5 新局，关闭便条。从洗衣店老板开始；完整对话后便利店门才出现 E 敲门。
2. 敲便利店门，确认门开启、老板走出。确认“应该是……302”后出现信封，清楚读到住宅房号 302；点击／Esc 收起后继续问路结尾。
3. 问路中途离开约五米：对白取消、便利店门复位、老板隐藏，未完成问路不解锁信箱。返回重新敲门可重试。
4. 到公寓检查实际信箱模型，确认无旧剧院名牌代理；收起后听完两句独白，才出现公寓入口敲门提示。
5. 敲公寓公共入口，老人出门；听到他承认自己是 302 放映员，认出旧同事名字并回忆日常。完成后 Q1 Hub 显示已交付，仅触发一次完成事件。
6. 老人对白中途离开，任务未完成，信仍归玩家；回到入口可重试，已完成的前段线索保留。
7. F7 检查坏信箱回忆图、F8 检查老人持信图。截图无 Hub、字幕或世界提示。
8. 在便利店开门、信封检查、信箱检查、老人开门／对白时分别按 F5：角色、门、输入锁复位。禁用再启用 Q1，无重复目标或演出实例，问路结果在同一次会话中保留。
9. 切换 EN/ZH，确认对话、便条、信封与收起提示更新。检查中 Esc 收起物件后继续下一段，不能打开暂停菜单。

未运行 Unity 编译命令、PlayMode/EditMode 自动化测试或 Player 构建；上述验收由用户在 Editor 内完成。敲门使用运行时生成的三次短敲击声，没有新增配音或正式角色美术。
