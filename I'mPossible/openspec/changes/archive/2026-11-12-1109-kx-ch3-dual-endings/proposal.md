## Why

Ch3 选择界面已能锁定分支并在淡黑后发布结束请求，但还没有正式接收端。Henry 已交付 Later／WorthDeliver 两种带参数的同局 PostOffice 入口，用户确认直接复用，以替代原先由 Ch3 独立播放双视频的交付方式。

## What Changes

- 将原第 6 项调整为“PostOffice 双结局接口接入”，保留 change 与 capability 名称以维持依赖关系。
- 订阅淡黑结束后的有效请求，FERRY → WorthDeliver，HOME → Later，携带原会话代数只加载一次。
- 处理输入／黑幕所有权、加载被拒绝或失败、暂停、重开和离场清理；保留 Henry 的场景、演出及片尾所有权。
- 交付双分支联合验收步骤与已知叙事／素材差距，不再建立 Ch3 的 V10_A／V10_B 独立播放槽。

依据：[Game Design §5–6](../../../../docs/ImPossible_TheUndelivered_GameDesign_ZH.md)、[DevPlan K5／H5 与 2026-11-10 H5 归档说明](../../../../docs/ImPossible_TheUndelivered_DevPlan_Simple.md)、[04c S08／S09](../../../../docs/undelivered-design-bible/04c_scenes_ch3_epilogue.zh-CN.md)以及[Henry 接口说明第 20 节](../../../Docs/H5PostOfficeEpilogue.md)。前置：`1109-kx-ch3-final-choice` 的有效选择事件与 Henry 的现有 PostOffice 配置。

## 2026-11-11 已确认的正式结局交接

用户已确认：**双便签选择 → Ch3 淡黑 → 直接进入 PostOffice 对应结局**，不再由 Ch3 播放独立 `V10_A`／`V10_B`。接口为 `ImPossible.PostOffice.H5.PostOfficeS10Entry.LoadPostOfficeAtS10(ending, expectedGeneration)`，FERRY 映射 `PostOfficeS10EndingVariant.WorthDeliver`，HOME 映射 `PostOfficeS10EndingVariant.Later`。

Game Design／DevPlan／04c 中尚存的独立 AI 结局视频及“禁止调用 S10”是旧技术路线；本次用户确认允许调用 Henry 已交付的**带参数、两套作者道具**的 S10，不能把它误当成无分支的旧共同结局。历史剧情的跨夜寻找、回信与照片等仍需与邮局呈现单独核对，入口参数本身不能证明这些内容已实现。Henry 接口与场景是下游依赖，不在本批重写；本次只更新 OpenSpec 计划。

## Capabilities

### New Capabilities

- `ch3-dual-endings`：Ch3 已提交选择到 PostOffice 对应结局的单次同局交接与失败恢复。

### Modified Capabilities

无；使用 Henry 现有公开入口，不改写其已交付的 S10 合同。

## Impact

拟新增 Chapter3 结局接收器与 Ch3_Dev 的接收器绑定；按需最小适配 Chapter3FinalChoice 的可恢复交接与提示。复用 PostOfficeS10Entry／PostOfficeS10Controller、已有会话与输入控制。PostOffice 已在 EditorBuildSettings 中启用；不更改 Henry 的 H5 运行代码、道具、镜头或材质，不新增 Package，不默认编译、自动化测试或构建。
