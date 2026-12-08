# Ch2 / Ch3 可交谈 NPC：逐句动作与表情交接

整理日期：2026-11-11。用途：供动画同事重建当前版本 NPC 的待机、出场、交谈、倾听、持物和退场表现。

本稿按本地工作区当前代码、场景保存数据与英文文本整理，包含现有未提交修改；不是以历史剧情稿或 depot 已提交版本为准。本次为静态核对，没有进入 Play Mode 或做画面观感验收。未修改游戏代码、场景或原有文档。

## 1. 逐 NPC、逐对白对应表

### 1.1 Ch2 · 洗衣店老板 / Laundry owner

角色位于洗衣店外，直接交谈，无开门或出场步行。**L 基础姿态**：左手叉腰；待机右手自然垂下；交谈右手抬至胸前；双膝约 12° 微屈，双脚固定。交谈转姿默认约 0.6 秒，回待机约 0.7 秒。实际对白为 01 → 02 → 04 → 06 → 08，共 5 条。

**对白外动作与衔接**

| 时机 | 当前表现 / 制作边界 |
| --- | --- |
| 交谈前 | 左手叉腰、右手垂下，轻微呼吸；面向默认站位朝向。 |
| 进入交谈 | 原地转向玩家并抬右手；不要新增走近玩家或双方握手。 |
| 交谈后 | 右手放下、转回默认朝向；可以再次交谈，每次仍使用同一组 5 条。 |

**逐句对应（最后一栏为尚未实现的表情制作建议）**

| 顺序 / 对白 key | 说话人及英文字幕（P 为 UI 页） | 当前 NPC 动作、视线与持物 | 表情制作建议（未实现） |
| --- | --- | --- | --- |
| 01 · `DLG_Q1_LAUNDRY_01` | **me** P1：Excuse me, do you know where the Central Theatre is? | 进入交谈、玩家就位期间已开始抬右手并转向玩家，首句时可能已到交谈姿态；左手叉腰不变，右手位于胸前、手掌略朝前，双膝微屈。 | 倾听，友好、注意力集中；此行是 me 说话，NPC 不做说话口型。 |
| 02 · `DLG_Q1_LAUNDRY_02` | **Laundry owner** P1：It was right here, before it was pulled down years ago. We built the laundry on the site. | 保持左手叉腰、右手胸前的交谈循环；身体、头和右手轻微自然摆动。没有本句专属指地或指建筑动作。 | 平实解释，带一点回忆感；可有轻微眉部变化。 |
| 03 · `DLG_Q1_LAUNDRY_04` | **me** P1：I’m looking for its old projectionist. Do you know where he lives now? | 延续同一交谈循环并朝向玩家；没有按说话人切换单独的听话动作。 | 专注倾听，轻微疑问；不做说话口型。 |
| 04 · `DLG_Q1_LAUNDRY_06` | **Laundry owner** P1：Try the convenience store owner next door. He might know. | 延续同一交谈循环；没有逐句指向便利店的 cue，右手保持胸前轻摆。 | 热心提供线索，温和确定。 |
| 05 · `DLG_Q1_LAUNDRY_08` | **me** P1：All right, thank you. | 仍保持交谈循环至此句结束；结束后右手平滑放回体侧，左手仍叉腰，恢复默认朝向与待机。 | 礼貌回应谢意，轻微微笑；不做说话口型。 |

### 1.2 Ch2 · 便利店老板 / Store owner

沿用 **C 基础姿态**：双臂放松下垂，肘略弯、手指向下，双脚站稳，身体/头轻微摆动。当前只有 5 条：01 → 02 → 04 → 05 → 07。没有对话中查看信件、递信给老板或 `CONVENIENCE_END_*` 段落。

**对白外动作与衔接**

| 时机 | 当前表现 / 制作边界 |
| --- | --- |
| 进入前 | 角色在室内隐藏；玩家敲门，门打开。 |
| 出场 | 沿室内起点 → 门口 → 门外站位走出；左右脚交替落地，手臂轻摆，收步站稳；然后门关上。 |
| 交谈中 | 保持 C 姿态；说话与倾听都使用同一循环。 |
| 末句后 | 当前代码立即进入返回流程：开门 → 转身 → 经门口走回室内 → 隐藏 → 关门。不要照旧规格做“留在门外直到玩家走远”。 |

**逐句对应（最后一栏为尚未实现的表情制作建议）**

| 顺序 / 对白 key | 说话人及英文字幕（P 为 UI 页） | 当前 NPC 动作、视线与持物 | 表情制作建议（未实现） |
| --- | --- | --- | --- |
| 01 · `DLG_Q1_CONVENIENCE_01` | **Store owner** P1：Coming, how can I help? | 开门、从室内步行出门并收步站稳，门关上后才开始本句；双臂自然下垂，身体和头轻微摆动。 | 自然招呼、礼貌询问。 |
| 02 · `DLG_Q1_CONVENIENCE_02` | **me** P1：I have a letter for the Central Theatre’s old projectionist. Do you know where he lives? | 双脚站定，双臂自然下垂，原地平缓朝向玩家；只延续交谈循环，没有接信动作。 | 专注听取来意；不做说话口型。 |
| 03 · `DLG_Q1_CONVENIENCE_04` | **Store owner** P1：He’s in Apartment 302, in the old building covered in ivy in the block behind here. | 延续双臂下垂的交谈循环；当前没有指路、叉腰或抬手动作。 | 熟悉情况、平实指路；眉眼可稍有肯定。 |
| 04 · `DLG_Q1_CONVENIENCE_05` | **me** P1：The old building covered in ivy, Apartment 302? | 保持站位和双臂下垂；没有单独点头 cue。 | 听玩家复述地址，确认式目光；不做说话口型。 |
| 05 · `DLG_Q1_CONVENIENCE_07` | **me** P1：All right, thank you. | 维持交谈循环至结束；随后开门、转身走回室内、隐藏角色并关门。 | 礼貌收尾、淡淡微笑；不做说话口型。 |

### 1.3 Ch2 · 老放映员 / Old Man（302 室）

当前播放 14 条，原始编号有跳号。**E 持信姿态**：右手接信，收回后左手托住信的另一边，信的阅读面朝 NPC。站立有轻微前倾、双膝约 8° 微屈，动作幅度小。所有回忆期间都保留信件，不另造展开信纸、拆封或擦泪动作。

**对白外动作与衔接**

| 时机 | 当前表现 / 制作边界 |
| --- | --- |
| 出场 | 玩家敲门 → 开门 → 从室内经门口走至站位 → 收步 → 转向玩家 → 关门 → 开始 01。默认步速约 0.48 m/s。 |
| 接信 | 03 的伸手约 0.9 秒、接稳停留约 0.2 秒、收回约 0.75 秒、左手支撑约 0.55 秒；这些是当前参数参考，核心是接稳屏障。 |
| 辨认 | 03 接稳并确认推进后，04 显示前有 3 秒 recognise 动作；不要把这段停顿漏掉，也不要重复做第二次接信。 |
| 最终持信 | 20 的收近身前约 0.8 秒，且最终稳定后才允许投递完成/回忆拍摄。玩家停留多久都应能保持。 |
| 返回室内 | 完成后的 ReturnHomeAfterDelivery 被流程调用时：开门 → 保持持信转身 → 走回室内 → 隐藏角色 → 关门；回程保留信。 |

**逐句对应（最后一栏为尚未实现的表情制作建议）**

| 顺序 / 对白 key | 说话人及英文字幕（P 为 UI 页） | 当前 NPC 动作、视线与持物 | 表情制作建议（未实现） |
| --- | --- | --- | --- |
| 01 · `DLG_Q1_ELDER_01` | **me** P1：Hello, are you the gentleman in Apartment 302? | 出场步行结束、双脚收稳后面向玩家；双臂放松下垂，轻微前倾/呼吸。无本句专属 cue。 | 对来访者保持礼貌和一点疑惑；倾听，不做说话口型。 |
| 02 · `DLG_Q1_ELDER_02` | **Old Man** P1：That’s me. Can I help? | identity：目光转向玩家，并执行一次小幅点头（约 1 秒）。双手仍未持信。 | 确认身份，平和询问。 |
| 03 · `DLG_Q1_ELDER_03` | **me** P1：I have a letter for you, addressed to the Central Theatre. I asked at the shops to find you. | receive-letter：注意信件 → 右手伸出接信 → 接稳 → 收至身前 → 左手托住另一侧。此句不能在实际接稳前推进。接信完成后低头看信。 | 起初认真听，随后注意到信件；不做说话口型。 |
| 04 · `DLG_Q1_ELDER_04` | **Old Man** P1：…Clara. | 本句显示前先执行 recognise 并留出 3 秒无对白反应：双手托信，低头辨认，再抬头看玩家。本句出现时已结束主要辨认动作，继续持信。 | 辨认时短暂怔住；念出 Clara 时克制的触动、怀念。该面部变化尚未实现。 |
| 05 · `DLG_Q1_ELDER_06` | **me** P1：Did she work at the theatre too? | 无新 cue；维持双手持信、看玩家的状态及轻微呼吸。 | 倾听提问，情绪仍停留在回忆中；不做说话口型。 |
| 06 · `DLG_Q1_ELDER_07` | **Old Man** P1：Yes, I ran the projector and she sold tickets. After the last show, we’d sweep up together. | recall：双手持信，头部轻微侧倾约 3° 后缓回；不是指向剧院，也没有新增手势。 | 温柔回忆，轻微怀念的笑意。 |
| 07 · `DLG_Q1_ELDER_10` | **Old Man** P1：We started the theatre together and spent most of our lives there. I even lived in the little room upstairs. | 再次 recall：双手持信，重新执行小幅回忆侧倾；站位不变。 | 怀念、珍惜共同经历；避免夸张大笑。 |
| 08 · `DLG_Q1_ELDER_11` | **Old Man** P1：Then she got ill and had to leave town for treatment. | illness：低头看信（默认下俯约 18°），双手继续托稳；没有擦泪或遮脸。 | 表情收敛，担忧和难过。 |
| 09 · `DLG_Q1_ELDER_12` | **Old Man** P1：Treatment costs money, so I sold the theatre. | sale：继续低头看信、双手托稳；没有本句独有的卖剧院手势。 | 沉重、无奈，但叙述克制。 |
| 10 · `DLG_Q1_ELDER_13` | **me** P1：She doesn’t know? | 无新 cue；沿用上一句低头看信的姿态，不会自动转头看玩家。 | 听到追问时稍有停顿和内疚；不做说话口型。 |
| 11 · `DLG_Q1_ELDER_14` | **Old Man** P1：I didn’t tell her because she’d worry. | illness：维持/回到低头看信的姿态，双手托信。 | 关心 Clara、隐忍，不责怪对方。 |
| 12 · `DLG_Q1_ELDER_16` | **Old Man** P1：I kept meaning to tell her I’d moved once she was better. So she’s still writing to the theatre. | address：继续低头看信，双手持信，没有看向剧院的 cue。 | 遗憾、犹豫和自责，眼神可略低。 |
| 13 · `DLG_Q1_ELDER_19` | **Old Man** P1：I thought this letter might never reach me. | relief：抬头看向玩家；双手继续托信。代码有开启 smile 对象的通用分支，但本角色配置传入 null，当前没有可见微笑对象。 | 释然、感激；建议非常轻的笑意，情绪开始松开。 |
| 14 · `DLG_Q1_ELDER_20` | **Old Man** P1：Thank you for taking the trouble to find me. | final-hold：点头一次，将信略收高、靠近身前，双手稳定托住；最终稳定后才拍摄回忆图并完成投递。 | 真诚感谢、温和释然；最后保持可拍照的稳定表情。 |

### 1.4 Ch2 · Madeleine Moreau / Hotel Owner（玫瑰石任务）

场景使用 `Q2DeliveryController`，字幕角色名仍为 `Hotel Owner`，故事身份是 Madeleine Moreau。当前实际调用 **12 个对白 key**，不是历史规格的 17 拍；当前跳过 03、07、12 和两个 `_CONTINUED`，详见附录。**R 持物姿态**：右手持单一信件，左手在取石后持续掌心向上托玫瑰石；不要又让左手同时托信或无道具指路。

**对白外动作与衔接**

| 时机 | 当前表现 / 制作边界 |
| --- | --- |
| 待机 | 默认站位双臂放松、轻微呼吸，人物始终可见；不使用酒店门出场。 |
| 接近 | 02“给我的？”开始后才走向交接点；当前场景接近速度 0.95 m/s、步幅参数 0.28 m。需双方到位后接信。 |
| 取石展示 | 02_BADGE 期间左手靠近信件、持石、翻掌、前伸；右手持续持信；对象单实例，不需要密封/展开两个信模型。 |
| 故事保持 | 石展示完成后持续稳定，手指/手掌要承住物件；所有长句/翻页都延续持物，不重复接信或取石。 |
| 返回 | 末句确认且持物稳定 → 完成反馈结束 → Return Delay（当前 2 秒）→ 收回展示手（等待约 0.65 秒）→ 带信与石走回默认站位，按该点朝向站好、保持可见。当前不进室内、不操作酒店门。 |

**逐句对应（最后一栏为尚未实现的表情制作建议）**

| 顺序 / 对白 key | 说话人及英文字幕（P 为 UI 页） | 当前 NPC 动作、视线与持物 | 表情制作建议（未实现） |
| --- | --- | --- | --- |
| 01 · `DLG_ROSE_BADGE_01` | **me** P1：Hello, I think this undelivered letter is for you. | 在默认 NPC Standing Point 自然站立，双臂放松、轻微呼吸，面向玩家；尚未走向交接点，也未持信/石。 | 礼貌倾听、对来意稍有疑问；不做说话口型。 |
| 02 · `DLG_ROSE_BADGE_02` | **Hotel Owner** P1：For me? | 本句显示时从默认站位走到 Q2ReturnApproach，收步并转向玩家；到位后右手接信、收回，左手支撑。全部动作完成且 Next 已请求才进入下一句。 | 疑惑转为注意，眉毛略抬。 |
| 03 · `DLG_ROSE_BADGE_02_BADGE` | **Hotel Owner** P1：Wait… this badge! | 接稳信后才出现本句。右手继续持信；左手靠近信、取出/显示玫瑰石，翻掌向上并前伸展示；同时 recognise，低头辨认后抬头。展示稳定且 Next 已请求才能继续。 | 认出徽章的惊讶与触动，眼睛稍睁大；避免惊恐。 |
| 04 · `DLG_ROSE_BADGE_02_SURPRISE` | **Hotel Owner** P1：What’s it doing here? | 左手掌心向上稳定展示玫瑰石，右手持信；展示动作已完成，不再重复取石。recognise 若尚未走完会继续到结束。 | 惊讶中带熟悉感，难以置信。 |
| 05 · `DLG_ROSE_BADGE_04` | **Hotel Owner** P1：Fifteen years ago, a shy boy came here on holiday with his family. He never thought he was good enough. | rose-4 → recall：右手持信、左手仍托石展示；头部小幅回忆侧倾后缓回。 | 温柔回忆，带对当年男孩的关爱。 |
| 06 · `DLG_ROSE_BADGE_05` | **Hotel Owner** P1：I gave him this badge before he left. Told him even an ordinary stone can bloom into a rose. | rose-5 → look-envelope：低头看信，右手持信、左手保持展示石；没有重演把徽章送给男孩。 | 温暖、鼓励，回忆当年的话。 |
| 07 · `DLG_ROSE_BADGE_06` | **Hotel Owner** P1：He took it without a word, and I thought he’d forgotten all about it. | rose-6 → recall：头部再次小幅回忆侧倾；两件道具持续在手。 | 略带遗憾，随后柔和；不是现场低头接徽章的男孩表演。 |
| 08 · `DLG_ROSE_BADGE_08` | **Hotel Owner** P1：“I’ve kept that badge all these years. Whenever I felt I wasn’t good enough, I remembered your words.” | rose-8 → look-envelope：低头读信；右手持信、左手仍托玫瑰石。文字引用由 Madeleine 读出，Theo 不在现场。 | 专注阅读，逐渐被打动。 |
| 09 · `DLG_ROSE_BADGE_09` | **Hotel Owner** P1：“Now I’ve found the courage to follow my dreams. The rose really did bloom.” | rose-9 → look-envelope：继续低头读信，保持持物，没有单独展开信纸。 | 感动、欣慰，眼神逐渐明亮。 |
| 10 · `DLG_ROSE_BADGE_10` | **Hotel Owner** P1：That boy… he remembered all along. | rose-10 → look-envelope：依然低头看信；代码没有在此自动抬头或微笑的 cue。 | 意识到鼓励影响多年，柔和、欣慰；建议微笑需新增面部制作。 |
| 11 · `DLG_ROSE_BADGE_11` | **me** P1：He’s left his contact details too. | rose-11 → look-envelope：虽然本句是 me 说话，Madeleine 仍低头看信，右持信、左托石，不新增翻找联系方式动作。 | 倾听、期待；不做说话口型。 |
| 12 · `DLG_ROSE_BADGE_13` | **Hotel Owner** P1：Thank you. After fifteen years, I’d love to see him again. | rose-13 → final-hold：头转向玩家并点头一次，右手把信略收近身前，左手继续稳定托石。等最终稳定并确认末句后才完成投递。 | 感激、欣慰和重逢期待；保持温和微笑，勿演已经重逢。 |

### 1.5 Ch3 · 蓝屋住户 / Blue house resident

复用便利店老板的 `ConvenienceOwnerAnimation` 身体逻辑，动作节奏可复用，角色模型不同。`house-line-0` 到 `house-line-8` 只更新当前行号，不触发逐句动作。完整 9 条都要保留；玩家发言时住户继续倾听。

**对白外动作与衔接**

| 时机 | 当前表现 / 制作边界 |
| --- | --- |
| 交互入口 | 玩家交互蓝屋门（住户不是单独交谈入口），玩家就位 → 敲门 → 等待约 0.65 秒 → 开门（当前 95°，旋转约 0.45 秒）。 |
| 出场 | 住户从 ResidentInside 经 ResidentDoorway 走到 ResidentStand，站稳后关门，再开始 01。 |
| 交谈 | 全程 C 姿态；没有收信、读信或替玩家持信。 |
| 退场 | 09 结束 → 开门 → 转身沿原路回室内 → 隐藏住户 → 关门。不能在住户仍在门外时直接隐藏来替代步行。 |

**逐句对应（最后一栏为尚未实现的表情制作建议）**

| 顺序 / 对白 key | 说话人及英文字幕（P 为 UI 页） | 当前 NPC 动作、视线与持物 | 表情制作建议（未实现） |
| --- | --- | --- | --- |
| 01 · `S08-HOUSE-01` | **me** P1：Hello. I'm looking for the addressee on this letter. P2：Do they still live here? | 出场完成后已在门外站稳，门已关；双臂自然下垂、轻微身体/头部摆动，保持面向玩家。 | 礼貌倾听，专注看玩家；不做说话口型。 |
| 02 · `S08-HOUSE-02` | **Blue house resident** P1：They've moved away. | 沿用 C 基础交谈循环；本句 cue 只记录进度，无额外摇头或抬手。 | 平实告知搬家，没有敌意。 |
| 03 · `S08-HOUSE-03` | **me** P1：Do you know where they moved to? | 同一站位、双臂自然下垂；没有按玩家发言另切动作。 | 倾听、略有思索；不做说话口型。 |
| 04 · `S08-HOUSE-04` | **Blue house resident** P1：I heard they went to the nearby island. | 延续基础循环；没有指向岛屿或伸手的 cue。 | 回忆听闻的信息，温和告知。 |
| 05 · `S08-HOUSE-05` | **me** P1：Do you have a specific address? | 延续基础循环，双脚站定。 | 认真听问句；不做说话口型。 |
| 06 · `S08-HOUSE-06` | **Blue house resident** P1：No. I'm not even sure they're still there. | 延续基础循环；当前没有摇头、摊手或耸肩的独立动作。 | 不确定、略带歉意；面部可有轻微疑虑。 |
| 07 · `S08-HOUSE-07` | **me** P1：Do I take the ferry from here to reach that island? | 延续基础循环、面对玩家。 | 倾听确认路线；不做说话口型。 |
| 08 · `S08-HOUSE-08` | **Blue house resident** P1：Yes. Have a look at the pier. P2：There's a timetable and a ticket office there. | 延续基础循环；当前没有指码头/时间表的独立动作。 | 热心提供方向，确定而友好。 |
| 09 · `S08-HOUSE-09` | **me** P1：All right. Thank you. | 维持基础循环至末句确认，随后结束交谈、开门并转身走回室内。 | 礼貌接受道谢，淡淡微笑；不做说话口型。 |

### 1.6 Ch3 · 渡轮售票员 / Ticket seller

场景对象 `NPC_TicketMan`。与前五位不同，当前售票对白只驱动角色整体原地转向玩家、结束恢复朝向；没有接入专门的逐句骨骼动作循环。`ticket-0` 到 `ticket-6` 只记录行号。下表“原有姿态”不表示已经有说话/倾听动画。

**对白外动作与衔接**

| 时机 | 当前表现 / 制作边界 |
| --- | --- |
| 交谈前 | 保留场景原位置和姿态；建议制作自然站立呼吸待机，当前对白逻辑不新增该循环。 |
| 交谈开始 | 在原位置转向玩家，不走出柜台、不接信。 |
| 交谈期间 | 建议新增克制的说话/倾听循环，但须作为新增动画接入，不应误记为现有实现。 |
| 交谈后 | 恢复交谈前朝向，留在原岗位；对白后玩家写的费用/返家笔记是 me 独白，不是售票员继续讲话。 |

**逐句对应（最后一栏为尚未实现的表情制作建议）**

| 顺序 / 对白 key | 说话人及英文字幕（P 为 UI 页） | 当前 NPC 动作、视线与持物 | 表情制作建议（未实现） |
| --- | --- | --- | --- |
| 01 · `S08-TICKET-01` | **me** P1：Hello. Is there still a boat to the nearby island today? | 原地交谈；整体平缓转向玩家（最多约 150°/秒），位置不移动。对白控制器没有逐句手臂/头部姿态 cue。 | 职业性、专注倾听；不做说话口型。 |
| 02 · `S08-TICKET-02` | **Ticket seller** P1：Yes, this sailing is about to leave. There is only one boat to the island each week. | 继续原地朝向玩家；没有指船、指时间表或查表动作。 | 清楚说明发船信息，略有时间紧迫感。 |
| 03 · `S08-TICKET-03` | **me** P1：How long does it take? Can I get back tonight? | 继续原地朝向玩家，手臂/身体沿用模型原有姿态。 | 认真倾听行程问题；不做说话口型。 |
| 04 · `S08-TICKET-04` | **Ticket seller** P1：Two hours each way. You cannot get back tonight. P2：The return sailing is tomorrow. | 继续原地朝向玩家；本句只推进 ticket-3 进度，无新身体动作。英文有 2 页，翻页不重复触发动作。 | 平实解释两小时和次日返程，语气确定。 |
| 05 · `S08-TICKET-05` | **me** P1：Is there still time to buy a ticket? | 继续原地朝向玩家，无交票或收钱动作。 | 听取购票询问；不做说话口型。 |
| 06 · `S08-TICKET-06` | **Ticket seller** P1：Yes. You can buy it here. P2：You will need to pay for the ticket yourself. | 继续原地朝向玩家；说明费用但没有实际收钱、售票、递票。英文有 2 页，翻页保持同一姿态。 | 职业、礼貌说明规则，可有轻微肯定感。 |
| 07 · `S08-TICKET-07` | **me** P1：All right, thank you. Let me think about it. | 继续原地交谈至结束；结束后恢复本次交谈前记录的角色朝向。无离开岗位或步行动作。 | 礼貌收尾，允许玩家考虑；不做说话口型。 |

## 2. 给动画同事的动作资产清单

下列名称是便于交接的建议命名，不代表仓库已有同名 AnimationClip。正文逐句表是动作与对白的对应依据。基础骨骼动作当前由 C# 程序驱动；更换为动画文件时需要处理同一骨骼的控制权，避免 Animator 和原程序同时写入。

| NPC / 可复用组 | 需要重建的动作 | 表情制作范围（建议） | 特别要求 |
| --- | --- | --- | --- |
| 洗衣店老板 L | `L_Idle` 左叉腰右垂；`L_EnterTalk` 原地转向/抬右手；`L_TalkLoop`；倾听变体；`L_ExitTalk` 放下右手/归向 | 中性、倾听、解释、热心、礼貌笑 | 左手始终叉腰；不改成双手叉腰或抱胸；没有门口步行。 |
| 便利店老板 C | 放松待机；走出/走回；收步；原地转向；双臂下垂的交谈/倾听循环；转身 | 招呼、倾听、确定说明、礼貌笑 | 所有交谈动作双臂下垂；不加指路或持信。门由场景控制，不要求 NPC 真正握门把手。 |
| 老放映员 E | 放松出场步行；确认点头；右手伸出/接稳/收信/左手支撑；双手持信循环；辨认低头抬头；回忆侧倾；低头读信；释然抬头；最后收信点头；持信转身走回 | 疑问、专注、辨认触动、怀念、担忧、沉重、遗憾、释然、感谢 | 接信和最终姿态要能发完成事件；双手与信的接触、持信回程不能丢失；04 前留 3 秒反应。 |
| Madeleine R | 双臂放松待机；走到交接点并收步转向；右手接信；左手取石/翻掌/前伸；右持信左托石循环；回忆侧倾；低头读信；最终持物点头；收回展示手；带两件道具走回 | 疑问、认出徽章的惊讶、温柔回忆、阅读专注、感动、欣慰、感谢期待 | 右信左石；取石后不能又用左手托信；Theo 不现场出场；不制作已经重逢、联系成功或挥手送别剧情。 |
| 蓝屋住户 C | 复用便利店的出场/收步/双臂下垂交谈/倾听/转身/回程；按本模型重定向 | 礼貌、平实、回忆、不确定、友好收尾 | 不收玩家的信；不新增指向岛屿/码头动作，若要新增需单独确定。 |
| 售票员 T | 建议新增自然待机/职业说话/倾听循环；保留原地转向与恢复朝向 | 职业中性、专注、确定说明、礼貌笑 | 当前仅整体转向已实现；没有售票/收钱/递票动作，不要按购票问题推导实际交易。 |

**交付时需要保留的衔接**：脚落地后再转入站立；接信实际抓稳后再出现后续反应；道具随手且掌面接触正确；长时间停留不滑脚、不穿模；身体状态和面部状态可分别保持；暂停时冻结当前进度；取消/重开时能回到对应初始姿态，不残留上一轮持物或表情。

## 3. 当前版本与历史资料的差异（防止多做或漏做）

### 3.1 Madeleine：历史 17 拍与当前 12 条的差异

历史 `rose-badge-delivery` 规格要求 13 个剧情节点，其中 02 拆 3 拍、04/08 各拆 2 拍，共 17 拍。当前 `Deliver()` 实际调用 01 → 02 → 02_BADGE → 02_SURPRISE → 04 → 05 → 06 → 08 → 09 → 10 → 11 → 13；因此本稿主表按实际 12 条整理。当前 04/08 文案各已合并为两句；UI 不再单独请求 `_CONTINUED`。

以下 5 条仍存在于本地化文件，但当前不播放。动画制作范围默认不为它们增加专属镜头/动作；若之后恢复 17 拍，需要重新更新对应表，而不是直接混入当前时序。

| 未调用 key | 说话人及英文字幕 | 当前影响 |
| --- | --- | --- |
| `DLG_ROSE_BADGE_03` | **me** You recognise it? | 未进入当前对白序列；无对应播放动作。 |
| `DLG_ROSE_BADGE_04_CONTINUED` | **Hotel Owner** Such a shy child. Always keeping to himself, thinking he couldn’t do anything right. | 与当前 04 的后句语义重叠；没有第二次 recall。 |
| `DLG_ROSE_BADGE_07` | **me** Then this letter… is it from him? | 未进入当前对白序列；无对应播放动作。 |
| `DLG_ROSE_BADGE_08_CONTINUED` | **Hotel Owner** Whenever I felt I wasn’t good enough, I remembered what you said.” | 与当前 08 的后句语义重叠；没有第二次读信 cue。 |
| `DLG_ROSE_BADGE_12` | **Hotel Owner** Has he? Oh, wonderful! If you hadn’t brought me this letter, I might never have known what became of him. | 未进入当前对白序列；无对应播放动作。 |

`ApplyStoryCue` 中虽保留 `rose-12 → relief` 分支，但当前没有调用 `rose-12` 的对白；因此不要误记为现有流程在 12 会抬头微笑。

### 3.2 其他保留但不在当前流程中的对白/动作

| 范围 | 仍保留的 key / 资料 | 交接处理 |
| --- | --- | --- |
| 洗衣店老板 | `DLG_Q1_LAUNDRY_03 / 05 / 07` | 当前实际只播 01、02、04、06、08。 |
| 便利店老板 | `DLG_Q1_CONVENIENCE_03 / 06`；`DLG_Q1_CONVENIENCE_END_01 / 02 / 03` | 当前只播 01、02、04、05、07；没有独立 END 对话或信件检查段落。 |
| 老放映员 | `DLG_Q1_ELDER_05 / 08 / 09 / 15 / 17 / 18`；旧 `DLG_Q1_01` 至 `06` | 不计入主表，不把旧版台词塞回 14 条；当前没有 `look-theatre` 调用，场景 Theatre Look Target 也为空。 |
| 便利店旧规格 | 描述七句、查看信件、结束后门外停留到玩家离开 | 与当前代码不一致；主表记录当前五句与立即步行返回。 |
| 旧姐妹来信 / Marin | `DLG_Q2_*`、`DLG_Q3_*`；旧 Q3DeliveryController | 当前活动目录排除两者；当前 Ch2 场景未挂载 Q3DeliveryController。无需按它们建立本次六位 NPC 的动画。 |
| 提醒/信箱 | `DLG_Q1_LAUNDRY_REMINDER`、`DLG_Q1_MAILBOX_01 / 02` | 都是玩家自语；提醒中的“女士”不是洗衣店老板的额外一句台词，无对应 NPC 新动作。 |
| Ch3 笔记/思考 | `S08-GO-*`、返家后果笔记等 | 是 me 的内心话和书写展示，不是售票员额外对白。 |

### 3.3 哪些内容需要项目后续确定

本次交接不自行改对白或恢复旧节点。若目标是严格复刻当前游戏，按主表 52 条制作；若目标是恢复历史 17 拍玫瑰石剧情，或增加逐句指路、耸肩、擦泪等手势，需先确定新的对白/动作映射。本稿中的面部表情建议同样属于后续制作设计，尚不代表游戏现状。
