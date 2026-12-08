# Chapter 2 · 两个投递任务剧情稿

范围修订：2026-10-28。第二章只包含 Q1 电影院放映员和 Q2 玫瑰石两个投递故事。Q1 为 Henry／Clara 共同经营剧院、卖剧院筹钱治病；Q2 为 Madeleine／Theo 的玫瑰石徽章与感谢信。完整模式允许两项自由排序，当前独立 Demo 的世界投递仍仅开放 Q1。设计、代码实施和用户验收分别记录。

## 阅读说明

- 本文同步自项目内 `../I'mPossible/Docs/Chapter2_DeliveryQuests_Story.md` 的新版两个故事，结合已确认的双任务、Q1 线索／演出、Q2 徽章演出及 2026-10-28 读信决定。人物关系和下列对白不沿用旧任务剧情。
- Q1：Rue Berri 中央剧院旧址→洗衣店问路→便利店确认黄色公寓／302→坏信箱两句独白→公寓公共入口→Henry 20 句接信故事。查看信封不提供新住址，不替代问路或信箱条件。
- Q2：Rue Rose 的手工制品店；Madeleine Moreau 与 Theo Martin。按 13 句顺序揭示徽章、十五年前的鼓励、信纸和联系方式；第 13 句结束且持稳后提交完成。
- 玩家编号 1／Q1 对应电影院，2／Q2 对应玫瑰石。实现身份为 Q1／ROSE_BADGE；旧枚举、语言键或历史脚本不代表第三、第四个活动任务，也不作为本轮发信、Hub、热键、世界入口或完成门槛。
- **读信交互（已确认设计、待实施）**：1／2 直接展示用户提供的已盖章实体信封，复用 Ch1 横向拖动与松手吸附；便条直接位于信封材质中，不提供独立 Note 入口。信外点击或 Esc 收起并恢复街区操作；Tab 暂停／继续。查看由独立 controller 管理，不放入 Q1／Q2 剧情控制器。
- 手动读信不修改交付或任务已读状态，现有任务进入时的剧情便条补特写仍按原业务规则。资源、实现和手动验收以各 change 实际记录为准，不因剧情稿存在而宣称已实现。
- 后续 S08 的双故事回忆映射尚未定义，另行设计，不使用旧剧情画面填充，也不据此宣称后续主线已联调完成。

## 共同背景与情感顺序

Emilia去世后，Bodhi接过她留下的包与未送达的信，沿着她的便条走进街区。当前 Street 独立演示用图片导览呈现事故、送别、空房、遗留信件和出发的决定；它与旧设计中在邮局储物柜接过包的入口不同。

| 任务 | 人物关系 | 剧情结果 | 情感作用 |
|---|---|---|---|
| Q1 · 电影院 | 老放映员 Henry 与昔日售票员 Clara | 信终于交到本人手里 | 看见失效地址背后仍然存在的人，获得温暖的回应 |
| Q2 · 玫瑰石 | 老太太店主 Madeleine 与十五年前受她鼓励的 Theo | 老板收到徽章与感谢信，并得知对方的联系方式 | 看见一句鼓励如何在多年后仍支撑着另一个人 |

## 街区地图与街道名称

地图涉及以下五条街道。Street 为地图上的纵向道路，Rue 为横向道路；名称按下表统一使用。

| 街道名称 | 地图方向 |
|---|---|
| St. Louis Street | 纵向 |
| St. Catherine Street | 纵向 |
| Rue Notre-Dame | 横向 |
| Rue Berri | 横向 |
| Rue Rose | 横向 |

任务地点：Q1 的中央剧院旧址位于 Rue Berri，现为洗衣店；Q2 的收件房屋位于 Rue Rose。

## Q1 · 从中央剧院旧址找到老放映员
故事：Henry 与 Clara 一手经营起中央剧院，他负责放映，她负责售票。Clara 生病后离开小镇，前往外地治疗；Henry 为筹措她的治疗费用卖掉剧院，剧院随后被拆除。为了让 Clara 安心治病，他没有告诉她卖掉剧院的事，也迟迟没有告知搬家后的新地址。Clara 不知道剧院已拆，仍向旧址寄信。

### 场景与人物

地点是 Rue Berri 上的一段生活街区：中央剧院旧址位于这条街，洗衣店建在剧院原址，旁边有便利店，街对面是黄色老公寓。公寓旁有损坏的信箱。Bodhi最终敲的是公寓公共入口，不是已进入楼内的 302 房门。

出场人物：Bodhi、洗衣店老板、便利店老板、老放映员 Henry。寄件人 Clara 是与 Henry 共同经营剧院的昔日售票员，因病赴外地治疗，只存在于信件与 Henry 的回忆中，没有现场出场。关键道具是Emilia的便条、写着旧中央剧院地址的信封、坏信箱及交给老人的信。

信封上的投递地址为“Rue Berri · 中央剧院 · 楼上放映室”，不写公寓地址或 302。寄信人以为老人仍在剧院工作，并不知道剧院已经拆除。老人过去也住在剧院楼上的小屋，卖掉剧院、剧院拆除后才搬到附近公寓。他担心 Clara 知道筹钱的来由后无法安心治病，因而隐瞒卖剧院的事；告知新地址又难免谈起搬家的原因，他便一直拖着，想等她身体好些再说，也担心她寄往旧址的信无法送达。玩家必须询问街坊，才能得知黄色公寓与 302。

### 信封与 Note 文字（美术资产）

**信封：**

```text
收件人：Henry
地址：Rue Berri · 中央剧院 · 楼上放映室
寄件人：Clara

邮局盖章：UNDELIVERED
```

**Emilia的 Note：**

```text
中央剧院已经拆了。
Henry 以前在那里做放映员。
去旧址附近问问，也许还有人认识他。
```

邮局原 CLOSE（关闭）章更名为 UNDELIVERED（未送达）；Q1 信封使用 UNDELIVERED 章。其余三种章仍为 DELIVER、HOLD、RETURN。

信封与 Note 均不出现黄色公寓或 302；新住址由便利店老板提供。

### 1. 在洗衣店询问旧剧院

Bodhi接近洗衣店交互点，与老板交谈。老板进入对话姿态；对话结束后回到原有姿态。玩家先得知剧院已消失，再从邻里关系得到下一条线索。
| Dialogue ID | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| DLG_Q1_LAUNDRY_01 | Bodhi | Excuse me. Do you know where the Central Theatre is? | Continue the conversation. |
| DLG_Q1_LAUNDRY_02 | Laundry owner | The Central Theatre? That’s been gone for years. | Continue the conversation. |
| DLG_Q1_LAUNDRY_03 | Laundry owner | It was right here. This laundry was built where it used to stand. | Continue the conversation. |
| DLG_Q1_LAUNDRY_04 | Bodhi | I’m looking for the projectionist who used to work there. Do you know where he lives now? | Continue the conversation. |
| DLG_Q1_LAUNDRY_05 | Laundry owner | The old gentleman? I’m afraid I don’t know. | Continue the conversation. |
| DLG_Q1_LAUNDRY_06 | Laundry owner | Try the convenience store owner next door. | Continue the conversation. |
| DLG_Q1_LAUNDRY_07 | Laundry owner | He’s been on this street a long time. He should know him. | Continue the conversation. |
| DLG_Q1_LAUNDRY_08 | Bodhi | All right. Thank you. | End the conversation. |

### 2. 敲便利店门，确认公寓与房号

Bodhi完成前一段问路后，到便利店门前敲门。门打开，老板从室内经门口走到站位，再开始对话。公寓位置和 302 房号都由老板提供；删除原先从信封确认 302 的强制检查环节。玩家若查看信封，只能看到旧剧院地址。

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Store owner | Coming. What can I do for you? | Walk to the doorway and look at Bodhi. |
| 2 | Bodhi | I’m looking for the Central Theatre’s old projectionist. I have a letter, but it’s still addressed to the theatre. | Explain the visit. |
| 3 | Store owner | Oh, him. He moved across the street after they pulled the theatre down. | Recall Henry. |
| 4 | Store owner | There’s an old yellow apartment building in the block behind here. He’s in 302. | Indicate the building and apartment number. |
| 5 | Bodhi | The yellow building, Apartment 302? | Confirm the address. |
| 6 | Store owner | That’s right. I saw him just a few days ago. | Confirm that Henry still lives there. |
| 7 | Bodhi | All right. Thank you. | Leave for the apartment building. |

### 3. 查看坏信箱，转向公寓入口

Bodhi来到公寓，查看实际的坏信箱模型。收起检查画面后说出两句独白。第二句触发视角朝公寓门转动；独白完成后才开放敲门交互。
| Dialogue ID | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| DLG_Q1_MAILBOX_01 | Bodhi | The mailbox is broken. | Close the mailbox inspection view. |
| DLG_Q1_MAILBOX_02 | Bodhi | I’ll knock. See if anyone’s home. | Turn the view toward the shared entrance. |

### 4. 老人走出门，确认身份并接信

Bodhi敲公寓公共入口。门打开，老人从室内走出来，站稳后看向来访者。Bodhi先问他是否认识 302 的住户，老人回答自己就是。Bodhi说明信寄到了旧剧院，并递出信。老人接稳后低头辨认字迹，停顿，再讲起往事。

以下为新版对白与表演节拍。接信、辨认、回忆与最后持信的动作需在后续实现中对应到新台词，不再沿用旧版台词序号直接触发。

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Bodhi | Hello. Do you happen to know the gentleman in Apartment 302? | Look at Henry as he steps outside. |
| 2 | Old Man | That’s me. Can I help you? | Stop walking. |
| 3 | Bodhi | I have a letter for you. It was addressed to the Central Theatre. I had to ask at the shops nearby to find you. | Offer the letter. |
| 4 | Old Man | …Clara. | Accept the letter, recognise the handwriting, and pause. |
| 5 | Old Man | Still sending them there. | Gently smooth the envelope. |
| 6 | Bodhi | Did she work at the theatre too? | Look at Henry. |
| 7 | Old Man | Yes. I ran the projector; she sold the tickets. When we were short of hands, we’d sweep up together after the last show. | Smile a little. |
| 8 | Old Man | When we first opened, we had to do everything ourselves. Put those seats in one row at a time. | Look away, remembering. |
| 9 | Bodhi | So you started the theatre together. | A brief pause. |
| 10 | Old Man | We did. Spent most of our lives working there. I even lived in that little room upstairs. | Recall it quietly. |
| 11 | Old Man | Then she got ill. The hospital here couldn’t treat her, so she had to leave town. | Let the smile fade. |
| 12 | Old Man | Treatment costs money. So I sold the theatre. | Look down at the letter; speak matter-of-factly. |
| 13 | Bodhi | She doesn’t know? | Ask softly. |
| 14 | Old Man | I never told her. If she knew where the money came from, she’d only worry. | Pause. |
| 15 | Old Man | They pulled the theatre down after that, and I moved here. Never told her the new address either. | Gesture slightly toward the apartment building. |
| 16 | Old Man | She’d ask why I’d moved, and then I’d have to tell her about the theatre. I kept thinking I’d wait until she was a little better. | Rest a finger on the old address. |
| 17 | Bodhi | So she still thinks you’re living upstairs by the projection room. | Glance at the envelope. |
| 18 | Old Man | Yes. She’s still writing to the old place, and I’m not there anymore. | A moment of silence. |
| 19 | Old Man | I thought this one might never reach me. | Look at the sender’s name again; relax. |
| 20 | Old Man | Thank you. For going to all that trouble to find me. | Look up at Bodhi and hold the letter in both hands. |

Bodhi没有追加总结。老人仍未拆信，双手拿着信停留片刻。情绪顺序为：认出字迹、回忆共同经营剧院、透露卖剧院筹钱治病、庆幸信仍送到了。此处不交代 Clara 的病情结果，情绪落在老人终于收到她的消息。

### 5. 投递结束与离场

老人不拆信，双手留住信件。持信姿态稳定且回忆画面保存成功后，任务才记为完成，屏幕角落出现“任务完成”。

当前 Demo 在完成后等待约五秒，再让老人带信转身回屋；再过约五秒打开暂停菜单。这是现有 Demo 的收尾，不采用旧文档中的“二十秒后自动返回邮局”。完整模式则在玩家离开交谈范围后让老人回屋。

中途走出交谈范围会取消本次未完成的投递，信仍归玩家；返回后可以重试。已完成的问路线索保留。此为交互恢复规则，不额外添加老人责怪玩家的台词。

## Q2 · 那朵玫瑰，真的开了

### 场景与人物

收件地点为 Rue Rose 上的一家手工制品店，地图中已确定的这栋房屋即为店铺。出场人物为Bodhi与店铺老板 Madeleine Moreau，一位经营手工制品店的老太太。寄件人 Theo Martin是约十五年前随家人来度假的小男孩，如今已经长大，不在本场景出场。此老板不是 Q1 的便利店老板。

投递背景：Theo 只记得店铺位于 Rue Rose、售卖手工制品，未能在信封上提供明确的店名、门牌号或老板姓名。地址过于模糊，邮递员无法按常规投递流程确定收件地点，因此信件被盖上 UNDELIVERABLE（无法投递）章。Emilia留下的 Note 记录了寄信人希望这封信能被送到的愿望；Bodhi读到便条后，沿 Rue Rose 寻找符合描述的手工制品店，再次尝试投递。

故事：十五年前，老板遇见一个害羞、缺乏自信的小男孩，送给他一枚嵌着当地特有玫瑰石的徽章，并告诉他：“就算是普通的石头，也有机会开出玫瑰。”老板以为孩子早已忘记这件小事，实际上男孩一直带着徽章，从这句话中获得鼓励。如今长大的男孩寄回徽章，写信告诉老板自己终于有勇气追求梦想，并留下联系方式。Bodhi将这封未送达的信交到老板手中，让老板得知当年的鼓励被一直记着。

十五年指老板赠送徽章至今的时间，不代表信件已经积压十五年。信是在男孩长大后寄出的；信封不展示邮戳日期。

关键道具为未送达的信、信封内的玫瑰石徽章和写有寄件人联系方式的信纸。Emilia的 Note 提供再次尝试投递的动机；联系方式置于信纸上，在老板展开信后让Bodhi能够看见。

### 街道与收件位置

Q2 的手工制品店位于横向道路 Rue Rose。玩家通过 Rue Rose 路牌确认街道，再依据店铺售卖手工制品这一线索寻找目标，并到门前询问老板。信封始终保留寄出时的模糊地址，不补写精确门牌、店名或老板姓名，以保留玩家实地寻找的必要性。

### 信封与 Note 文字、内容物（美术资产）

**信封：**

```text
收件人：Rue Rose 上那家手工制品店的老板
地址：Rue Rose，一家卖手工制品的店铺
寄件人：Theo Martin

邮局盖章：UNDELIVERABLE
```

信封内装有一张折叠信纸和一枚玫瑰石徽章。信封交到老板手中前保持封口；老板打开后先发现徽章，再展开信纸。寄件人的联系方式写在信纸上，不提前放在信封正面透露。信封上的 UNDELIVERABLE 表示地址模糊，无法按常规流程投递；它不表示老板拒收，也不代表信已积压十五年。Madeleine Moreau 是文档中的人物姓名，不提前补到原信封上。

**Emilia的 Note：**

```text
地址太模糊，没能投递。
寄信人希望这封信能送到那位老板手里。
Rue Rose，一家卖手工制品的店铺。
再去找找，也许还能找到。
```

Note 不透露徽章、十五年前的往事或信件正文；这些信息由老板打开信封、认出徽章及读信后逐步揭示。

### 1. 交信与认出徽章

Bodhi找到老板并递出信。老板打开信封，先发现徽章，再讲起它的来历。以下对白按用户提供的故事保留，玩家角色统一标为Bodhi；顺序编号仅用于文档，正式对白 ID 待实现时分配。动作与节拍为设计合同，实现与用户验收状态以对应 change 记录为准。

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Bodhi | Hello. I found a letter that couldn’t be delivered. I think it might be for you. | Offer the letter to Madeleine. |
| 2 | Hotel Owner | For me? Wait… this badge! What’s it doing here? | Accept and open the envelope; discover and take out the badge. |
| 3 | Bodhi | You recognise it? | Look at the badge. |
| 4 | Hotel Owner | Of course! About fifteen years ago, a little boy came here on holiday with his family. Such a shy child. Always keeping to himself, thinking he couldn’t do anything right. | Look at the badge, remembering the boy. |
| 5 | Hotel Owner | I gave him this badge before he left. Told him that even an ordinary stone can bloom into a rose. | Show Bodhi the stone at the centre of the badge. |
| 6 | Hotel Owner | He just kept his head down and took it without a word. I thought he’d forgotten all about it. | Glance down at the badge. |
| 7 | Bodhi | Then this letter… is it from him? | Look toward the letter. |

### 2. 读信与迟来的回应

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 8 | Hotel Owner | “You may not remember me, but I’ve kept that badge with me all these years. Whenever I felt I wasn’t good enough, I remembered what you said.” | Unfold the letter and read Theo’s words aloud. |
| 9 | Hotel Owner | “Now I’m grown up, and I’ve finally found the courage to follow my dreams. I wanted you to know… the rose really did bloom.” | Finish reading, then look at the badge in silence for a moment. |
| 10 | Hotel Owner | Oh, that boy… He remembered all along. | Speak softly, still looking at the badge. |
| 11 | Bodhi | It looks like he’s left his contact details too! | Notice the details on the unfolded letter. |
| 12 | Hotel Owner | Has he? Oh, wonderful! If you hadn’t brought me this letter, I might never have known what became of him. | Check the contact details, then look up at Bodhi. |
| 13 | Hotel Owner | Fifteen years… I’d love to see that boy again. | Keep the letter and badge; end the conversation with anticipation. |

### 3. 投递结果与情绪落点

老板收下信与徽章，得知当年的男孩一直记得自己的鼓励，也获得了重新联系对方的可能。场景结束在老板想再见对方的愿望上，不额外加入已经联系成功或已经重逢的结果。

情绪顺序为：认出旧物、回忆当年的鼓励、从信中得知鼓励的影响、发现联系方式、期待再次相见。按已确认的玫瑰石任务合同，第 13 句完整结束且 Madeleine 持稳信和徽章后，单次显示角落任务完成约 2 秒；未完成时超距可取消并重试，已完成的信和徽章归 Madeleine。
