# Ashvale (MJ3D) — instructions for Claude Code

This repo is **Ashvale**: a Unity 3D action-RPG by **MJStudio**, headed for a **Steam release** (since 2026-10-26 no longer a hobby project: release-quality code, no leaks, never break saves).
The Unity project is in `MJ3D/` (one level below the repo root). Blender sources are in `Blender/`.

## Read first, every session
1. `Docs/Ashvale/ashvale-working-rules.md`: how to work with the user.
2. `Docs/Ashvale/ashvale-dev-status.md`: the full development status and handoff (long; read the top sections, then search it as needed).
3. `Docs/Ashvale/ashvale-art-rules.md`: before making any new content.

Design docs (read the one for the chapter you are working on):
- `ashvale-world-story.md`: the whole game's story, chapters 0–XII, the world map.
- `ashvale-chapter0-plan.md`: Chapter 0, The Quiet Life (the tutorial).
- `ashvale-chapter3-design.md`: Chapter III, Saltreach + the voyage.
- `ashvale-chapter4-design.md`: Chapter IV, the ghost galleon.
- `ashvale-chapter5-city-plan.md` / `ashvale-chapter5-story.md`: Chapter V, Vellmark.

These docs are copies of the claude.ai Project **MJ3D**. After you finish a piece of work, update
`Docs/Ashvale/ashvale-dev-status.md` (add a short dated section) so other chats see it too.

## Standing rules (short version; the docs have the details)
- Ask questions with the clickable multiple-choice tool (AskUserQuestion), not as a text list.
- If you have any question, observation or suggestion about the user's prompt, ask first and double-check. Never act on your own interpretation of what the user meant.
- The user writes Lithuanian or English. The game's text is in English.
- Free assets only (Kenney, Quaternius, Poly Haven, KayKit, Mixamo, Google Fonts OFL). Never paid ones.
- New models are made in Blender in the game's style. The user approves preview renders before export. No primitive stand-ins in finished content.
- **Git: the user commits with GitHub Desktop.** Never `git push` (and never run git from inside Unity). When a phase is done, suggest a commit summary.
- Back up the user's saves (`%USERPROFILE%/AppData/LocalLow/MJStudio/Ashvale/ashvale_save*.json` — slot 1 is `ashvale_save.json`, slots 2–4 `ashvale_save_2.json`… since 2026-10-27 — each with its `.bak`; before 2026-10-26 `DefaultCompany/MJ3D`, kept as an archive) before any play test and restore them after. Never overwrite, rename or delete them. Play tests leave the remembered slot in PlayerPrefs (`ashvale.saveSlot`) pointing at a real slot.
- Keep old saves loading: never rename or delete item, quest, flag or NPC ids; add new ones.
- Every new cutscene goes into the Cutscene Gallery.
- The title menu shows the save's chapter (backdrop + music).
- After every play test, open the Title scene in the editor.
- One scene-saved MonoBehaviour per file; the file name matches the class name.

## Tech
- Unity 6.3 LTS (6000.3.4f1), URP 17.3, new Input System only, AI Navigation 2.0.9, uGUI.
- Code in `MJ3D/Assets/_Game/` (Scripts, Data, Prefabs, Scenes, Tests, Editor, Art).
  Assemblies: `Ashvale.Runtime`, `Ashvale.Editor`, `Ashvale.Tests.EditMode`.
- Run the EditMode tests after changes; they must all pass.
- Several Unity projects live on this PC (e.g. MJ Arena). If you use the Unity MCP, make sure the active
  instance is **MJ3D** (the instance is named after the folder; `Application.productName == "Ashvale"` since 2026-10-26).
