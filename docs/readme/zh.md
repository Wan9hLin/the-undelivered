---
title: Parallel Docs 使用说明
description: 本地三语 Markdown 文档工作台
lang: zh
translationKey: readme
updated: 2026-09-02
---

# Parallel Docs 使用说明

Parallel Docs 是一个只在本地运行的中、韩、英三语文档工作台。浏览器中的左右两栏显示同一个文档的两个语言版本，每一栏顶部都可以独立切换语言。

## 快速开始

需要 Node.js 22.13 或更高版本。在 `web-app` 目录运行：

```powershell
npm install
npm run dev
```

打开终端打印的本地地址，通常是 `http://localhost:3000`。使用 `Ctrl+C` 停止服务。

## 保持服务运行并允许局域网访问

开发服务会一直运行到启动它的终端被关闭，或按下 `Ctrl+C`。如果要让本机和同一局域网内的设备访问，请在 `web-app` 目录运行：

```powershell
npm run dev -- --hostname 0.0.0.0
```

本机访问 `http://localhost:3000`，局域网访问 `http://<local-LAN-IP>:3000`，例如 `http://172.24.18.66:3000`。要让服务持续运行，请保持这个 PowerShell 窗口和电脑处于运行状态。也可以从项目根目录另开一个不会自动关闭的 PowerShell 窗口：

```powershell
Start-Process powershell -ArgumentList '-NoExit', '-Command', "Set-Location '$PWD\web-app'; npm run dev -- --hostname 0.0.0.0"
```

关闭服务时，在运行服务的窗口按 `Ctrl+C`。

## 项目结构

```text
Im_Possible/
├─ docs/<document-id>/
│  ├─ zh.md
│  ├─ ko.md
│  └─ en.md
└─ Multilanguage-doc-platform/
   ├─ .codex/skills/sync-doc-translations/
   ├─ web-app/
   │  └─ app/
   ├─ IMPLEMENTATION_PLAN.md
   ├─ .p4ignore.txt
   └─ README.md
```

每个文档目录必须包含 `zh.md`、`ko.md` 和 `en.md`。目录名就是稳定的文档 ID。

## 新增文档

1. 在 `../docs` 下建立一个小写短横线命名的目录，例如 `release-process`。
2. 复制已有文档的 frontmatter，并把三个文件的 `translationKey` 设为同一个目录名。
3. 先完整写好任意一种语言，再调用同步 skill。
4. 新增目录后重启开发服务；修改现有 Markdown 时通常会自动刷新。

## 一键同步翻译

在 Codex 中明确指出刚修改的源文件，然后调用：

```text
$sync-doc-translations 以 ../docs/readme/zh.md 为源，同步另外两个语言版本。
```

Skill 会把指定源文件当作唯一内容依据，更新同目录下另外两种语言，并保留 Markdown 结构、代码、命令、路径、URL 和 frontmatter 键。它不是后台文件监听器；每次完成源语言修改后调用一次。

## 校验文档集

可以独立运行 skill 附带的确定性校验：

```powershell
node .codex/skills/sync-doc-translations/scripts/validate-docs.mjs --root ../docs
```

校验会检查三语文件是否齐全、frontmatter 是否一致，以及标题、代码块和链接目标等结构是否对齐。

## 使用界面

- 从左侧文档列表选择一个文档。
- 用每个阅读栏顶部的 toggle 选择中文、한국어 或 English。
- 使用 **Swap** 交换左右两栏的语言。
- 窄屏设备会把两个阅读栏上下排列。

## Perforce 工作流

整个项目（包括普通 `.md` 文档）由父级 Perforce 工作区管理。修改已受控文件前运行 `p4 edit`；新增文件使用 `p4 add`。使用 `p4 opened` 和 `p4 diff` 检查结果，再将三个语言文件一起提交。

```powershell
p4 edit ../docs/readme/zh.md ../docs/readme/ko.md ../docs/readme/en.md
p4 opened
p4 diff
p4 submit
```

项目根目录的 `p4ignore.txt` 会排除 `.git`、依赖、本地环境文件和构建产物，同时让源码与文档在 P4V 中保持可见。不要把凭据或本地环境文件加入 Perforce。

## 本地构建

运行 `npm run build` 验证生产构建。项目不需要数据库、登录、外部 API 或云部署；`p4ignore.txt` 会排除 `node_modules`、`.vinext`、`.wrangler` 和 `dist` 等生成内容。
