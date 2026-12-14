using System.Collections.Generic;
using System.Linq;
using Characters;
using Clients;
using GameDataObjects;
using Researchers;

namespace Bootstrap
{
    /// <summary>Converts between the game's SaveData and the snake_case DTOs that the REST API and the local save file use.</summary>
    public static class SaveDataMapper
    {
        /// <summary>
        /// Converts a save from its API form, with the playthrough seed.
        /// </summary>
        public static SaveData FromApiDto(ApiSaveDto api, int seed) => new SaveData
        {
            Seed = seed,
            IsFromSave = true,
            Player = api.Player == null ? null : new PlayerData
            {
                CurrentMoney = api.Player.CurrentMoney,
                TotalMoneyEarned = api.Player.TotalMoneyEarned,
                CurrentDay = api.Player.CurrentDay,
                Studies = JoinStudies(api.Player.StudyResults, api.Player.StudyApproaches),
                OwnedUpgrades = api.Player.OwnedUpgrades ?? new Dictionary<string, int>(),
                MidGameQuizTaken = api.Player.MidGameQuizTaken,
                GameOverCount = api.Player.GameOverCount,
                GameOverPending = api.Player.GameOverPending,
                RequestsCorrect = api.Player.RequestsCorrect,
                RequestsIncorrect = api.Player.RequestsIncorrect,
                QuizCorrect = api.Player.QuizCorrect,
                QuizIncorrect = api.Player.QuizIncorrect
            },

            Researchers = api.Researchers?.Select(r =>
            {
                var researcher = new ResearcherData();
                researcher.Init(
                    r.ResearcherId,
                    r.Name,
                    NpcLook.FromList(r.Skin),   // FromList treats a missing skin as all zeros
                    r.Experience,
                    r.Speed,
                    r.Quality,
                    r.Methodologies,
                    r.Position,
                    r.IsStarter
                );
                return researcher;
            }).ToList() ?? new List<ResearcherData>(),

            Clients = api.Clients?.Select(c =>
            {
                var client = new ClientData();
                client.Init(c.ClientId, c.RequestId, NpcLook.FromList(c.Skin));   // default patience
                return client;
            }).ToList() ?? new List<ClientData>()
        };

        /// <summary>Converts a whole save to its API form.</summary>
        public static ApiSaveDto ToApiDto(SaveData save) => new ApiSaveDto
        {
            Player = save.Player == null ? null : ToApiPlayer(save.Player),
            Researchers = save.Researchers?.Select(r => new ApiResearcherDto
            {
                ResearcherId = r.Id,
                Name = r.Name,
                Position = r.Position,
                Experience = r.Experience,
                Speed = r.Speed,
                Quality = r.Quality,
                Methodologies = r.KnownMethodologyIds?.ToList() ?? new List<int>(),
                Skin = r.Appearance.ToList(),
                IsStarter = r.IsStarter
            }).ToList(),

            Clients = save.Clients?.Select(c => new ApiClientDto
            {
                ClientId = c.Id,
                RequestId = c.RequestId,
                Skin = c.Appearance.ToList()
            }).ToList()
        };

        /// <summary>Converts the player's data to its API form.</summary>
        public static ApiPlayerDto ToApiPlayer(PlayerData player) => new ApiPlayerDto
        {
            CurrentMoney = player.CurrentMoney,
            TotalMoneyEarned = player.TotalMoneyEarned,
            CurrentDay = player.CurrentDay,
            StudyResults = player.Studies.ToDictionary(s => s.Key, s => s.Value.MethodId),
            StudyApproaches = player.Studies.ToDictionary(s => s.Key, s => (int)s.Value.Approach),
            OwnedUpgrades = player.OwnedUpgrades,
            MidGameQuizTaken = player.MidGameQuizTaken,
            GameOverCount = player.GameOverCount,
            GameOverPending = player.GameOverPending,
            RequestsCorrect = player.RequestsCorrect,
            RequestsIncorrect = player.RequestsIncorrect,
            QuizCorrect = player.QuizCorrect,
            QuizIncorrect = player.QuizIncorrect
        };

        // the save's two lists (request -> methodology, request -> approach number) back into one StudyRecord each.
        // Saves made before approaches were recorded have no approach list: those answers get approach None
        private static Dictionary<int, StudyRecord> JoinStudies(Dictionary<int, int> methods, Dictionary<int, int> approaches)
        {
            Dictionary<int, StudyRecord> studies = new Dictionary<int, StudyRecord>();
            if (methods == null) return studies;
            foreach (KeyValuePair<int, int> study in methods)
            {
                int approach = 0;
                if (approaches != null) approaches.TryGetValue(study.Key, out approach);
                studies[study.Key] = new StudyRecord(study.Value, (ResearchApproach)approach);
            }
            return studies;
        }
    }
}
