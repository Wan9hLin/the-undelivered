## Why

最新 Story 将原 CLOSE 章改名为 UNDELIVERED，而邮局章、篮子标签和相关文字仍沿用 CLOSE。Q1 的 UNDELIVERED 与新 Q2 信封的 UNDELIVERABLE 也需要保持清晰区分。

## What Changes

- 将玩家可见的 CLOSE／关闭或结案类别名称统一为 UNDELIVERED／未送达，覆盖实际使用的章文字、篮子标签、落印可见内容与提示。
- DELIVER／HOLD／RETURN 保持，分信仍是四类；内部 Close 枚举、序列化值、正确答案、点击和落印逻辑保留。
- Q1 使用 UNDELIVERED；新 Q2 使用表达地址模糊的 UNDELIVERABLE，只是该信封的已有邮务标记，不新增第五枚章、第五类分信或新篮。
- 邮局与复用它的章节沿用同一名称映射；烘焙美术无法直接修改时记录实际资源与替换需求，验收时不能只改脚本文案就宣称贴图已同步。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `postoffice-s1-opening`：对玩家可见的第四类名称和其复用范围增加统一规范，保留现有分类行为。

## Impact

- 预期涉及 `Assets/Scripts/PostOffice/S1/S1PrototypeContent.cs`、必要的 `S1OpeningController.cs`／`Assets/Scripts/PostOffice/Common/PostOfficeMailDeck.cs`、EN／ZH 表、`Assets/Scenes/PostOffice.unity` 及实际包含 CLOSE 的章／篮标签／贴图材质资产。先盘点实际引用再列 checkout；不批量替换所有代码中的 Close，不顺带改关闭按钮或关门逻辑。
- 独立于电影院／玫瑰石双任务集成，可单独验证；与现有 `refine-postoffice-experience` 的已完成办公室改动顺序合并，保留现有本地修改，不修改其已勾任务。
- 依据：Story Q1“信封与 Note”明确更名；对照 GameDesign §3 S01／§6 S10、DevPlan §1／H2／H5、`../docs/undelivered-design-bible/04a_scenes_ch1.zh-CN.md` 的 S01.2，及 `04c_scenes_ch3_epilogue.zh-CN.md` 的 S10。旧文档仍规定 CLOSE，本次按用户指定 Story 仅更新名称，不重新设计四类判断规则或第五篮体验；引用设计文档暂不修改。
- 保持 Unity `6000.3.23f1` 和现有资源 GUID／Package。用户手动验收标签、正误章反馈、入篮、自动分信及 S10 复用；不主动编译、自动测试或 Player 构建。
