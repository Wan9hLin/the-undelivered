## 1. 替换 Q1 开场入口

- [x] 1.1 移除 Q1 的 EntryMemo／OpenMemo、专用 memoProxy 创建与已读判断，清理 memoReadAtStart、F6 切换及仅服务旧分支的开发参数／提示，保留 F5 重开；通过源码搜索确认 Q1 不再弹旧便条或写开场已读，告示牌／信箱检查及共享 flag 定义仍保留。
- [x] 1.2 将现有导览完成和可恢复失败入口串至 Hub，再由一次有效停靠结果进入真实搜索／可敲门／完成阶段，保留包装备及 serial／generation／scene handle 守卫；通过调用链核对取消不完成、正式入口不重置会话、Hub 确认不写任何任务进度。

## 2. Hub 展示、停靠与输入生命周期

- [x] 2.1 在既有 DistrictDeliveryHub 增加 Waiting／Docking／Normal 状态、必要保存引用及放大／时长参数，缓存普通布局并计算真正的内容中心；静态核对只操作 HubContent 整体、不复制 Canvas／卡片、不改子项布局或 CanvasScaler，重复 begin 前恢复基线。
- [x] 2.2 实现新的左键点击确认、立即隐藏提示、平滑同步缩放与移动及到位精确恢复；静态核对默认约 1.6 倍／0.6 秒可调、支持画幅裁限、布局变化后重算，动画只完成一次且不接受重复确认。
- [x] 2.3 实现等待／停靠的独立控制租约和输入消费，与 Q1 忙碌状态、读信及两项世界交互互斥，保留 Tab 菜单；通过输入路径核对导览旧按压、暂停菜单点击和结束帧均不穿透，暂停不推进动画、恢复不丢阶段，不直接清除其他系统租约。
- [x] 2.4 将入口状态纳入现有 Hub 显隐，补齐重开／禁用／会话重置／离场取消及缺绑定降级；通过所有退出路径核对提示隐藏、布局复原、回调失效、租约释放，正常读信／视频／截图仍走既有隐藏规则且不会重播开场。

## 3. 本地化与原场景绑定

- [x] 3.1 在 EN／ZH 语言表加入继续提示键，英文为 Click to continue、中文为“点击继续”；核对 JSON 可解析、键唯一，语言切换只更新文字且不改变入口阶段或任务状态。
- [x] 3.2 在 CompactDistrict_dev 原 DistrictDeliveryHubCanvas 上增补同级的保存 TMP 提示及所需引用，保持 HubContent 原左上角布局和两卡制作；用户导入新类型后通过 Inspector／Editor API 完成必要绑定，不通过文本重写场景。核对场景中的原 Hub 唯一、提示初始隐藏、引用齐全及普通尺寸／偏移未改，保存重开与运行观感留待下组手验。

## 4. 用户 Unity Editor 手动验收

- [x] 4.1 在完整模式和 Q1-only Demo 分别从街区入口运行到导览结束：观察只出现一份居中放大 Hub 和小字，没有旧便条；等待、WASD、环顾、E／1／2／Esc 不继续，卡片可见配置／图像／真实状态与该模式原 Hub 一致。
- [x] 4.2 在导览结束前按住左键，再释放并分别点击 Hub 内外；观察旧按压不确认，新点击隐藏提示并让 Hub 同时平滑缩小、移至原左上角，到位后恢复 WASD／环顾／世界交互和 1／2；连续点击不重启动画、敲门或读信，完成交接只有一次。
- [x] 4.3 在 EN／ZH 和 1280×720、1920×1080、1024×768 下观察开场／停靠，并在等待与动画中改变画幅；确认 Hub 内容中心居中、放大明显、文字及下方小字完整可读，结束后左上角卡片无额外留白、位移或累计缩放。保存并重开场景后引用与普通布局仍保留。
- [x] 4.4 分别在等待与动画中按 Tab 暂停，点击菜单空白、等待十秒并继续；确认菜单位于最上且可操作，等待／动画进度冻结，恢复后不误确认或跳到终点；Esc 不确认 Hub，暂停中的数字键和点击不作用到底层。
- [x] 4.5 分别在等待和动画中重开、返回邮局、禁用／重启控制者及重置会话；确认原布局与提示、鼠标及控制占用正确清理，无旧回调推进；新进街区／显式重开重播导览和 Hub，普通暂停或读信关闭不重播。逐项临时清空必要绑定，确认具体诊断、安全恢复且无替代 Hub／永久输入锁，随后恢复制作引用。
- [x] 4.6 使用历史 Q1 便条已读 false／true、已取得有效线索／截图及 Q1 已完成会话分别进入；确认都无旧便条、Hub 不改这些值，结束后恢复真实阶段；正式包未装备仍不启动任务，未满足问路和坏信箱时不能凭确认 Hub 敲门。停靠后回归 1／2 实体信、告示牌、信箱、Henry／Madeleine 互斥和 Hub 显隐，任务完成／截图条件未被绕过。

## 5. 交付记录

- [x] 5.1 提供实际修改及场景绑定清单、放大倍数／动画时长的 Inspector 位置、手动验收结果与未验证事项。预期修改为 DistrictDeliveryHub.cs、Q1DeliveryController.cs、en.json、zh.json、CompactDistrict_dev.unity；仅在互斥接入需要时涉及 CompactDistrictDemoController.cs、StreetChapterTwoIntroController.cs 或 DistrictStampedLetterInspectionController.cs。记录实际范围，不自动补勾手验、不自动编译／执行自动化测试／构建；本 change 的规划完成不代表实现完成。

## 首次源码交接记录（2026-10-29，已由下方续接更新）

源码已修改 `Assets/Scripts/CompactDistrict/DistrictDeliveryHub.cs`、`Assets/Scripts/CompactDistrict/Q1/Q1DeliveryController.cs`、`Assets/Resources/Localization/en.json` 和 `zh.json`，另更新本 tasks。以上源码已有 checkout，保持其他已有本地修改。Hub Inspector 的 Street entry presentation 下新增 Continue Hint、Entry Scale（默认 1.6）和 Dock Duration（默认 0.6 秒）；新字段尚未由 Unity 导入。

已通过 Unity Editor API 在当前 `CompactDistrict_dev` 的 `DistrictDeliveryHubCanvas` 下创建与 HubContent 同级、初始隐藏的 `HubIntroContinueHint`（TMP，沿用现有卡片字体／材质，18 号居中小字，关闭 raycast）。原 Hub anchoredPosition 仍为 (20,-20)。场景在本轮前已有未保存修改；本轮没有重载、覆盖或保存该场景，继续保留当前 dirty 状态。提示目前只在 Editor 内存中，尚未绑定到新字段，不把 3.2 标为完成。

用户明确选择“先保留源码，等我自行导入后继续绑定”。因此未调用 AssetDatabase.Refresh、项目编译、Play Mode、自动化测试或构建。源码编辑前临时 DisallowAutoRefresh 与 LockReloadAssemblies；现已 UnlockReloadAssemblies，自动刷新仍临时被抑制，用户可自行使用 Assets > Refresh 手动导入。后续继续时，在没有其他调用者干预的前提下按 SessionState 标记 `CodexHub1029.RefreshHeld` 配对调用一次 AllowAutoRefresh 并清除标记；若 Editor 已重启，计数与 SessionState 不再沿用，不重复解除。

后续绑定：用户完成导入后，在原 DistrictDeliveryHub 的 Continue Hint 字段指定同级 HubIntroContinueHint，核对 1.6／0.6 参数，保存当前场景并重开确认引用。继续使用当前 Editor 场景，不以磁盘副本覆盖现有 dirty 内容。此后按 4.1–4.6 手验中心／缩回、两种模式、三种画幅、暂停和重开；未实际运行的项目保持未勾选。

本轮静态核对确认 Q1 不再含 EntryMemo、OpenMemo、memoProxy、memoReadAtStart、F6 或 S06ReadMemo1 开场依赖；所有 RestartPrototype 调用已匹配无参签名。共享历史标志、告示牌／信箱检查和原投递条件保留。两语言 JSON 可解析，新增继续键唯一。静态核对不代表编译或运行验收通过。

## 导入／编译与场景绑定续接（2026-10-29）

用户随后明确要求“你还是帮我导入和编译”。已按 SessionState 标记配对恢复自动刷新并清除 RefreshHeld，执行 AssetDatabase.Refresh，再显式请求 CompilationPipeline.RequestScriptCompilation。最终 compiling=false、scriptCompilationFailed=false，新 continueHint 字段已加载；当前 Console ground truth 的 errors／warnings 均为 0。保留历史日志，没有清空 Console。未进入 Play Mode、运行自动化测试或 Player 构建。

通过 Unity Editor API 将原场景 HubIntroContinueHint 绑定至原 DistrictDeliveryHub 的 Continue Hint，保持初始隐藏；Entry Scale=1.6、Dock Duration=0.6，原 Hub anchoredPosition=(20,-20)、localScale=(1,1,1)、anchor／pivot=(0,1)。保存当前 CompactDistrict_dev 成功，dirty=false；磁盘场景已包含 continueHint 非空引用及 1.6／0.6 参数，未重载场景、未创建替代 Hub。场景维持既有 Perforce edit，未提交。

3.2 已完成，当前总计 9/15；余下 4.1–4.6 均为用户 Unity Editor 手动验收，保持未勾选。此次编译与保存引用核对不替代实际动画、暂停、重开、两种模式和多画幅运行验收。

## 用户验收确认（2026-10-29）

用户明确反馈“手动验收成功，帮我把这个change archive”。依据该确认记录 4.1–4.6 用户手动验收通过，全部任务为 15/15；没有由代理重新运行或扩充测试范围。按本 change 的已批准方案完成，无新增实施偏差。归档前继续核对三份 delta spec 的同步选择与 Perforce 跟踪。
## 归档完成（2026-10-29）

按用户选择同步三份主规格后归档：district-delivery-hub 新增 3 项要求，q1-delivery 移除旧便条入口并新增 Hub 交接要求，street-chapter-two-intro 修改导览交接要求。已逐项核对全部 6 项 delta 操作与主规格一致；openspec validate --specs 为 19/19 通过。

全部任务 15/15，其中手动验收依据用户明确确认。归档位置为 openspec/changes/archive/2026-10-29-1029-replace-ch2-entry-memo-with-hub-intro。源目录 7 个文件原为 pending add，已取消原 add 并移动，归档后的 7 个文件均 Mark for Add；3 份主规格为 edit，没有提交或新增源路径 delete。本次归档未改游戏代码、场景、主设计、开发计划或其他 active change，未新增编译、测试或构建。