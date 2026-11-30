# 2D look on the 3D game

The game **looks 2D** (flat, top-down, sprites) but **plays on the existing 3D code**: CharacterController player, NavMesh enemy, 3D trigger keys and exit, GameEvents, LevelData, HUD. Nobody's gameplay script was changed.

| Piece | File | What it does |
|---|---|---|
| Maze text | `Scripts/TopDown/MazeLayout.cs` | Holds the maze as text, editable in the Inspector |
| Builder | `Editor/MazeBuilder.cs` | Menu **MazeGame > 2D Look > Build Maze In Open Scene** |
| Sprites | `Scripts/TopDown/TopDownSprite.cs` | Flat sprite on a 3D object, with 4-way idle/walk animation |
| Camera | `Scripts/TopDown/TopDownCamera.cs` | Orthographic camera looking straight down that follows the player and stays inside the maze |
| Puddle frames | `Resources/Sprites/Puddle/` | 36 frames (Idle/Walk × Down/Up/Side), rendered in Blender |

## Build the level (Kevin, about 2 minutes)
1. Open `Assets/Level1.unity`.
2. Menu **MazeGame > 2D Look > Build Maze In Open Scene**. It does the following:
   - Adds a `Maze` object with the default 17 × 13 maze (3 keys, enemy and patrol route, exit door).
   - Builds flat unlit floor and walls (in `Maze/Generated`) and hides the old greybox `Floor`.
   - Moves the Player, keys, ExitDoor and ExitZone onto their cells.
   - Creates the enemy, with patrol points, and turns on `enemyEnabled` in `Level1Data`.
   - Adds sprites: Puddle for the player, Esther's key and enemy art for the rest.
   - Switches the Main Camera to `TopDownCamera` (orthographic). Cinemachine is disabled, not deleted.
   - Bakes the NavMesh.
3. Press **Play**: WASD or arrows to move, Shift to sprint. Collect 3 keys, the door opens, walk into the exit.
4. **Save the scene** (Ctrl+S). Everything the builder did can be undone with Ctrl+Z.

## Change the maze
Select `Maze` and edit the **Layout** text, then run the menu again. It rebuilds cleanly every time.

```
#  wall        .  floor        (space) nothing
P  player      K  key          N  enemy start
E  exit door (in the outer wall)   X  exit zone (cell behind E)
1-9  enemy patrol points, in order
```
Keep `keysRequired` in `Level1Data` equal to the number of `K` cells; the builder warns if they differ. Colours, cell size and wall height are also on the `Maze` object. Walls must stay at least 2 high so they block the enemy's line of sight.

## Swap art
- **Player:** `TopDownSprite` on Player reads `Resources/Sprites/Puddle`. To re-render, run `blender -b Puddle_Goose.blend --python render_sprites.py -- <that folder>`.
- **Enemy:** follow [ENEMY_SPRITES.md](ENEMY_SPRITES.md). `Tools/Blender/render_topdown_sprites.py` renders any model into `Resources/Sprites/Enemy`, and the builder switches the enemy to those frames automatically. Until they exist, it uses Esther's `enemy.png`.
- **Keys / other art:** set **Static Sprite** on their `TopDownSprite`, or name animated frames `Idle_Down_00`, `Walk_Side_03`, … in a Resources folder and set **Resources Folder**.
- **Size and layering:** `World Size` sets the sprite height in metres. `Draw Height` keeps sprites above the walls.

## Notes for the team
- **Nicole:** `PlayerController` already supports the straight-down camera (it uses `camera.up`), so it needs no change. The enemy's FOV check uses `transform.forward`, which the NavMeshAgent still turns, so it works the same.
- **Esther:** the HUD is a screen-space canvas, so it's unaffected. The mobile joystick drives the same Move action.
- **Grace and Shi Chee:** materials are in `Art/Materials/Maze/`. Flat unlit colours give the 2D look.
