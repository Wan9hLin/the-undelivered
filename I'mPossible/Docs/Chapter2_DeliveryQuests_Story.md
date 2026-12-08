# Chapter 2 · 两个投递任务剧情稿

范围修订：2026-10-26。第二章当前只包含 Q1 电影院与 Q2 玫瑰石两个投递任务，以用户本次明确范围为准。Q1 使用 Henry 与 Clara 共同经营剧院、卖剧院筹钱治病的新版故事；Q2 为 Madeleine 收到 Theo 寄回玫瑰石徽章与感谢信的故事。旧姐妹来信和 Marin 拒收不再作为 Q3／Q4 纳入本轮范围。此次修订仅同步剧情文档与 OpenSpec 规划，不代表游戏已实现。

## 阅读说明

- Q1 的场景路线与基础演出参考现有实现，信封地址、问路对白及老人背景以本文新版剧情为准。新版对白与动作节拍仍需在游戏中实现和验收。
- Q2 为新增玫瑰石故事，尚无对应控制脚本和正式对白 ID；动作与节拍为设计意图，不代表当前模型已具备相关动画。Madeleine 是独立的手工制品店老板，不是 Q1 的便利店老板。
- 当前保存的场景启用仅 Q1 的 Demo。完整双任务街区规划允许电影院和玫瑰石自由排序，各自内部线索条件仍生效；此文不代表当前 Demo 已开放 Q2。
- 玩家展示编号 Q2 只指玫瑰石。Q2DeliveryController 现统一用于玫瑰石，旧姐妹任务控制器按用户 2026-10-27 要求移除；DLG_Q2_* 等旧语言键仍指姐妹，不得当作玫瑰石资源使用。新故事使用独立 ROSE_BADGE 身份，双任务集成统一玩家编号与查看映射。
- 旧姐妹的语言键或资产及 Marin 的历史实现可保留，但不作为本轮街区的发信、Hub、热键、世界入口或完成门槛。旧 S08 对两段故事回忆的依赖需另行修订，不据此恢复为四任务或宣称后续主线已联调完成。
- Q1 保留洗衣店与坏信箱对白，重写便利店及老人段落；新版段落使用文档顺序编号，正式对白 ID 与动作触发需在游戏实现时重新对应。Q2 正式对白 ID 同样待实现时分配。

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
To: Henry
Address: Rue Berri · Central Theatre · Upstairs Projection Room
From: Clara

Postal stamp: UNDELIVERED
```

**Emilia的 Note：**

```text
Ask around near the old site of the theatre. 
Someone might still know him.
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

关键道具在当前场景中只需要单一信件模型和玫瑰石徽章。按用户 2026-10-28 决定，老板常驻酒店接待柜台边；信件背对玩家，接信后用另一只手取出并持有玫瑰石，不制作信封开合、信纸展开、正文或联系方式显示对象。Emilia 的 Note 及下列 13 句对白不改，读信和联系方式由对白传达。

### 街道与收件位置

Q2 的手工制品店位于横向道路 Rue Rose。玩家通过 Rue Rose 路牌确认街道，再依据店铺售卖手工制品这一线索寻找目标，并在酒店接待柜台边看向老板，近距离按 E 交谈；酒店门不打开。信封始终保留寄出时的模糊地址，不补写精确门牌、店名或老板姓名，以保留玩家实地寻找的必要性。

### 信封与 Note 文字、内容物（美术资产）

**信封：**

```text
To: The owner of the handicraft shop on Rue Rose
Address: Rue Rose, a shop selling handmade goods
From: Theo Martin

Postal stamp: UNDELIVERABLE
```

故事中的信包含 Theo 的来信、联系方式和玫瑰石徽章。当前演出只显示一个信件模型及另一只手取出的玫瑰石，不切换信封开合或信纸状态；读信和联系方式保留在对白中，不提前放在信封正面透露。信封上的 UNDELIVERABLE 表示地址模糊，无法按常规流程投递；它不表示老板拒收，也不代表信已积压十五年。Madeleine Moreau 是文档中的人物姓名，不提前补到原信封上。

**Emilia的 Note：**

```text
The address was too vague to deliver this letter.
The sender hopes it will reach the shop owner.
Rue Rose, a shop selling handmade goods.
Try looking again. You might still find it.
```

Note 不透露徽章、十五年前的往事或信件正文；这些信息由老板接信、取出并认出徽章及原对白逐步揭示。

### 1. 交信与认出徽章

Bodhi找到老板并递出信。老板接稳信件，用另一只手从中取出玫瑰石徽章，再讲起它的来历。以下对白按用户提供的故事保留，玩家角色统一标为Bodhi；顺序编号仅用于文档，正式对白 ID 待实现时分配。动作与节拍均为设计意图，尚未实现。

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Bodhi | Hello. I found a letter that couldn’t be delivered. I think it might be for you. | Offer the letter to Madeleine. |
| 2 | Hotel Owner | For me? Wait… this badge! What’s it doing here? | Keep the received letter in one hand; take the badge out with the other hand and hold it. |
| 3 | Bodhi | You recognise it? | Look at the badge. |
| 4 | Hotel Owner | Of course! About fifteen years ago, a little boy came here on holiday with his family. Such a shy child. Always keeping to himself, thinking he couldn’t do anything right. | Look at the badge, remembering the boy. |
| 5 | Hotel Owner | I gave him this badge before he left. Told him that even an ordinary stone can bloom into a rose. | Show Bodhi the stone at the centre of the badge. |
| 6 | Hotel Owner | He just kept his head down and took it without a word. I thought he’d forgotten all about it. | Glance down at the badge. |
| 7 | Bodhi | Then this letter… is it from him? | Look toward the letter. |

### 2. 读信与迟来的回应

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 8 | Hotel Owner | “You may not remember me, but I’ve kept that badge with me all these years. Whenever I felt I wasn’t good enough, I remembered what you said.” | Read Theo’s words aloud while holding the single letter model; no unfolding animation. |
| 9 | Hotel Owner | “Now I’m grown up, and I’ve finally found the courage to follow my dreams. I wanted you to know… the rose really did bloom.” | Finish reading, then look at the badge in silence for a moment. |
| 10 | Hotel Owner | Oh, that boy… He remembered all along. | Speak softly, still looking at the badge. |
| 11 | Bodhi | It looks like he’s left his contact details too! | Refer to the contact details through dialogue; no separate visible details object. |
| 12 | Hotel Owner | Has he? Oh, wonderful! If you hadn’t brought me this letter, I might never have known what became of him. | Check the contact details, then look up at Bodhi. |
| 13 | Hotel Owner | Fifteen years… I’d love to see that boy again. | Keep the letter and badge; end the conversation with anticipation. |

### 3. 投递结果与情绪落点

老板收下信与徽章，得知当年的男孩一直记得自己的鼓励，也获得了重新联系对方的可能。场景结束在老板想再见对方的愿望上，不额外加入已经联系成功或已经重逢的结果。

情绪顺序为：认出旧物、回忆当年的鼓励、从信中得知鼓励的影响、发现联系方式、期待再次相见。具体任务完成提示时机、交互触发与离场方式待后续实现设计确认。
