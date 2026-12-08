# S04 Friday optional phone reading

2026-11-03 当前规则：S04改为49秒自动工作与脚本镜头；Friday从39秒开始，39秒震动、41秒通知、49秒出口。手机阅读与后台自动工作并行，固定桌面视角不妨碍鼠标点阅；周六晚桥接及正式V05保持。当前整周节奏见 `H3S04AutomaticMontage.md`。

2026-10-27，implement-h3-postoffice-chapter-one 第22批。对应GameDesign S04.1周五手机事件，Henry批准覆盖旧自动底部正文及注视弹窗。

2026-10-30，`refine-postoffice-chapter-one-experience` 追加未读持续震动：覆盖旧两秒震动终点，沿用已验收的阅读卡样式与原周时钟。

## 玩家行为

- 周五第39秒开始轻微震动，未点开时持续到S04开始退出；第41秒仍出现英文 `New message from Emilia.`，进入通知状态不打断震动，字体与S01信教程相同。点开立即停震，拿起／阅读／放回／关闭后不再震动。
- 仅看向手机不显示正文。点击后约0.3秒浮到当前镜头前，以S02同款UI显示原 `DLG_S04_VM`。全文内容与既有本地化值不变。
- X或面板外点击关闭，约0.25秒放回，当前周内不可再打开。卡内点击与打开的同次按压不关闭，无E或关闭文字教程。
- 玩家可以忽略或一直阅读。拿起／阅读／放回期间自动分信和49秒周时钟继续，周出口接原周六晚桥接，再进入V05，消息与手机在遮挡下清理。
- 自动盖章／飞篮不阻止点阅手机，手机阅读也不暂停后台自动动作。S04手动信／章／篮子输入已取消，镜头Look占用不拦截手机的鼠标操作。

## 实际配置

正式PostOffice的H3 Chapter Flow挂 `PostOfficeS04PhoneMessage`，由 `PostOfficeWeekController.phoneMessage` 引用。手机仍为原 `S04 Peripheral Events/Desk Phone`，新增子对象 `S04 Phone Hotspot`：按当前网格局部包围盒加少量余量的BoxCollider、Trigger、Ignore Raycast层；不参与行走碰撞。点击过滤排除本座位椅子代理，保留其他外部实物遮挡。

Presentation下新增 `S04 Phone Reading Overlay` 和 `S04 Phone Notification`。阅读UI从当前S02界面复制成独立对象，绑定自己的正文、X和外部关闭按钮，未共享S02控制器或UI状态。正文使用原S04 key，通知沿用第一章AlegreyaSans-BoldItalic SDF、冷白描边和原字号／位置。原S04 voicemailText、phonePanel和进度条保留引用但不再自动显示或按注视打开。

配置菜单为 `ImPossible/PostOffice/H3/Configure optional S04 phone message`。只能在已checkout的PostOffice非Play场景执行，已有配置拒绝重复创建。已配置的正式场景无需再运行菜单或手动挂载。

原HEARD统计继续表示留言逻辑窗口正常结束，既不表示实际阅读也不控制剧情。脚本镜头不写玩家主动观察统计；手机仍由点击查询处理遮挡。

## 验收

1. 进入S04，确认第39秒之前不震动，第39秒开始后持续震动；第41秒只显示来信通知，不出现正文或旧注视UI，手机继续震动直到点开或阶段退出。
2. 点击手机，确认立即停止震动并平滑拿起、镜头前位置与原S04正文。分别用X、面板外关闭；卡内点击、长按打开后松手不误关闭，放回后不可重开且不再震动。
3. 另局忽略或一直保持阅读，约49秒均进入V05，无UI／模型／控制锁残留。拿起或放回刚好到时也按原出口处理。
4. 自动盖章或飞篮时点击手机仍能拿起；阅读期间自动工作继续，手动桌面点击无效，关闭后不重开或重震。其他实体遮挡手机时也不能打开。
5. 暂停／Restart／取消／禁用时无旧按压、错位或输入锁；重开新周可再次收到消息。S02独立手机与约2秒跨日转场保持。

实际挂载／编译／运行结果见OpenSpec tasks第22节及 `Library/CodexH3S04Phone_20261027/verification.md`；此说明自身不代表已通过运行验收，无Player构建。

本轮震动调整的专项结果由 `openspec/changes/refine-postoffice-chapter-one-experience/tasks.md` 第7节及 `Library/CodexS04PhoneVibration_20261030/verification.md` 记录；原配置已挂好，无需重新运行菜单或保存场景。
