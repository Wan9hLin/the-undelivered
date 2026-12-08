---
title: Parallel Docs Guide
description: Local trilingual Markdown documentation workspace
lang: en
translationKey: readme
updated: 2026-09-02
---

# Parallel Docs Guide

Parallel Docs is a local-only workspace for Chinese, Korean, and English documentation. Two browser panels show different language versions of the same document, and the language can be switched independently at the top of each panel.

## Quick start

Node.js 22.13 or newer is required. Run these commands from `web-app`:

```powershell
npm install
npm run dev
```

Open the local address printed in the terminal, usually `http://localhost:3000`. Press `Ctrl+C` to stop the server.

## Keep the server running and allow LAN access

The development server runs until the terminal that started it is closed or you press `Ctrl+C`. To allow access from this computer and other devices on the same LAN, run this from the `web-app` directory:

```powershell
npm run dev -- --hostname 0.0.0.0
```

Use `http://localhost:3000` on this computer and `http://<local-LAN-IP>:3000` from another device, for example `http://172.24.18.66:3000`. Keep the PowerShell window and the computer running to keep the service available. To open a separate PowerShell window that stays open, run this from the project root:

```powershell
Start-Process powershell -ArgumentList '-NoExit', '-Command', "Set-Location '$PWD\web-app'; npm run dev -- --hostname 0.0.0.0"
```

To stop the service, press `Ctrl+C` in the window running it.

## Project structure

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

Every document directory must contain `zh.md`, `ko.md`, and `en.md`. The directory name is the stable document ID.

## Add a document

1. Create a lowercase, hyphenated directory under `../docs`, such as `release-process`.
2. Copy the frontmatter from an existing document and set `translationKey` in all three files to that directory name.
3. Finish one language version first, then invoke the synchronization skill.
4. Restart the development server after adding a directory. Edits to existing Markdown usually refresh automatically.

## Synchronize translations in one step

In Codex, explicitly name the source file you just edited and invoke:

```text
$sync-doc-translations Use ../docs/readme/en.md as the source and synchronize the other two language versions.
```

The skill treats the specified source as the sole content authority, updates the other two files in its directory, and preserves Markdown structure, code, commands, paths, URLs, and frontmatter keys. It is not a background file watcher; invoke it once after finishing a source-language edit.

## Validate document sets

You can run the deterministic validator bundled with the skill separately:

```powershell
node .codex/skills/sync-doc-translations/scripts/validate-docs.mjs --root ../docs
```

It checks that all language files exist, frontmatter agrees, and structural elements such as headings, code fences, and link destinations remain aligned.

## Use the interface

- Select a document from the list on the left.
- Use the toggle at the top of each reading panel to choose 中文, 한국어, or English.
- Use **Swap** to exchange the panel languages.
- On narrow screens, the two reading panels stack vertically.

## Perforce workflow

The complete project, including its ordinary `.md` documents, is managed in the parent Perforce workspace. Before changing tracked files, run `p4 edit`; use `p4 add` for new files. Review the result with `p4 opened` and `p4 diff`, then submit the three language files together.

```powershell
p4 edit ../docs/readme/zh.md ../docs/readme/ko.md ../docs/readme/en.md
p4 opened
p4 diff
p4 submit
```

The project-root `p4ignore.txt` excludes `.git`, dependencies, local environment files, and build output while keeping source and documentation visible to P4V. Do not add credentials or local environment files to Perforce.

## Local build

Run `npm run build` to verify the production build. The project needs no database, login, external API, or cloud deployment; `p4ignore.txt` excludes generated `node_modules`, `.vinext`, `.wrangler`, and `dist` content.
