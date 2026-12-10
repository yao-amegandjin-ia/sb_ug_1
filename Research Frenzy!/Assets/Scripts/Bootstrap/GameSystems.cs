namespace Bootstrap
{
    /// <summary>
    /// Container for persistent game systems 
    /// </summary>
    public class GameSystems
    {
        /// <summary>The game's data: save state, config and today's clients.</summary>
        public DataManager DataManager { get; }
        /// <summary>Loads the UI and lab scenes.</summary>
        public SceneLoader SceneLoader { get; }

        /// <summary>Bundles the systems built by GameInitializer.</summary>
        public GameSystems(DataManager dataManager)
        {
            DataManager = dataManager;
            SceneLoader = new SceneLoader();
        }
    }
}
