# Puddle's Way Home

**A cozy top-down maze adventure made in Unity by Five Keys Studio.**

Puddle the goose has wandered far from home. Explore each maze, collect the 3 hidden keys to unlock the gate, and get Puddle home before the enemy catches up!

## 🎬 Gameplay demo

[▶️ Watch the demo video](https://github.com/bdm24020002-star/CMD3123-Maze-Game/releases/latest) (YouTube link coming soon)

## ⬇️ Download and play (Windows)

1. Go to the [latest release](https://github.com/bdm24020002-star/CMD3123-Maze-Game/releases/latest).
2. Download **PuddlesWayHome_Windows.zip** and unzip it.
3. Double-click **PuddlesWayHome.exe**. If Windows SmartScreen appears, click **More info > Run anyway**.

## 🎮 How to play

| Action | Keys |
| --- | --- |
| Move | **W A S D** or **Arrow keys** |
| Pause | **Esc** |
| Skip splash video | Any key |

- Collect all **3 keys** in each level to open the exit gate.
- Avoid the enemy. If it catches you, you lose and can restart.
- Finish a level to unlock the next one in **Levels** on the main menu.
- Your time, keys and best time are saved for each level.

## 🗺️ Levels

| Level | Season |
| --- | --- |
| Level 1 | Summer 🌿 |
| Level 2 | Autumn 🍂 |
| Level 3 | Winter ❄️ |

## 👥 Five Keys Studio

| Member | Role |
| --- | --- |
| Kevin | Lead, level design and integration |
| Nicole | Gameplay and enemy AI |
| Esther | UI, art and platform |
| Grace | Art and levels |
| Shi Chee | Audio and media |

Made with Unity 6 (URP) and C# for **CMD3123 Fundamentals of Game Development** (2026).

---

# Developer guide

How the team set up and works on the Unity project.

**Team:** Kevin (lead / integrator), Nicole (gameplay), Esther (systems / UI / platform), Grace (3D art), Shi Chee (audio / media)
**Due:** Wed 2 Dec 2026 · **Feature freeze:** Sat 28 Nov 2026

## 1. One-time setup (Kevin only)

1. In Unity Hub, create a new project with the **Universal 3D (URP)** template, named `MazeGame`, using the team's agreed Unity version. **Recommended: Unity 6000.3.26f1** (the scripts were compile-tested on it with Input System 1.20.0 and AI Navigation 2.0.15).
2. Copy everything from this foundation folder into the new project folder (`.gitignore`, `.gitattributes`, `README.md`, `docs/`, and the `Assets/_Project/` folder). Let Unity reimport.
3. Install packages via **Window > Package Manager > Unity Registry**:
   - Input System (say **Yes** when Unity asks to enable the new input backend and restart)
   - Cinemachine
   - AI Navigation
   - ProBuilder
4. Check **Project Settings > Editor > Asset Serialization = Force Text**.
5. Run **MazeGame > Create Folder Structure** from the top menu.
6. When Unity asks to import **TMP Essentials** (first time you add a TextMeshPro text), click Import.
7. Build the greybox test scene (section 4), press Play, and check it works.
8. Push to GitHub:
   ```bash
   git lfs install
   git init
   git add .
   git commit -m "Project foundation: core scripts, repo setup, greybox scene"
   git branch -M main
   git remote add origin <repo-url>
   git push -u origin main
   ```
9. On GitHub: **Settings > Collaborators** and invite Nicole, Esther, Grace and Shi Chee.

## 2. Getting started (everyone)

1. Install the **same Unity version** as the team, and [Git LFS](https://git-lfs.com).
2. Install [GitHub Desktop](https://desktop.github.com) (easiest) and clone the repo.
3. Open the project from Unity Hub (**Add > Add project from disk**). The first open takes a few minutes.
4. Create your own branch: `nicole/enemy-ai`, `esther/ui`, `grace/assets`, `shichee/audio`.
5. Work in **your own files and your own test scene** (`Assets/_Project/Scenes/Test/Test_YourName.unity`).
6. Open a **pull request every 1–2 days**. Kevin reviews and merges into `main`.
7. Pull `main` often so you build on the latest working version.

**Never edit `Level1`, `Level2` or `Level3` directly.** Make a prefab; Kevin places it in the level.

### 中文快速入门

1. 安装**与团队相同的 Unity 版本**和 [Git LFS](https://git-lfs.com)。
2. 安装 [GitHub Desktop](https://desktop.github.com)（最简单），然后克隆仓库。
3. 在 Unity Hub 中打开项目（**Add > Add project from disk**），第一次打开需要几分钟。
4. 创建自己的分支：`nicole/enemy-ai`、`esther/ui`、`grace/assets`、`shichee/audio`。
5. 只在**自己的文件和自己的测试场景**里工作（`Assets/_Project/Scenes/Test/Test_你的名字.unity`）。
6. **每 1–2 天提交一次 pull request**，由 Kevin 审查并合并到 `main`。
7. 经常 pull `main`，确保在最新的可运行版本上工作。

**不要直接修改 `Level1`、`Level2`、`Level3`。** 请做成预制体，由 Kevin 放进关卡。

## 3. Folder layout

```
Assets/
  _Project/
    Scripts/
      Core/        GameState, GameEvents, GameManager
      Data/        LevelData (ScriptableObject)
      Player/      PlayerController, ResourceMeter
      Enemy/       EnemyAI
      Level/       KeyItem, ExitDoor, ExitZone, ResourcePickup
      UI/          HUDController, ScreenController, MainMenuController
      Audio/       AudioManager
      Platform/    PlatformSettings
    Editor/        ProjectSetup (menu: MazeGame > Create Folder Structure)
    Scenes/        MainMenu, Level1-3, Test/ (one test scene per person)
    Prefabs/  Art/  Animation/  Audio/  UI/  ScriptableObjects/Levels/
  FYP/             Our FYP assets (Grace)
```

## 4. Greybox test scene (Kevin, by 21 Nov)

Create `Assets/_Project/Scenes/Level1.unity`:

1. **Maze:** ProBuilder > New Shape > Plane for the floor, Cubes for walls (keep walls on a 2 m or 4 m grid).
2. **NavMesh:** add a **NavMeshSurface** component to an empty `Navigation` object and click **Bake**.
3. **Player:** Capsule tagged `Player`. Remove its Capsule Collider, add a **CharacterController** and **PlayerController**. Add **ResourceMeter** if the level uses the twist resource.
4. **Camera:** Main Camera with a **Cinemachine Brain**; add a **Cinemachine Camera** that follows the player from a high angle (Follow target = player).
5. **Level data:** Create > MazeGame > Level Data in `ScriptableObjects/Levels/`, name it `Level1Data` (e.g. keysRequired = 3, enemyEnabled = false).
6. **GameManager:** empty object with **GameManager**; assign `Level1Data`.
7. **Keys:** 3 small cubes with a trigger collider and **KeyItem**. Make one a prefab first.
8. **Exit:** a wall cube with **ExitDoor**, and behind it an empty object with a trigger Box Collider and **ExitZone**.
9. **UI:** a Canvas (Scale With Screen Size, 1920×1080) with TMP texts for keys, timer and message, plus a Slider. Add **HUDController** and assign them. Add Pause/Win/Lose panels with buttons and **ScreenController**.
10. **Audio / platform:** an `Audio` object with **AudioManager**, and a `Platform` object with **PlatformSettings**.
11. Add `MainMenu`, `Level1`, `Level2`, `Level3` to **File > Build Profiles** (Unity 6) or **Build Settings** (2022).

Done when: you can walk around, collect 3 keys, the door opens, and reaching the exit shows the Win panel.

## 5. How the scripts talk to each other

Scripts communicate through **GameEvents** (observer pattern) instead of referencing each other. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the diagram and the full event list.

| When this happens | Who announces it | Who reacts |
| --- | --- | --- |
| Key collected | KeyItem → GameManager | HUD (counter), AudioManager (chime), ExitDoor (opens when all collected) |
| Player caught | EnemyAI | GameManager (lose), AudioManager, ScreenController (lose panel) |
| Resource changes / runs out | ResourceMeter | HUD (bar), AudioManager (warning), GameManager (lose) |
| State changes | GameManager | ScreenController (panels), AudioManager (music), Player/Enemy (freeze) |

**Rule:** subscribe in `OnEnable`, unsubscribe in `OnDisable`.

## 6. Who owns what

| Area | Owner | Main files |
| --- | --- | --- |
| Level design, integration, balancing | Kevin | Level scenes, `LevelData` assets |
| Player, camera, enemy AI, twist | Nicole | `PlayerController`, `EnemyAI`, `ResourceMeter` |
| Game flow, keys/door, UI, platforms | Esther | `GameManager`, `KeyItem`, `ExitDoor`, `HUDController`, `ScreenController`, `PlatformSettings` |
| FYP assets, lighting, VFX | Grace | `Assets/FYP/`, `Art/`, materials, lighting |
| Audio, mixer, video | Shi Chee | `AudioManager`, `Audio/` |

If you need to change someone else's script, tell them first in the group chat.
