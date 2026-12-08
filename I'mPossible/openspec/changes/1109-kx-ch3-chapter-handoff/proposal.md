## Why

当前 Ch2 双任务结束仍触发 Noah／南站十图演示并致谢。正式主线需要在真实完成后单次进入 S07／V08，再携带蓝屋信与便条进入新的 Ch3。

## What Changes

- 完整双任务正式出口由旧十图结尾改接 S07／V08（视频内取出蓝屋信并呈现周日便条）、Ch3_Dev；不增加视频外检查门槛。
- 沿用 Q1／RoseBadge 完成合同、单次通知、有效等待和淡黑，并保留 Q1-only 演示的隔离。
- 保留 Ch3 直接开发入口，正式同局切场景不重置 Ch2，不误用旧 S08／S10 数据。
- 明确旧十图仍可按独立开发预览使用，但正式出口不自动播放；更新对应主能力的 delta。

本 change 对应七项拆分中的第 7 项，受影响场景为 S07／V08 → S08 → S09。前置：`1109-kx-ch3-foundation`、`1109-kx-ch3-blue-house-investigation`、`1109-kx-ch3-ferry-cost-note`、`1109-kx-ch3-home-consequence-note`、`1109-kx-ch3-final-choice`、`1109-kx-ch3-dual-endings`。

依据：[Game Design §5／§6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5／新版 H5／H6](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[Story 场景 12–18](../../../../docs/the-undelivered/zh.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。

冲突处理：DevPlan K5 和 04c 仍有场景购票／返回邮局出口、不用选择按钮等旧描述；以用户 2026-11-08 已确认并写入 Game Design／Story 的“任选信息源 → 连续双便签 → 两按钮选择；B 直接回家、次日邮局”方案为准。本次新增的结局交接按下文 2026-11-11 确认方案，复用 Henry 已交付的带结局参数 S10；不修改 Henry 归档或引用文档。

另查阅 [04b S07](../../../../docs/undelivered-design-bible/04b_scenes_ch2.zh-CN.md)：其旧 9:10／本季最后一班与回忆映射已被最新 Game Design 覆盖，不能恢复到新 S07。

## Capabilities

### New Capabilities

- `ch3-chapter-handoff`：Ch2 到 Ch3 章节交接与整体联调。

### Modified Capabilities

- `street-chapter-two-ending`：完整双任务正式出口改接 S07，十图只作为独立开发预览。

## Impact

CompactDistrict/Q1/Q1DeliveryController、DistrictDeliverySession、StreetChapterTwoEndingController 与相关出口绑定；S07／V08 数据与主线读信交接；Chapter3 正式入口；按需 Ch3_Dev／CompactDistrict_dev Scene 与 EditorBuildSettings，供运行时加载使用，不执行构建。

Unity 已核对为 6000.3.23f1；沿用现有 Package 与渲染管线。本次仅提出规划，不修改 Scene、Prefab、脚本、引用文档或构建配置。正式资源不足时明确占位；不将 Unity 编译、自动化测试或 Player 构建列为本 change 的默认验收。

## 2026-11-11 已确认的正式结局交接

用户已确认：**双便签选择 → Ch3 淡黑 → 直接进入 PostOffice 对应结局**，不再由 Ch3 播放独立 `V10_A`／`V10_B`。接口为 `ImPossible.PostOffice.H5.PostOfficeS10Entry.LoadPostOfficeAtS10(ending, expectedGeneration)`，FERRY 映射 `PostOfficeS10EndingVariant.WorthDeliver`，HOME 映射 `PostOfficeS10EndingVariant.Later`。

Game Design／DevPlan／04c 中尚存的独立 AI 结局视频及“禁止调用 S10”是旧技术路线；本次用户确认允许调用 Henry 已交付的**带参数、两套作者道具**的 S10，不能把它误当成无分支的旧共同结局。历史剧情的跨夜寻找、回信与照片等仍需与邮局呈现单独核对，入口参数本身不能证明这些内容已实现。Henry 接口与场景是下游依赖，不在本批重写；本次只更新 OpenSpec 计划。
