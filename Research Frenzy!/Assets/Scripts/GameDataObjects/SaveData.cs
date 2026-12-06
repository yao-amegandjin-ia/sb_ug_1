using System.Collections.Generic;
using Clients;
using Researchers;

namespace GameDataObjects
{
    public class SaveData
    {
        public int Seed { get; set; }

        public bool IsFromSave { get; set; }

        public PlayerData Player { get; set; } = new();

        public List<ResearcherData> Researchers { get; set; } = new();

        public List<ClientData> Clients { get; set; } = new();
    }
}