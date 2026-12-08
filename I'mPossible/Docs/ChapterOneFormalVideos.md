# 第一章V01／V03／V04正式视频更新

2026-10-30，refine-postoffice-chapter-one-experience第13批。对应GameDesign S01纸鹤／V01、S02跟随分支／V03及S03晚餐／V04，不改V02、V05或V06。

## 当前片源与流程

| 插槽 | 项目资源 | 实际时长／帧数 | 后续 |
| --- | --- | --- | --- |
| V01 | Assets/PostOffice/Video/V01_new.mp4 | 15.042秒／361帧 | 原三封自动工作及时间流逝 |
| V03 | Assets/PostOffice/Video/V03.mp4 | 15.042秒／361帧 | Follow分支完成后接V04 |
| V04 | Assets/PostOffice/Video/V04.mp4 | 14.833秒／356帧 | 两路共用，原四封桌面与S04 Monday |

三片均1280×720、24fps、一条音轨，优先播放视频画面与自身音轨，不叠旧编号、占位对白、道具文字或进度条。旧V01.mp4保留，不覆盖原片。片长由媒体解码完成决定，原指导稿10／20／55秒不作为正式片源终点；完整原稿与后续V07同机位制作不因本次接入而视为通过。

S01在原平滑回正后、纸鹤开始下降时沿用约0.6秒上下黑框展开，接上V01内嵌黑框；落地声与原下降时长保持。V01后的连续黑框、自动三封及S02接缝保持。S02时间现为5:47 PM，保留AlegreyaSans-Bold SDF、66pt、原位置／颜色／动画与17:47实际时间。

## 实现与配置

V01沿用S1OpeningController已有正式视频插槽；V03／V04由PostOfficeChapterVideoController复用S1VideoPlayback，独立组件位于章节对象下V03 V04 Formal Playback，不与V05播放器共写当前媒体。原序列持有控制与遮挡；V04完成／跳过先在遮挡下准备S04，再提交阶段出口。音轨走现有VO路由，播放时暂停邮局声音；暂停冻结画面及音轨，恢复继续。

非Play时执行ImPossible/PostOffice/H3/Configure updated V01 and formal V03-V04可重新绑定。菜单要求PostOffice已checkout并对现有未保存编辑先确认，重复执行不重复建物件或修改美术摆放；旧V03／V04故事板菜单不用于重建本批引用。当前场景会由本批配置保存，不需用户手动挂脚本。

缺源或解码失败继续使用原V03 20秒／V04 55秒故事板；DEV Skip仍在Editor／Development Build可见，经正式视频完成路径处理且只提交一次。取消、禁用及Restart清理媒体、动态画面、音轨和自有占用；不修改Shared／Kx、字体原资源、Build Settings或片源文件。

## 手动复查

1. S01处理五封信，观察原镜头回正后纸鹤下降同时逐渐出现黑框；V01使用新片源，结束后不闪回无框画面。
2. S02显示5:47 PM，Bold66pt及原位置保持。V02仍为原故事板；起身跟随后自然播放V03，再完整播放V04并接Monday。
3. 另走Stay，原工作／可忽略消息后直接播放V04，不经过V03。
4. 分别在三视频点击DEV Skip，检查音轨停止且只前进一步，V04跳过仍有Monday黑底、四封信和原周事件。
5. 播放中暂停恢复及Restart，确认画面／音轨停止与清理；缺源时可在Play中的引用临时置空查看旧回退，退出Play不保存该测试设置。

本轮已完成：编译0错误／0警告，四组最终Play92项检查通过、无运行时错误；模拟移除播放器时有一条预期回退警告。三片均自然到达解码结束事件，三段DEV跳过、两路合流、Monday准备、纸鹤渐进黑框、5:47 PM、16.5秒暂停／恢复和清理通过。场景已保存、当前change34/34、FromBeginning已恢复，不需手动挂载。

暂停由VideoPlayer.Pause／Play控制，自有音源显式mute／还原，避免依赖流式AudioSource的isPlaying表示听感；暂停期间维持本次播放的stall计时基准，不因长暂停误触回退。实现沿用[Unity VideoPlayer API](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/video/videoplayer)，未改变共用S1VideoPlayback或V05。

测试用现有接口与部分定向入口：S01五封动画曾4倍加速，纸鹤和视频为1倍；V03／V04自然全片从开发准备状态进入，Follow／Stay经公开分支接口，DEV按钮采用UI事件派发；不代表重新进行完整人工游玩、WASD／全部周事件、原稿全部对白或主观音量评审。原生播放及辅助检查失败记录保留，详见Library/CodexChapterOneVideoRefresh_20261030/verification.md。收尾字体缓存恢复本轮原字节，231份保护文件哈希一致；不构建Player或提交Perforce。
