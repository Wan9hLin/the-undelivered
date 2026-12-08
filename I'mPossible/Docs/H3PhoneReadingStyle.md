# S02／S04 手机阅读卡样式（墨笺）

2026-10-29，refine-postoffice-chapter-one-experience。Henry要求美化点击手机后出现的阅读UI；本项只改外观，S02留下与S04周五的点击、关闭、互斥、暂停、清理、时长、通知与文本均沿用H3既有规则（见H3S02PhoneMessage.md、H3S04PhoneMessage.md）。

## 外观

- 手机拿起后保持完整可见；阅读卡位于手机右侧，顶边与手机屏幕顶边齐平，高度随正文变化，S02一行与S04多行共用同一顶边和关闭位置。
- 卡片为不透明暖墨色方角底板#1E1A16，2px淡细线框#463E35内缩10px。2026-10-30按Henry要求使用AlegreyaSans-BoldItalic SDF，随后可读性批次把正文由34pt增为37.4pt、奶油色改为冷白#E8F1FF；中文沿用现有TMP全局Noto回退。左上对齐、Bold、字距−7、行距+30保持，不修改共享字体资源。首批Noto及34pt的验收记录保留为历史。
- 右上角关闭标记为无底色小写x，当前由36pt增为39.6pt，56×56透明点击区保持；常态／选中／禁用仍#9C9284，悬停／按下的浅黄色前景改为冷白，打开无灰色闪烁。
- 卡外点击区透明且无着色；原平铺压暗改为程序暗角#120E0B（线性alpha中心0.10、边缘0.45），手机本体约暗5%。
- 拿起完成后暗角0.26秒、卡片延迟0.06秒后0.20秒以纯透明度淡入；暂停（timeScale 0）时停住。关闭仍立即收起，由手机约0.25秒放回承担退出；S04周出口仍由原Overlay CanvasGroup随遮罩淡出。

## 实际配置

- 两个阅读Overlay根上挂PostOfficePhoneReadingView：OnEnable计算位置并把暗角与卡片alpha置0，Update按缩放时间淡入；只写卡片自己的CanvasGroup和暗角CanvasRenderer alpha，不写S04用于出口的Overlay CanvasGroup，不改active，不引用手机脚本。
- Overlay最底层新增Close-up Vignette（PostOfficePhoneReadingVignette，无贴图、不接收射线）。卡片新增CanvasGroup、VerticalLayoutGroup（内边距46／46／68／52）和ContentSizeFitter，子对象新增Slip Frame（四条线）；Close Message与Slip Frame不参与布局。
- 底板、关闭点击区和卡外区域关闭cullTransparentMesh，透明或淡入期间仍能接收点击；卡内点击不关闭的规则不变。
- 原对象名称、父子关系与PostOfficeS02PhoneMessage／PostOfficeS04PhoneMessage／PostOfficeS02Controller的引用均不变；PostOffice.unity中Presentation和两个Overlay仍保存为未激活。

## 放置参数来源

位置按Overlay高度H的比例计算：左缘在中心右侧0.2074·H，顶边在中心上方0.18·H。数值来自当前拿起姿态（Inspection Distance 0.48 m、Inspection Scale 1.4251264、竖直FOV 60）和本地Library截图：1080p下手机约在x 796–1106、屏幕顶边约y 344。相机FOV固定为竖直方向、Presentation的match为0.5，因此手机投影与H成正比。

卡宽取min(680, W/2 − 40 − 左缘)；低于480时改为下方居中（底边中点在中心下方0.337·H，向上生长，此时顶边和x随正文高度移动）。S1 Temporary Status一行固定在中心下方约420（Presentation单位），下方居中的底边在16:9到3:2时位于这行文字之上，4:3及更窄会压住它。修改拿起姿态、FOV或手机模型后需按新截图重测这些比例，改H3PhoneReadingStyleSetup中的对应常量后重新执行菜单；PostOfficePhoneReadingView字段的默认值只在手动添加组件时使用。

## 菜单与调节

菜单ImPossible/PostOffice/H3/Apply phone reading style (S02+S04)只能在已checkout、非Play的PostOffice执行，且Presentation与两个阅读Overlay须未激活（预览已关闭）；通过两个手机组件的引用找到两份UI，写入同一组值后保存场景。菜单保存的是整个场景，场景已有未保存改动时会先弹窗确认。重复执行不会再改场景，Console显示“already applied”；如果此时场景仍有未保存改动，改为警告且不保存。关闭字形x之外不写正文文本，不改字体资源或材质。

调参请修改H3PhoneReadingStyleSetup中的常量后重新执行菜单，菜单会把同一组值写到S02和S04：放置方式CardPlacement（BesidePhone／LowerCentre）、放置比例、卡宽与最小宽度、屏幕边距、正文与关闭字号、配色、暗角中心／边缘alpha与形状、淡入时长。不要只在Inspector中改其中一个Overlay：S02与S04会不再同款，下次执行菜单也会把两边改回常量。

Edit模式预览：临时激活Presentation和对应Overlay（卡片本身保存为激活），卡片按1920×1080参考位置显示，正文为空时高度只有内边距。看完取消激活；预览时布局组件会改写一些尺寸，不需要保存，可在重新打开场景时选Don't Save放弃。

新场景重建顺序：先ImPossible/PostOffice/H3/Configure optional S02 phone message，再Configure optional S04 phone message，再执行本样式菜单；所有章节UI（含Saturday转场）配置完成后，执行Apply chapter-one text font (keep time and dates)，最后Apply chapter-one UI readability (keep time, dates and stamps)。旧样式工具仍会写首批字号／颜色，最后的可读性菜单负责恢复当前37.4pt等参数，不会重复放大，详见ChapterOneTypography.md。

## 手动验证

1. S02自然留下与坐姿约15秒自动留下：约第5秒点击手机，暗角与卡片在手机右侧淡入，手机机身和屏幕不被遮挡，正文一行；约15秒仍进入V04且无残留。
2. S04自然周五与Editor S04起点：30秒后点击手机，外观与S02同款、正文多行，顶边与x位置相同；一直阅读到约38秒，卡片与暗角随出口遮罩收起，V05前无残留。
3. 打开后按住再松开、悬停与按下x、点击卡内／卡外空白／卡外手机本体：无灰色闪烁；x与卡外各只关闭一次并约0.25秒放回，卡内点击与同次按压不关闭，关闭后不能再打开。
4. Game视图1920×1080、1280×720、1920×1200、2560×1080、1600×1200：卡片完整在画面内，不压手机屏幕；1280×720中英文清楚（切换中文见第5步），1920×1080下S04中文首句不被拆开。
5. 淡入期间暂停再恢复、阅读中切换EN／ZH、阅读中Restart或进入Follow／V04／V05：暂停时停住不关闭；换语言只刷新正文与高度；无残留卡片、暗角或控制锁。
   - 暂停：PostOffice没有游戏内暂停，Editor暂停键会停住所有Update，只能确认不关闭。要实测缩放时间，在通知出现后、点击手机前把Project Settings > Time > Time Scale改为0.05，淡入中途改为0，再改回1；退出Play后确认仍为1，如Unity因此打开了ProjectSettings/TimeManager.asset，提交前revert。
   - 换语言：场景里没有切换入口。Play中给任一激活物体Add Component > CompactDistrictLanguageHotkeys，按T切换EN／ZH；退出Play后组件自动消失，不改场景。
6. 对照04a S02／S04“不该做什么”查看S02傍晚5:47与周五白天截图；如显阴沉，调低VignetteEdgeAlpha后重新执行菜单。如改用下方居中，在1600×1200下检查卡片是否压住S04错戳提示行。
