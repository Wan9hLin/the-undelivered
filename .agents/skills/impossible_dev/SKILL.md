---
name: impossible_dev
description: impossible 项目的开发流程入口。用户调用 /impossible_dev，或希望查看 OpenSpec change 状态并选择下一步时，先列出当前状态，再引导选择 discuss、propose、apply 或 archive；apply 和 archive 必须继续选择符合条件的具体 change。
---

# impossible / dev

`impossible` 是项目命名空间，`dev` 是这个命名空间下的开发技能。完整技能名为 `impossible_dev`，用户入口为 `/impossible_dev`。

本技能是现有 OpenSpec 技能的中转站：读取状态、让用户选择操作、在需要时让用户选择 change，然后在当前对话中执行对应技能。不要自行扩展需求；有影响流程或范围的疑问，直接向用户提出。

## 1. 读取当前状态

在 Unity 工程目录（仓库内的 I'mPossible/）执行只读查询：

```text
openspec list --json
```

若用户已指定独立 OpenSpec store，先用 `openspec store list --json` 确定 store id，并在后续支持该参数的查询和目标技能操作中持续传递 `--store <id>`。否则使用 CLI 返回的本地 root，不擅自切换项目或 store。

只处理活跃 change，不把 archive 中的历史 change 加入候选。对每个活跃 change 查询：

```text
openspec status --change "<name>" --json
openspec instructions apply --change "<name>" --json
```

使用返回的 `schemaName`、`artifacts`、`artifactPaths`、`changeRoot`、apply 的 `state`、`progress` 和任务列表判断状态。需要查看文件时，使用 CLI 解析出的路径，不假定所有 schema 都使用相同文件名。

状态分类：

| 展示状态 | 判断依据 | 下一步候选 |
| --- | --- | --- |
| 规划未就绪 / apply 受阻 | 缺少必需产物或 apply state 为 blocked；同时保留已有任务进度 | discuss；不列入 apply 或 archive 候选 |
| 已 propose，待 apply | proposal 或相应规划产物已存在，apply 就绪，有未完成任务且完成数为 0 | apply |
| apply 进行中 | apply 就绪，已完成部分任务，仍有未完成任务 | apply |
| 已完成，待 archive | apply state 为 all_done，任务明确全部完成，且必需产物均为 done 或 skipped | archive |
| 状态待确认 | 查询失败、字段不足或证据互相冲突 | 说明原因；不列入操作候选 |

完成数为 0 只表示“尚无任务标记完成”，不能据此断言历史上从未运行过 apply。产物全部完成也不等于实现完成。没有任务或任务数为 0 时，不单凭空任务清单认定已完成；若无法从 schema 和 CLI 明确确认完成条件，列为待确认。

展示一张简短的清单：change 名称、状态、任务进度（完成/总数）、可选操作或阻塞原因。为待 apply、apply 进行中和待 archive 分别给出数量；没有 change 时明确说明没有活跃 change。

CLI 不可用、项目未初始化或查询出错时，如实说明，不虚构状态，不自动安装、初始化或修改配置。个别 change 无法读取时仍列出其他可确认的结果。

## 2. 让用户选择操作

展示状态后，明确询问用户下一步选择，并等待回答：

- `discuss`：讨论需求、方案或当前阻塞，对应 `openspec-explore`。
- `propose`：提出新 change，对应 `openspec-propose`。
- `apply`：开始或继续实现已有 change，对应 `openspec-apply-change`。
- `archive`：归档已完成的 change，对应 `openspec-archive-change`。

使用可用的交互提问工具；不可用时直接在回复中提问。不要自动替用户选择，不把超时或没有回复当作选择。若用户在本次调用中已明确选择操作，可以沿用该选择，但仍要展示状态，并执行 apply/archive 的第二阶段提问。

某操作没有符合条件的 change 时，说明暂无候选，让用户重新选择操作。不要自动创建 change、选择受阻 change 或归档未完成的 change。

## 3. apply / archive 必须再次选择 change

用户选择 `apply` 或 `archive` 后，单独进行第二轮提问：

1. `apply` 只展示当前可 apply 且仍有未完成任务的 change，包含尚未开始和部分完成的情况。
2. `archive` 只展示明确已完成且尚未归档的 change。
3. 为候选提供编号、准确名称和任务进度；询问用户选哪一个，也允许返回操作菜单。
4. 即使只有一个候选，也必须等待用户明确选择；不要按最近修改时间、对话中的暗示或目标技能的单候选自动选择规则代选。
5. 用户回答不匹配、指向已归档或不符合条件的 change 时，解释原因并重新展示候选，不擅自替换。
6. 收到选择后，重新查询该 change 的 status 和 apply instructions。若状态已改变导致不再符合条件，更新列表并重新询问。

第二阶段的选择是必需的流程步骤，不与第一阶段的操作选择合并。这里只确定目标，archive 中的 spec 同步等后续决策仍由目标技能处理。

## 4. 执行对应技能

在进入选定操作时读取对应的本地技能文件，并在当前对话中遵循其流程：

| 用户操作 | 技能文件 |
| --- | --- |
| discuss | [openspec-explore](../openspec-explore/SKILL.md) |
| propose | [openspec-propose](../openspec-propose/SKILL.md) |
| apply | [openspec-apply-change](../openspec-apply-change/SKILL.md) |
| archive | [openspec-archive-change](../openspec-archive-change/SKILL.md) |

向目标技能传递用户需求、已选项目/store，以及第二阶段明确选定的准确 change 名称。宣布所选操作和 change；目标已明确后，不让下游技能再次猜选。

`discuss` 和 `propose` 不要求从已有 change 中选择；如用户尚未说明要讨论或提出什么，再询问具体内容。不要把菜单选择当作用户已经提供了需求。

执行 `propose` 时，在创建 change 前确定完整名称，格式为 `<MMDD>-<工程师简称>-<变更描述>`。日期取创建当天用户所在时区的月和日，各补足两位。若当前上下文没有明确的工程师简称，直接询问用户「这次 propose 使用哪个工程师简称？」并等待答复后再创建。

将简称转为小写，变更描述使用小写 kebab-case，以符合 OpenSpec CLI 的命名要求。例如，11 月 3 日由 `KX` 提出添加用户认证时，完整名称为 `1103-kx-add-user-auth`。将完整名称传给 `openspec-propose`，并在创建及后续查询中使用该名称。

缺少目标技能时，报告缺少的文件并停止该操作，不编造替代流程。不要为了中转而创建新对话或后台任务。

propose 完成后不自动 apply，apply 完成后不自动 archive。按目标技能汇报结果，用户再选择下一步时刷新状态并继续本入口流程。
