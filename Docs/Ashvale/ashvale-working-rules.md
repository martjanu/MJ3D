# Ashvale – Working rules with the user (read first in every chat)

## Questions to the user (2026-10-25)
- **Always ask questions with the clickable multiple-choice tool (AskUserQuestion)** — never as a plain text list the user has to answer by typing.
- Group related questions (up to 4 per call, 2–4 options each); put the recommended option first and mark it "(Recommended)".
- The user can still type their own answer via "Other".

## Double-check before acting (2026-10-26)
- **If you have any question, observation or suggestion about the user's prompt, ask first** (AskUserQuestion) and wait for the answer. Never interpret or guess what the user meant and then act on that guess.
- When a prompt could be read more than one way, or you would add, change or skip something the user didn't name, confirm it before doing the work.

## Art (see ashvale-art-rules.md)
- All new models are made in Blender in the game's style and approved by the user from preview renders before export. No primitive / block stand-ins in finished content.

## Other standing rules (collected from the dev-status doc)
- Reply in English (the user writes Lithuanian or English); the game is in English.
- Free assets only.
- The user commits with GitHub Desktop; never `git push` from inside Unity.
- Back up the user's save before any play test and restore it after.
- Every new cutscene goes into the Cutscene Gallery.
- The title menu shows the save's chapter (backdrop + music).
- After every play test, open the Title scene in the editor.
- **Review sheets (2026-10-27, updated 2026-10-29)**: **at the end of every chapter**, run **Unity › Ashvale › Build Review Sheets** (about 2 minutes, nothing saved). It rebuilds `Docs/Ashvale/Sheets/` — `index.html`, `ui.html`, `characters.html` (every NPC + the hero in each wearable item), `enemies.html` — and, by the user's request of 2026-10-29, **`models.html`: every environment and prop model (the Blender kits) from two angles with its name, grouped by chapter/kit** (still to be added to the tool). Then tell the user what's new. Commit the sheets with the chapter. While fitting gear, `ReviewSheets.Run(false, heroOnly: true)` in a running game re-shoots only the hero.
- **Work the queue without pausing (2026-10-27)**: once a task queue is agreed, go from one task to the next without waiting for a go-ahead; leave approvals (models, audio lists, UI changes) for the user to review and carry on.
- **Chapter VI and later: don't start anything on your own.** The user defines the storyline base and the key elements first (2026-10-26). Designing details inside Chapter V is fine.
- **Real-world sounds (2026-10-28)**: if something would make a sound in the real world, the game plays one. That means impacts, landings, things surfacing from water or sand, breaking, collapsing, setting things down, tools at work, in cutscenes and in gameplay. Check every new or changed scene for this without being asked. If unsure whether a moment needs a sound, ask the user. When recordings replace synth sounds, no place may go silent.
