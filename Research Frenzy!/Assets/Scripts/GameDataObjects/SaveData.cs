using System.Collections.Generic;
using Clients;
using Researchers;

namespace GameDataObjects
{
    /// <summary>Everything that is saved: seed, player, researchers and returning clients.</summary>
    public class SaveData
    {
        /// <summary>The playthrough seed.</summary>
        public int Seed { get; set; }

        /// <summary>True if this was loaded from a save, false for a new game. Not saved itself.</summary>
        public bool IsFromSave { get; set; }

        /// <summary>The player's progress.</summary>
        public PlayerData Player { get; set; } = new();

        /// <summary>Every researcher, hired or not.</summary>
        public List<ResearcherData> Researchers { get; set; } = new();

        /// <summary>Clients coming back tomorrow.</summary>
        public List<ClientData> Clients { get; set; } = new();
    }
}