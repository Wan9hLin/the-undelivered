## Why

S02 留下分支和 S04 周五点开手机后，阅读卡是一块 1037×367、97% 不透明的深蓝方框，正好横压在刚拿到镜头中心的手机屏幕和上半键盘上。项目使用 Linear 色彩空间，所以手机亮部会透出卡片，0.3 的黑色压暗几乎看不出。关闭按钮是一块褐色方块，每次打开时 X 和压暗还会闪一次半透明灰色。正文是 30pt Thin 白字，S02 只有一行，悬在大框中间。Henry 要求在本 change 中美化这块点击手机后出现的 UI。

## What Changes

- S02／S04 阅读卡改为同一套“墨笺”样式：
  - 手机保持完整可见，卡片放在手机右侧，顶边与手机屏幕顶边对齐。
  - 底板为不透明暖墨色方角，带一圈淡细线框，正文为奶油色。
  - 卡片高度随正文变化。S02 一行和 S04 多行共用同一顶边和关闭位置。
- 正文字体：
  - 继续使用现有 `NotoSansSC-S1-Dynamic`，字号改为与字幕同级的 34pt，左上对齐，行距 1.5 倍。
  - 用 TMP 合成粗体把 Thin 字重提到可读，不改共享字体材质和字体资源。
- 关闭与背景：
  - 关闭标记去掉褐色方块，改为无底色的 `x` 字形和 56×56 透明点击区。禁用色等于常态色，消除打开时的灰色闪烁。
  - 面板外点击区改为透明。平铺压暗改为程序生成的轻微暗角，手机本体基本不变暗。
- 动效：卡片在手机拿起完成后约 0.26 秒内以纯透明度淡入，暂停时停住。关闭仍立即收起，由原 0.25 秒放回承担退出动作。
- 窄屏：右侧空间不足时先收窄卡片，仍不足再改到画面下方居中。同一个参数可把整体放置切换为下方居中备选方案。
- 不改变的内容：
  - 底部来信通知、手机模型、拿起／放回姿态与时长。
  - 点击、关闭、暂停、清理规则。
  - `OST_S02_MSG`／`DLG_S04_VM` 的文本与本地化值。
  - 不新增文字、ID、头像、姓名框、图标或声音。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `postoffice-chapter-one-flow`：
  - 新增 S02／S04 共用阅读卡外观要求。
  - 修订“留下分支自动工作并收到消息”场景中“显示原英文消息UI”的措辞，避免被理解为必须保留旧 UI。
  - S04 继续使用“S02同款覆盖UI”，其要求不变。

## Impact

**场景与文件**

- 场景：在 `Assets/Scenes/PostOffice.unity` 中原位修改 S02、S04 两份阅读 UI 的样式，并新增暗角和线框子物体。不改对象名称、序列化引用或父子关系。
  - 该场景当前在共享工作区的 default changelist 中以独占锁打开，内容与 depot #25 相同。apply 前须确认 Codex 没有并行的场景改动。
- 新增文件（apply 后需 Mark for Add，由用户执行或另行授权代理执行）：
  - `Assets/Scripts/PostOffice/H3/PostOfficePhoneReadingView.cs`
  - `Assets/Scripts/PostOffice/H3/PostOfficePhoneReadingVignette.cs`
  - `Assets/Editor/PostOffice/H3PhoneReadingStyleSetup.cs`
  - `Docs/H3PhoneReadingStyle.md`
  - 以及 Unity 生成的 `.meta`
- 不需要 checkout，也不修改：
  - `PostOfficeS02PhoneMessage.cs`、`PostOfficeS04PhoneMessage.cs`
  - `H3S02PhoneSetup.cs`、`H3S04PhoneSetup.cs`
  - `NotoSansSC-S1-Dynamic.asset` 及其材质（本地 #19，depot 已到 #20）
  - `en.json`／`zh.json`（kshuai 正在编辑）
  - TMP Settings
- 玩法、叙事、Prefab、Package、构建配置无变化。

**依据（已对照）**

- GameDesign（`../docs/ImPossible_TheUndelivered_GameDesign_ZH.md`）：
  - `### S02｜没有地址的人`（L55-59）、`### S04｜时间流逝的方式`（L69-75）。
  - `## 7. 共用规则与制作验收`（L181-195）：物件检查为点击检查、点击或 ESC 关闭特写；无头像、姓名框；办公室无常驻 HUD。
  - `## 2`（L33）：配色、字体仍待团队确定。
- DevPlan（`../docs/ImPossible_TheUndelivered_DevPlan_Simple.md`）：
  - L5：S02 点阅手机。
  - L54：H3 已归档，含“可忽略的S02／S04点阅手机”。
  - L113：字体与配色待定；已有工程选型先核查复用。
  - L130：声音另起 change；下一项为 H4。
- 场景规范 `../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md`：
  - S02：`### 季度业绩`（L135-138）、`### UI`（L140-143）、`### 不该做什么`（L153-158）。
  - S04：`### S04.1` 周五与规则（L230-238）、`### UI`（L259-262）、`### 不该做什么`（L269-273）。
- 辅助：
  - `10_art_direction`：§6 UI 风格（L75-85）、§8（L98-105）。
  - `05_systems`：§2 `### 检查`（L92-96）。
  - `03_emotional_pacing`：§7（L138-155）、§9（L173）。
  - `12_codex_guide`：L18、L148。

**冲突与差异**

本 change 不改变以下口径，只列出供审核：

- **S02／S04 呈现方式。** 04a 原设计为 S02 屏幕角落自动显示、S04 看向手机即出现“发送者和播放”UI，GameDesign S04 也写“手机 UI 只在看向它时出现”。现行做法是 Henry 于 2026-10-26／27 批准的点击阅读，本次只改外观。
- **关闭方式。** 05 §2 与 GameDesign §7 允许 ESC 关闭特写，现行只有右上角 X 和卡外点击。本次不新增输入。
- **卡片位置。** 10 §6 写“备忘录/信封特写：屏幕中心，背景稍暗”。本方案让手机留在屏幕中心，文字作为旁注放在右侧，这是对 10 §6 未勾选的“特写框设计”的一个提案，需 Henry／美术确认。12 L148 也写明 UI 设计归 10 与团队。
- **开发计划。** DevPlan 未列这项美化，并把 H4 列为下一项（L130）。这是用户直接要求的 H3 收尾修整，不改变 H4 顺序。

**假设**

- 放置参数取自当前拿起姿态（0.48 m、缩放 1.4251264、竖直 FOV 60）和本地 Library 截图测量。
- 游戏内手机屏幕渲染为浅色，不是诺基亚绿。
- 非 16:9 的位置是按 FOV 推算的，需 apply 后截图确认。
- 本 change 名称较宽，目前只包含手机阅读 UI；其他第一章修整如需加入，再更新本 change 的产物。

**验证**

不运行 Unity 编译、自动化测试或 Player 构建。验收由用户在 Unity 6000.3.23f1 Editor 中按 tasks 手动操作和截图检查。
