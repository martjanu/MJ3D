# Writes Tools/listen_music.html: a page with a player for every rendered music track (Tools/render_music.py), so the
# tracks can be heard in a browser before they're kept. The page points at the local files (it is git-ignored).
import os, html

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MUSIC = os.path.join(ROOT, "MJ3D", "Assets", "_Game", "Resources", "Audio", "Music")

rows = []
for kind in sorted(os.listdir(MUSIC)):
    folder = os.path.join(MUSIC, kind)
    if not os.path.isdir(folder): continue
    for f in sorted(os.listdir(folder)):
        if f.endswith(".ogg"):
            rel = "../MJ3D/Assets/_Game/Resources/Audio/Music/" + kind + "/" + f
            rows.append(f'<div><span>{html.escape(kind)}</span><audio controls loop preload="none" src="{html.escape(rel)}"></audio></div>')
page = ('<!doctype html><meta charset="utf-8"><title>Ashvale – music</title>'
        '<style>body{font-family:sans-serif;background:#1e1b18;color:#eee;margin:24px}div{margin:6px 0}'
        'span{display:inline-block;width:180px;color:#e8c98a}</style>'
        '<h1>Ashvale music with real instruments</h1><p>Each track loops. Say which ones to redo or drop.</p>' + "".join(rows))
open(os.path.join(ROOT, "Tools", "listen_music.html"), "w", encoding="utf-8").write(page)
print(len(rows), "tracks")
