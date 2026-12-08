## Why

第二章玩家用数字键拿出信件，目前需要换到 Esc 才能用键盘收起。用同一个数字键完成拿出和收起，并借用第一章的操作提示样式，让玩家能在查看时看到翻面与返回方法。

## What Changes

- 按 1 或 2 打开对应信件，再按同键收起并恢复街区操作。查看期间按另一个有效数字键仍直接切换。
- **BREAKING** 移除手动信件查看的 Esc 收起入口，保留有效信外点击收起和 Tab 暂停／继续。
- 以信封上方居中的双语文字替换左上角 Esc 提示，文字风格参照 Ch1，说明左右拖动翻面和同键收起。切换信件时更新数字，暂停与收起时隐藏。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `delivery-letter-inspection` — 同键收起、信外点击和信封上方动态提示。
- `compactdistrict-demo-controls` — 更新街区与 Demo 对信件查看关闭键的约定。
- `chapter-two-first-person-feedback` — 更新收起信件后恢复镜头、准星和光标的验收入口。

## Impact

- 作用于 `CompactDistrict_dev` 手动信件查看，涉及独立查看控制器、提示 UI 和中英文文本。
- 《ImPossible_TheUndelivered_GameDesign_ZH》第二章手动查看、《ImPossible_TheUndelivered_DevPlan_Simple》10 月 28 日设计同步与变更表，以及 `04b_scenes_ch2.zh-CN.md` 的 S06「两封活动信与查看／手动验收」仍描述 Esc 收起。本提案按已确认需求替换该操作，沿用三份文档的信外点击、拖动翻面和 Tab 规则。
- 同一场景文档的 Q1「故事、空间与信件」和 Q2「故事、空间与信件」确定两封信的内容与叙事边界。实现沿用原映射、资源、交付状态和其他特写输入。
