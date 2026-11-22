# Analog Horror Screen FX — Free Sampler

4 screen overlays for analog horror, found-footage, PSX and retro horror games and videos. Drawn as pixel art at 640x360 and also exported at 1920x1080 (exact 3x pixel copies, no blur).

| Overlay | Frames | FPS | Loop | Covers the screen | What it is |
|---|---|---|---|---|---|
| rec_hud | 24 | 12 | yes | no (transparent) | Camcorder recording: blinking REC dot, low battery, SP, date, time, corners |
| static_light | 8 | 12 | yes | no (transparent) | Sparse grain and dropout dashes on top of the game |
| scanlines | 1 | 1 | still | no (transparent) | CRT scanlines, every other row darkened |
| vignette | 1 | 1 | still | no (transparent) | Dark edges in stepped pixel bands |

## Files
- `overlays/<name>/640x360/` and `overlays/<name>/1920x1080/` — transparent PNG frame sequences (`<name>_000.png`, `_001.png` …)
- `previews/` — every overlay playing over a sample corridor (GIF), or a PNG for the stills
- `documentation/overlays.csv` — the table above

## How to use
**Godot 4:** add a CanvasLayer with a TextureRect (anchors Full Rect, Stretch Mode Scale, Texture Filter Nearest). For animated overlays use an AnimatedSprite2D with a SpriteFrames resource made from the frame files at the listed FPS, or swap the TextureRect's texture from a script.
**Unity:** put a full-screen UI Image on a Screen Space Overlay canvas and animate its sprite with the frames (Sprite Mode Single, Filter Mode Point, Compression None).
**GameMaker:** import a frame sequence as one sprite (drag all frames in), set the sprite speed to the listed FPS and draw it in the Draw GUI event stretched to the GUI size.
**Video editors (Premiere, DaVinci Resolve, CapCut …):** import the 1920x1080 folder as an image sequence at the listed FPS and put it on a track above your footage. Use the 640x360 files only if your editor scales with nearest neighbour.

Opaque overlays (static_full, no_signal, color_bars) cover the whole picture: use them as cuts or transitions. All others are transparent where the game shows through.
Text on the HUD overlays is set in the LESED Gravewire pixel font.

## Checks
Every frame was re-read from disk: sizes, RGBA mode, frame counts, and that each 1080p frame is an exact 3x copy of the 640x360 frame. Problems found: 0.

## License
See LICENSE.txt. Made by LESED — https://lesed.itch.io
