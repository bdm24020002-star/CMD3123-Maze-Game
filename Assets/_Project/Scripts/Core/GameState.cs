namespace MazeGame.Core
{
    /// <summary>
    /// Every state the game can be in. Only GameManager changes the state;
    /// everyone else listens to GameEvents.OnGameStateChanged.
    /// </summary>
    public enum GameState
    {
        Playing,
        Paused,
        Won,
        Lost
    }
}
