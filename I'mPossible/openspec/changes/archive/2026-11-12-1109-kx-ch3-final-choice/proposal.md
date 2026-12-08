## Why

两张便签需要形成可阅读、平等的比较界面，并将玩家的一次主动点击稳定交给一个结局。场景出口与等待不再承担最终选择。

## What Changes

- 两张写完自动分列左右，保留完整内容，各显示一个对应按钮。
- 左侧“坐船去岛上送信”提交 FERRY，右侧“直接回家”提交 HOME，结果写入一次。
- 统一输入锁、交接淡黑、暂停与错误恢复，提供独立结局事件供任务 6 订阅。

本 change 对应七项拆分中的第 5 项，受影响场景为 S08.5／故事场景 15 最终选择。前置：`1109-kx-ch3-home-consequence-note`。

依据：[Game Design §5／§6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[开发计划 K4／K5／新版 H5／H6](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[Story 场景 12–18](../../../../docs/the-undelivered/zh.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)。

冲突处理：DevPlan K5 和 04c 仍有场景购票／返回邮局出口、不用选择按钮等旧描述；以用户 2026-11-08 已确认并写入 Game Design／Story 的“任选信息源 → 连续双便签 → 两按钮选择；B 直接回家、次日邮局”方案为准。本次新增的结局交接按下文 2026-11-11 确认方案，复用 Henry 已交付的带结局参数 S10；不修改 Henry 归档或引用文档。

纸面素材沿用任务 3 的共用配置：`Assets/SeashoreArt/Texture/Original Note.PNG`，在最终双便签比较中继续使用同一原图与动态文字层。

## Capabilities

### New Capabilities

- `ch3-final-choice`：双便签最终选择界面。

### Modified Capabilities

无；既有模块的复用不改变其原场景玩家合同。

## Impact

Chapter3 双便签布局／选择控制；Ch3_Dev uGUI／TMP／Button 绑定；SharedStateStore 的新本章状态定义与本地化按钮文本。

Unity 已核对为 6000.3.23f1；沿用现有 Package 与渲染管线。本次仅提出规划，不修改 Scene、Prefab、脚本、引用文档或构建配置。正式资源不足时明确占位；不将 Unity 编译、自动化测试或 Player 构建列为本 change 的默认验收。

## 2026-11-11 已确认的正式结局交接

用户已确认：**双便签选择 → Ch3 淡黑 → 直接进入 PostOffice 对应结局**，不再由 Ch3 播放独立 `V10_A`／`V10_B`。接口为 `ImPossible.PostOffice.H5.PostOfficeS10Entry.LoadPostOfficeAtS10(ending, expectedGeneration)`，FERRY 映射 `PostOfficeS10EndingVariant.WorthDeliver`，HOME 映射 `PostOfficeS10EndingVariant.Later`。

Game Design／DevPlan／04c 中尚存的独立 AI 结局视频及“禁止调用 S10”是旧技术路线；本次用户确认允许调用 Henry 已交付的**带参数、两套作者道具**的 S10，不能把它误当成无分支的旧共同结局。历史剧情的跨夜寻找、回信与照片等仍需与邮局呈现单独核对，入口参数本身不能证明这些内容已实现。Henry 接口与场景是下游依赖，不在本批重写；本次只更新 OpenSpec 计划。
