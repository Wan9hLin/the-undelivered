# 邮局临时开发跳过视频

对应 `refine-postoffice-experience` 第 35 批，覆盖 GameDesign 第一章的 V00～V05；正式 MP4、故事板和缺片占位均可跳过。该功能只用于开发测试，不改变正式视频内容与章节顺序。

## 使用

已在 PostOffice 的 `S1 Opening` 根对象挂载 `PostOfficeDevelopmentVideoSkip`。在 Editor 或勾选 Development Build 的 Player 中播放任一上述视频，右上角出现 **Skip video (DEV)**，鼠标左键点击即可结束当前内容。正常游戏阶段不出现按钮。

- V00：回首封信教程。
- V01：停止视频声音，保留原 1.5 秒渐隐，在露出桌面前准备纸鹤、咖啡和三封自动信。
- V02：进入原门／椅选择。
- V03：接 V04。
- V04：先准备完整 S04 桌面再进入星期流程。
- V05：接原试玩卡，或关闭临时试玩出口后接原结尾。

## 关闭和移除

取消组件上的 **Enable Development Skip** 即可关闭；无需删除对象。普通非 Development Build 的 Player 自动隐藏并禁用该入口。界面仅在运行时创建，不保存进场景。需要重新配置引用时，场景 checkout 后可运行 `Tools > PostOffice > Configure development video skip`；它复用原组件，不创建第二份。

## 手动验证

1. Play 进入 V00，看到右上角按钮，点击后直接进入首信教程；按钮消失，点击不穿透到信上。
2. V01 点击后约 1.5 秒回桌，纸鹤已移至桌边、三封自动信已出现，自动分信正常。
3. 在 V02～V05 分别点击，检查上述出口，尤其 V04 后信件齐全、V05 后试玩卡正常。
4. 关闭开关，Restart 检查视频仍完整播放且不出现按钮。重新开启后，Restart、重复点击、按住跨段松手均不能错误跳下一段。

本轮专项验证及截图位于实际 `Library/CodexPostOfficeVideoSkip_20261023/`。提交由 Henry 审核执行，不构建 Player。
