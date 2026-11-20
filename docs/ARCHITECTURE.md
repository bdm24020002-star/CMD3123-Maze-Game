# Architecture

This document doubles as source material for the report's "Technical implementation" section.

## Design decision: event-based (observer pattern)

Gameplay scripts never reference the UI, audio or each other directly. They announce what happened through the static `GameEvents` class, and any script that cares subscribes.

| | Direct references | Events (our choice) |
| --- | --- | --- |
| Example | `KeyItem` calls `hud.UpdateKeys()`, `audio.Play()`, `door.Check()` | `KeyItem` → `GameManager.CollectKey()` → `GameEvents.KeyCollected(...)` |
| Adding a new reaction | Edit the script that announces it | Add a listener; nothing else changes |
| Team workflow | People edit each other's scripts → merge conflicts | Each person owns their own scripts |
| Testing | Needs every referenced object in the scene | A script works alone in a test scene |
| Downside | Easy to follow in code | Harder to trace who listens; must unsubscribe in `OnDisable` |

## Script overview

```mermaid
classDiagram
    class GameEvents {
        <<static>>
        OnGameStateChanged
        OnKeyCollected
        OnAllKeysCollected
        OnDoorOpened
        OnPlayerCaught
        OnResourceChanged
        OnResourceDepleted
        OnTimeChanged
        OnLevelWon
    }
    class GameManager {
        +State
        +KeysCollected
        +CollectKey()
        +WinLevel()
        +LoseLevel()
        +TogglePause()
    }
    class LevelData {
        <<ScriptableObject>>
        keysRequired
        timeLimitSeconds
        resource settings
        enemy settings
    }
    GameManager --> LevelData : reads
    KeyItem --> GameManager : CollectKey()
    ExitZone --> GameManager : WinLevel()
    GameManager ..> GameEvents : announces
    EnemyAI ..> GameEvents : PlayerCaught
    ResourceMeter ..> GameEvents : ResourceChanged / Depleted
    ExitDoor ..> GameEvents : listens AllKeysCollected
    HUDController ..> GameEvents : listens
    ScreenController ..> GameEvents : listens
    AudioManager ..> GameEvents : listens
    EnemyAI --> LevelData : reads via GameManager
    ResourceMeter --> LevelData : reads via GameManager
```

## Game states

```mermaid
stateDiagram-v2
    [*] --> Playing : level loads
    Playing --> Paused : Esc / pause button
    Paused --> Playing : resume
    Playing --> Won : reach exit with all keys
    Playing --> Lost : caught / resource empty / time up
    Won --> [*] : next level or menu
    Lost --> [*] : restart or menu
```

`Time.timeScale` is 1 only while `Playing`, so the player, enemy and timers freeze in every other state.

## Enemy AI states

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Chase : sees player
    Chase --> Search : loses sight
    Search --> Chase : sees player again
    Search --> Patrol : search time runs out
```

Sight check: within range, inside the field of view, and a raycast to the player is not blocked by a wall.

## Event reference

| Event | Arguments | Raised by | Typical listeners |
| --- | --- | --- | --- |
| `OnGameStateChanged` | `GameState` | GameManager | ScreenController, AudioManager |
| `OnTimeChanged` | elapsed seconds | GameManager | HUDController |
| `OnKeyCollected` | collected, required | GameManager | HUDController, AudioManager |
| `OnAllKeysCollected` | – | GameManager | ExitDoor, HUDController |
| `OnDoorOpened` | – | ExitDoor | AudioManager |
| `OnPlayerCaught` | – | EnemyAI | GameManager |
| `OnResourceChanged` | 0–1 | ResourceMeter | HUDController, AudioManager |
| `OnResourceDepleted` | – | ResourceMeter | GameManager |
| `OnLevelWon` | – | GameManager | (free for VFX, analytics, etc.) |

## Other Unity choices to justify in the report

| Choice | Alternative | Why we chose it |
| --- | --- | --- |
| `CharacterController` | Rigidbody movement | Predictable, collision-aware movement without fighting physics; no need for forces in a maze |
| `NavMeshAgent` | Custom A* | Built-in, handles obstacles and agent radius; lets us spend time on behaviour instead of pathfinding |
| ScriptableObject `LevelData` | Hard-coded values | Balance each level in the Inspector without code changes |
| New Input System | `Input.GetKey` | One action drives keyboard, gamepad and the mobile on-screen stick |
| Per-scene `GameManager` | `DontDestroyOnLoad` singleton | Each level is self-contained; no stale state between levels |
| `PlayerPrefs` | JSON save file | Only best times and unlocked levels need saving |
