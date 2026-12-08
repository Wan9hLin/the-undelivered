## Context

动机及与旧设计的差异见 proposal。当前项目为 Unity `6000.3.23f1`，使用 Input System、uGUI、TextMeshPro 和已有 `PlayerControlGate`。

- `Q1DeliveryController.EnterCurrentSession` 已用 entry serial、会话 generation 和 scene handle 防止旧图片导览回调推进新会话。导览结束后 `ResumeCurrentSession` 目前仍按 `S06ReadMemo1` 打开 `OpenMemo`；关闭便条才进入搜索。`RestartPrototype(bool)` 及 F6 用于切换旧便条已读入口，项目内调用均在 Q1 自身。
- `DistrictDeliveryHub` 更新场景卡片和 `CanvasGroup` 显隐；当前 `SetVisible` 固定不拦截 UI 射线。`HubContent` 是 `DistrictDeliveryHubCanvas` 下的保存对象，顶左 anchor／pivot 为 (0,1)，当前位置约 (20,-20)、尺寸约 370×272，带 `VerticalLayoutGroup`。其子项由布局组管理，不能靠逐张卡片改坐标实现整体动画。
- `CompactDistrictDemoController` 已在完整模式与 Demo 中使用 Tab 暂停并拥有独立租约；实体信封查看器会检查 Q1 忙碌状态、共用 gate、暂停及导览阻塞。现有 Hub 的 LateUpdate 会按检查／视频占用调整透明度，新增入口状态需要与这一显隐逻辑协调。

本设计跨入口协调、UI 动画与输入租约，因此保留 design 文档。方案符合主设计的双信、材质便条与自由排序，符合开发计划的复用现有 Hub 原则；仅以本次明确需求覆盖 Q1 开场补特写，冲突来源见 proposal，不在此实现正式 H4 或扩写 Q2。

## Goals / Non-Goals

**Goals:** 同一份可编辑 Hub 从中心连续移动到保存的普通布局；入口与 UI 各自拥有明确完成和取消责任；新增等待不能造成点击穿透、假进度或输入锁。动画参数可调而普通布局继续由制作者在场景中决定。

**Non-Goals:** 不重建卡片、替换贴图或调整任务文案／排序；不引入新的背包或任务系统；不删除全局历史 flag 或 Q2 自身业务便条；不改图片导览内容和正式主线接缝，不制作音效、Prefab 或额外按钮。propose 只保存本 change，不改代码、场景、主规格、主设计或其他 change。

## Decisions

### 1. 入口顺序由 Q1 现有协调点串联，展示状态归 Hub

沿用 Q1 的入口 serial／generation／scene handle 防护，按以下顺序执行：

```text
Street entry -> Existing picture intro -> Hub Waiting -> Hub Docking -> Gameplay
                    |                       |              |
                 Cancel                  Cancel         Cancel
                    +-----------------------+--------------+--> Clean up only
```

在 `ResumeCurrentSession` 完成包装备等必要入口检查后调用 Hub 的入口播放方法。展示／停靠期间 Q1 仍处于非自由操作阶段；Hub 只在有效停靠完成或明确安全降级时各回报一次，Q1 再按原真实状态处理 Complete／Searching／DoorReady。图片导览失败保留原诊断及恢复入口；取消和场景离开不作为完成。没有 `BeginNewGame` 的正式会话入口继续不清空已有进度。

Hub 在自身组件中增加有限状态（Normal／Waiting／Docking，必要时有取消结果）与幂等 begin／cancel，不额外创建一个平行场景入口控制器。理由是它已经持有唯一内容、卡片和可见性，继续由它集中决定显示可避免两个控制者竞争 alpha。把所有动画塞进 Q1 会混合布局和剧情；复制一个居中 Hub 则有双份状态及重复 UI 风险，均不采用。

删除 `EntryMemo`、Q1 专用 `memoProxy`、`OpenMemo` 和相应开场判断；清理 `memoReadAtStart`、F6 切换及只用于该分支的 restart 参数／文本说明。F5 重开沿用原新局语义并重播新入口。若实施前发现新增的外部 restart 调用，保留必要调用兼容，但不恢复旧已读分支。`MakePaperProxy` 仍用于告示牌／其他现有检查，不整体删除；`ObjectInspectionPresenter` 的信箱与告示牌业务保留。

### 2. 保存普通布局，整体动画不干预卡片布局

在第一次入口变换前缓存 `HubContent` 的普通 RectTransform 基线（anchor、pivot、sizeDelta、anchoredPosition、localScale 等必要值），重复 begin 先取消并恢复，不从动画中间姿态重新取基线。普通停靠目标以场景保存的左上角布局为准，不在代码里写死截图像素。

保持 Hub 顶左 anchor／pivot，使用父 Canvas 的局部矩形和内容矩形中心偏移计算放大后真正居中的 anchoredPosition。只动画 HubContent 整体位置与 localScale，不改其布局组管理的子项，不改变现有 CanvasScaler 策略。默认放大约 1.6 倍、0.6 秒 SmoothStep 同步插值位置与缩放；按可用矩形及提示留白限制放大，初值在支持画幅中保持明显大于正常 Hub。结束后精确恢复缓存基线，消除插值误差。

窗口变化或本地化引起内容尺寸变化时重新取得布局后的尺寸，在当前阶段维持居中／按当前进度更新路径终点；不累加缩放或偏移。需要时先完成布局刷新，再读取边界。普通布局只由编辑状态制作，不为新动画重建层级。

`HubIntroContinueHint` 作为现有 Canvas 的独立保存 TMP 子项，与 `HubContent` 同级，按其放大后可见下边界居中放置，避免把提示塞进 VerticalLayoutGroup 而改变停靠高度。提示字号小于卡片主文字、延用现有字体和可读配色；新增键建议 `district.hub.continue`，EN 为 `Click to continue`，ZH 为“点击继续”。等待时显示，确认、正常状态及清理时隐藏；不添加按钮、全屏新背景或声音。

### 3. 一份独立租约覆盖等待与停靠，确认只认新点击

Hub 开始有效入口时获取 `ControlChannels.All` 与 Free cursor 租约，保持到动画完成或取消；Q1 的忙碌状态与现有 gate 同时阻止两项剧情／读信抢输入。沿用 Input System 的新左键按下检测，记录进入帧并等待进入前已按下的左键释放。导览退出、暂停菜单与取消帧均使用现有 `ConsumeInput`／暂停阻塞约定，恢复后重新要求新的点击边沿。

第一次有效点击切换到 Docking 并立即隐藏提示；Docking 不再接受确认。完成前仍持有租约，完成帧消耗输入后释放自己的租约并回报一次。不得直接全局解除玩家控制；暂停菜单的独立租约仍由菜单管理。普通 Normal 状态恢复 Hub 的非交互属性，不抢鼠标或世界输入。

Tab 继续交由现有 Demo 暂停控制者处理，Hub 不处理 Tab／Esc 为确认。Hub 在暂停或 timeScale<=0 时既不接受确认也不推进动画；动画采用可被现有暂停冻结的计时。恢复时保持等待或原插值进度，菜单点击不留下延迟确认。若现有集中阻塞查询需要扩展，只增加 Hub 入口忙碌的只读互斥信息，不改两项投递／读信业务。

### 4. 显隐优先级和清理均从唯一状态导出

普通状态继续沿用当前 Hub 隐藏于信件检查、视频、截图的规则。图片导览仍隐藏 Hub；进入 Hub Waiting／Docking 后自身内容可见，而导航／世界交互提示尚未恢复。暂停菜单位于 Hub 之上并拦截输入。确认回调后，才恢复正常 HUD／导航；避免 `SetIntroHudVisible` 过早恢复造成一帧正常操作或旧阅读纸片。

会话重置、Q1／Hub 禁用、离开场景或重开先使旧 token 无效，再取消动画、隐藏继续提示、恢复普通基线、释放自己的租约并丢弃回调。相同动作可重复调用且不产生完成事件。普通读信关闭或暂停恢复不调用入口 begin；新街区进入／显式重开才调用一次。

必要 UI／gate 引用失效时提供具体绑定诊断，恢复能够恢复的布局并跳过受损展示；该结果是入口降级，不记录玩家确认或正常动画完成，不回退到旧便条、不生成替代界面。未包装备等原业务前置条件仍由入口检查维持。

### 5. 确认仅是展示交接，历史业务状态继续兼容

删除 Q1 对 `S06ReadMemo1` 的开场依赖，不因跳过纸片或点击 Hub 自动设置 true。共享 flag 的注册、正式其他场景或 Q2 的原有业务记录保持。问路、信箱截图、NPC 完成与双任务 S07 门槛继续走原逻辑。这样旧会话中已读 true／false 都能走同一新入口，也不把看到 Hub 推断成读过信。

## Risks / Trade-offs

- 顶左 pivot 的放大可能让内容偏离中心 → 按内容边界中心补偿位置，用三种 Game 画幅观察实际中心，不只核对 pivot。
- Hub 的布局刷新／LateUpdate 显隐与动画竞争 → 动画只改整体，入口状态纳入唯一显隐决策；提示作为同级项，精确恢复缓存基线。
- 导览结束和 Hub 租约交接间出现输入空隙 → 在同一入口调用中建立 Hub 占用，延后 Q1 正常阶段，消费退出和完成帧输入。
- 暂停后用旧按压误确认 → 暂停阻塞输入并重新要求有效点击边沿，分阶段手动验收。
- 修改旧便条读标志会影响未完成 H4／其他任务 → 只移除 Q1 使用路径，保留共享数据与 Q2，验收 true／false 两种会话。
- 其他 active change 仍写保留剧情便条，且主规格仍有历史三信描述 → 明确本 change 仅覆盖 Q1 开场；任务数量和其他行为继续按已实施双任务 delta。后续主文档同步独立处理，不能把旧条款重新应用回来。
- Editor 当前可能有未保存场景制作 → 实施时先核对场景实时状态，针对现有对象增补引用，不通过重载／覆盖场景丢弃制作；本轮不调用 Unity 写入或导入。

## Migration Plan

1. apply 时在现有 checkout 与本地修改之上核对相关入口和 Hub，移除 Q1 旧便条分支，添加 Hub 状态、引用与提示文本。
2. 在当前场景原 Canvas 上完成绑定并保存，原左上角正常布局作为停靠基线；场景保存重开与视觉运行由用户按 tasks 手验。
3. 检查新旧已读值均不影响进入搜索，确认点击无进度副作用，回归双任务模式与 Q1-only 的原世界限制。提交由用户审核执行。
4. 若需回退，成组恢复本 change 的入口／Hub／本地化／场景差异，保留其他 change 与已有制作；无需迁移共享状态或存档结构。不默认自动 revert、sync、构建或提交。
