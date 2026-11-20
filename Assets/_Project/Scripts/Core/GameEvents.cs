using System;

namespace MazeGame.Core
{
    /// <summary>
    /// The shared "message board" of the game (observer pattern).
    ///
    /// Scripts ANNOUNCE something by calling a method here, e.g. GameEvents.KeyCollected(2, 3).
    /// Scripts LISTEN by subscribing in OnEnable and unsubscribing in OnDisable:
    ///
    ///     void OnEnable()  { GameEvents.OnKeyCollected += HandleKey; }
    ///     void OnDisable() { GameEvents.OnKeyCollected -= HandleKey; }
    ///
    /// Why: the HUD, audio, door and GameManager all react to a key pickup without
    /// referencing each other. Each teammate can build their part independently.
    ///
    /// ALWAYS unsubscribe in OnDisable. These events are static, so a destroyed object
    /// that forgot to unsubscribe will cause errors after a scene reload.
    /// </summary>
    public static class GameEvents
    {
        // ---- Game flow ----
        public static event Action<GameState> OnGameStateChanged;
        public static event Action OnLevelWon;

        /// <summary>Seconds since the level started (stops while paused).</summary>
        public static event Action<float> OnTimeChanged;

        // ---- Keys / exit ----
        /// <summary>(collected, required)</summary>
        public static event Action<int, int> OnKeyCollected;
        public static event Action OnAllKeysCollected;
        public static event Action OnDoorOpened;

        // ---- Player ----
        public static event Action OnPlayerCaught;

        // ---- Resource (light / oxygen / time, depending on our twist) ----
        /// <summary>Remaining resource from 0 (empty) to 1 (full).</summary>
        public static event Action<float> OnResourceChanged;
        public static event Action OnResourceDepleted;

        // ---- Announce methods ----
        public static void GameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void LevelWon() => OnLevelWon?.Invoke();
        public static void TimeChanged(float seconds) => OnTimeChanged?.Invoke(seconds);

        public static void KeyCollected(int collected, int required) => OnKeyCollected?.Invoke(collected, required);
        public static void AllKeysCollected() => OnAllKeysCollected?.Invoke();
        public static void DoorOpened() => OnDoorOpened?.Invoke();

        public static void PlayerCaught() => OnPlayerCaught?.Invoke();

        public static void ResourceChanged(float normalized) => OnResourceChanged?.Invoke(normalized);
        public static void ResourceDepleted() => OnResourceDepleted?.Invoke();
    }
}
