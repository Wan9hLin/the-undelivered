## 1. 实施

- [x] 1.1 绑定用户替换后的 Bluehouse 原门／BoxCollider，以及 NPC 门内、穿门、交谈、朝向和玩家站位锚点，交付 Inspector 清单。
- [x] 1.2 接入蓝屋信的独立身份及随信便条；在根 UI 下使用 Ch2 同款单信 hub，查看、实体翻面和 hint 与 Ch2 一致，取消独立 note 和读信区 E 提示，不写街区投递状态。
- [x] 1.3 以故事稿 S08-HOUSE-01 至 09 配置对白；复用 Ch2 字幕 prefab、共用 Next／分页／8 秒自动推进，以及便利店 NPC 出门／交谈／回屋动画。
- [x] 1.4 实现完整结束、中断重试、重复交互和本章重开，核对 IslandClueHeard 仅在末句完整结束后改变。

## 2. Unity Editor 手动验收

- [x] 2.1 由用户手动执行：在 Editor 从原位置出发，按 1 查看／翻面／收起附有便条的信，核对 Ch2 同款 hint；到 Bluehouse 原门按 E，检查开门／NPC 走出、同 prefab 字幕与 Next／自动分页、九句对白及回屋关门。
- [x] 2.2 由用户手动执行：出门／对话／回屋期间暂停、取消、重开，再回来重试；完成后重复敲门，确认无重复状态、信仍持有、NPC 与门复位，原 Ch2 行为保持。

## 3. 交付

- [x] 3.1 交付实际改动文件、Inspector 引用、可运行入口与终点清单；与 proposal 的影响范围逐项对照，列出新增与修改的 Scene／Prefab／脚本／资源。
- [x] 3.2 记录上述手动验收结果、尚未验证事项及素材缺口；确认未把未跑的检查或占位内容写成正式验收通过。

预计审核范围：Assets/Scenes/Ch3_Dev.unity；Chapter3 读信与蓝屋调查控制／数据；现有信件模型、材质与 NPC 动画引用；按需适配 DistrictStampedLetterInspectionController 的通用查看行为、EnvelopeInspectionMotion、DialogueSequencePlayer、SharedDialogueAdapter 与本地化文本。

## 2026-11-11 用户验收确认

用户在本对话确认本 change 已测试完毕，并明确授权同步主 specs、归档及所需 Perforce 操作。据此补记剩余任务完成；验收来源为用户确认，本次归档没有重新运行 Unity 编译、自动化测试或 Player 构建。此前实施记录中的待验收说明为当时状态，以本次确认作为归档依据。
