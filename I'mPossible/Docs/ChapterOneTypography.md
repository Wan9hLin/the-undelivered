# 第一章文字字体配置

2026-10-30，Henry在refine-postoffice-chapter-one-experience中明确指定使用项目已有的AlegreyaSans-BoldItalic SDF。对应GameDesign的S01桌面教学、S02选择／Emilia消息、S03占位／故事板字幕及S04消息和章节提示的呈现层，不改变故事、文本或交互流程。

同日第10批追加可读性调整：屏幕UI字按基线增大10%，浅黄色／暖奶油前景改为冷白#E8F1FF；教程、错章、选择提示和通知采用独立的细深色描边材质。第9批原字号／颜色保持的描述仅作为该批记录；本节新规则为当前配置。

同日第11批：S01时间与S04黑幕日期改用AlegreyaSans-Bold SDF，覆盖原“时间日期字体暂不换”决定；只换指定字体及补S01的AM／PM，字号／颜色／位置保持，S02的5:47不改。

同日第12批补齐：S02傍晚5:47也使用AlegreyaSans-Bold SDF及匹配默认材质，覆盖上一批S02保持旧字体的限定；原66pt、颜色、位置、内容和时序保持。

同日第13批视频更新同时补齐S02时间后缀：当前显示5:47 PM，字体／66pt／位置／颜色及出现时点保持；第12批原5:47记录仅表示当时验收结果。

## 字体来源与保留项

- 目标：Assets/Fonts/AlegreyaSans-BoldItalic SDF.asset。S1OpeningController.chapterTextFont供第一章非时间文字使用。
- PostOffice中所有非时间日期TMP（含未激活UI及四个章上的3D文字）使用目标字体和匹配默认材质。S01运行时教程、错误反馈、占位字幕、结束按钮，以及S02选择提示／准星、手机通知、开发跳过和试玩卡也使用同一来源。
- S01运行时Time Card使用独立timeCardFont（未配置时回退videoFont），当前绑定AlegreyaSans-Bold SDF，44pt和原位置保持；依次为8:43 AM、9:16 AM、10:48 AM、12:03 PM。
- S02 timeCaption使用AlegreyaSans-Bold SDF，保留原66pt、颜色和位置，当前内容为5:47 PM。S04跨日dayLabel（Monday–Friday）与Saturday evening的dayLabel同样使用Bold，52pt、颜色及原布局／转场保持；未启用的旧S04 weekdayText仍保持原Noto字体。
- 字体批次只更改font与匹配材质引用；当前可读性批次另把屏幕UI字号乘1.1、浅黄色前景改冷白，直接叠场景的提示使用ChapterOne_UI_Readable材质。原自动字号参数、字重、对齐、间距、文字内容、RectTransform及父子关系保持。手机卡片仍按原PreferredSize规则适配正文。
- 时间／日期、章上3D文字及Center Dot准星点保持原字号、颜色和位置；浅色底板上的深色字仍为深色。常见屏幕字号：教程23→25.3（S01的720参考画布），通知26→28.6，消息34→37.4，关闭36→39.6；Choice按原画布换算后同增10%。
- 中文和缺少的符号沿用项目原TMP Settings中的Noto回退。目标字体、Noto、字体材质资源和TMP Settings均不修改，也不影响街区FontManager。
- 正式视频、故事板图片、信封及篮子贴图内的文字是素材的一部分，本次不重绘。

## 配置菜单

在P4中确认PostOffice.unity已Open for Edit，退出Play后执行：ImPossible/PostOffice/H3/Apply chapter-one text font (keep time and dates)。菜单绑定新字体引用并原位更新非时间日期TMP，保存整个场景；若已有未保存编辑会先询问是否一起保存。再次执行不新增物体或写入已配置文字。

重建场景时，先执行各章节UI、手机样式及Saturday转场配置，最后执行字体菜单；S01的videoFont不要替换为chapterTextFont。当前场景无需手动挂组件。

当前可读性另执行菜单ImPossible/PostOffice/H3/Apply chapter-one UI readability (keep time, dates and stamps)。该菜单以明确的场景原字号表设置目标字号，不重复乘1.1；新增材质路径为Assets/PostOffice/H3/ChapterOne_UI_Readable.mat，匹配Alegreya图集，描边#161C26、宽0.1。菜单绑定S1的chapterPromptMaterial，供教程、Choice和手机通知共用；不修改字体原材质。已有字体菜单会保留通知的描边预设，不会把它还原成默认材质。

重建顺序补充：旧手机样式菜单仍写入首批34pt／36pt等参数，所以所有旧UI／样式／字体配置完成后，最后再执行可读性菜单。新的未识别UI名称会要求先补原字号表，不擅自猜大小；已有场景已全部配置，无需手动操作。

时间／日期另执行ImPossible/PostOffice/H3/Apply S01-S02 time and S04 date font (Bold)。该菜单只绑定timeCardFont、S02 timeCaption和两份黑幕日期font／默认材质，不改其他字体或字号；可重复执行。一般字体及可读性菜单仍排除这些对象，之后重跑也不会把Bold改成Italic或放大时间日期。新场景在各UI创建完成后补跑本菜单即可，当前场景已配置，无需手动挂脚本。

## 手动复查

1. 从S01开始，教程及错章仍为冷白BoldItalic与细描边；处理五封信后检查8:43 AM，V01后检查9:16 AM／10:48 AM／12:03 PM，四处为Bold非斜体且原44pt／位置保持。
2. S02傍晚的5:47 PM为AlegreyaSans-Bold SDF、66pt，原位置／颜色／淡出保持；起身／坐回提示和New message from Emilia.通知使用同款冷白描边。留下后点手机，正文37.4pt、x39.6pt，原卡片放置方式和关闭规则保持。
3. S04检查Monday–Friday和Saturday evening黑幕文字为Bold非斜体、52pt和原位置／颜色；亮场后不常驻。周五手机正文和关闭字形仍与S02一致；再次Play或Restart不改回旧默认字体。
4. 检查故事板字幕、DEV跳过按钮、片尾试玩卡和四个章的文字标识。原文字内容保持。
5. 在1280×720、1920×1080、1600×1200和2560×1080等窗口，复查中英阅读卡完整、缺字回退正常；不同字形可能改变原自适应卡片行数与高度，锚点、字号和布局规则保持。

专项证据位于Library/CodexChapterOneFont_20261030，静态布局快照与Play结果分别记录。Player构建和Perforce提交不属于本轮。

2026-10-30已完成本轮专项：编译0错误／0警告，最终Play138条检查通过；22处场景字体与运行时文字已配置，26处文字参数及3037个场景Transform保持。中英回退、S04四种实际窗口、S02消息和Restart均检查通过；时间／日期排除项及167份保护文件保持。原S04开发起点保留，复查S01可用显式Restart或自行改回FromBeginning。完整方法与局限见上述Library验证报告。

第10批可读性验收（2026-10-30）：编译0错误／0警告，最终Play168条检查通过。18处屏幕UI字号增加10%，8处场景排除文字及运行时准星／时间保持；白天、傍晚、雨天提示和四种窗口下的中英文手机卡已检查。当前用户启动设置为FromBeginning，测试临时S04起点已恢复，场景已保存且无脏改动。证据与改动清单见Library/CodexChapterOneReadability_20261030/verification.md。上段138条为第9批历史记录。

第11批时间／日期验收（2026-10-30）：编译0错误／0警告，最终Play87条检查通过。S01四个带AM／PM的Bold时间已实际观察，原44pt；S04五天及Saturday evening为Bold52pt，原日期句号、颜色和转场保持，S02仍Noto。1280×720／1920×1080、中文星期回退、重复配置与Restart均检查。原FromBeginning起点恢复，无需手动挂载；证据与完整方法见Library/CodexChapterOneTimeFont_20261030/verification.md。

第12批S02补齐验收（2026-10-30）：编译0错误／0警告，短时定向S02 Play15项检查通过、无运行时错误／警告；傍晚5:47为Bold66pt及默认材质，原位置／颜色／显示内容保持，截图已查看。26处文字中仅S02字体和材质新增变化，3037个场景Transform保持；重复配置与Restart通过，FromBeginning恢复，场景clean。本次没有重跑整章或声音／视频验收。保护资源检查发现已Edit的Noto回退字体额外变化，保留现有本地内容并记录例外，未强行回退；详见Library/CodexS02TimeFont_20261030/verification.md。
