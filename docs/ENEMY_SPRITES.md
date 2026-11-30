# Enemy sprites: Blender to Unity

This turns the enemy model into 2D sprite frames in the same format as Puddle, so the game shows it automatically. It takes about 15 minutes once the model is done.

## What the game expects
- **36 transparent PNGs, 256 × 256**, saved in `Assets/_Project/Resources/Sprites/Enemy/`.
- **File names:**
  - `Idle_Down_00`…`03`, `Idle_Up_00`…`03`, `Idle_Side_00`…`03`
  - `Walk_Down_00`…`07`, `Walk_Up_00`…`07`, `Walk_Side_00`…`07`
- **Directions:** Down = facing the camera, Up = back view, Side = facing **right**. Unity mirrors the side frames for left.
- **Camera:** 35° top-down (¾ view), the same as Puddle. The script does all of this for you.

## Steps
1. **Pull `main`** so you have `Tools/Blender/render_topdown_sprites.py`.
2. **Get the model ready in Blender:**
   - It faces **−Y**: in Front view (Numpad 1) you see its face. If it faces the other way, set `FACING_OFFSET_DEG = 180` in the script.
   - Height: about 1.5–2.5 m looks right next to Puddle, who is about 2 m. The script frames any size, but similar heights keep the scale believable.
   - Delete or hide anything that isn't the enemy (floor, backdrop, extra cameras). Alternatively, put the enemy in its own collection and set `CHARACTER_COLLECTION = "Enemy"`.
3. **Animation (choose one):**
   - **No rig (fastest):** do nothing. The script adds a bob and side-to-side sway. If the legs are separate objects named `Leg_L` / `Leg_R` (or `Foot_L` / `Foot_R`), they also step.
   - **With a rig:** make two actions on the armature with **"Idle"** and **"Walk"** in their names, for example `Enemy_Idle` and `Enemy_Walk`, and tick the fake user (shield icon) on both. The script samples 4 idle frames and 8 walk frames evenly across each action's frame range, so make the walk a single loop.
4. **Render:**
   - **In Blender:** go to the Scripting tab, click **Open** and choose `render_topdown_sprites.py`. Change `OUTPUT = ...` near the top to the Unity folder, for example `r"C:\...\Game\Assets\_Project\Resources\Sprites\Enemy"`, then click **Run Script** (▶). It takes about 30 seconds.
   - **Or headless:**
     ```powershell
     & "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b Enemy.blend --python Tools\Blender\render_topdown_sprites.py -- "Assets\_Project\Resources\Sprites\Enemy"
     ```
5. **Unity:**
   - Switch to Unity and let it import. Everything under `Resources/Sprites/` imports as sprites automatically.
   - Then Kevin runs **MazeGame > 2D Look > Build Maze In Open Scene** once. The builder sees the frames and switches the enemy from the placeholder `enemy.png` to the animated frames.
   - To do it by hand instead: on the Enemy's **TopDownSprite**, set **Resources Folder** to `Sprites/Enemy` and clear **Static Sprite**.
6. **Commit** the 36 PNGs (with their `.meta` files) on your branch and open a pull request.

## Tweaks
| Want | Change in the script |
|---|---|
| Bigger or smaller in its frame | `PADDING` (smaller = fills more of the frame) |
| Stronger or softer walk bounce | `BOB`, `SWAY_DEG`, `STEP` |
| No shadow under it | `SHADOW = False` |
| Model faces +X / −X / +Y | `FACING_OFFSET_DEG = 90 / -90 / 180` |
| Bigger or smaller in the game | The Enemy's **TopDownSprite → World Size** in Unity, not the render |

## Prompt for your Claude
Paste this into Claude (Claude Code in the project folder is best) together with your `.blend` path:

> I'm making the enemy for our Unity top-down maze game. Our repo has `Tools/Blender/render_topdown_sprites.py`, which renders a Blender character into 36 top-down sprite frames (`Idle_Down_00`…`Walk_Side_07`, 256×256 transparent PNG, 35° camera, Side = facing right) for `Assets/_Project/Resources/Sprites/Enemy/`. Please read `docs/ENEMY_SPRITES.md` and that script, then check my model `<path to .blend>`: it should face −Y, be about 1.5–2.5 m tall, and contain only the enemy (or tell me which collection to use). If it has an armature, check for actions named with "Idle" and "Walk" that loop cleanly; otherwise check whether separate leg objects are named `Leg_L`/`Leg_R`. Fix what's needed in a copy of the .blend, run the script headless into the Unity folder, show me a preview of a few frames from each direction, and make sure the side view faces right.
