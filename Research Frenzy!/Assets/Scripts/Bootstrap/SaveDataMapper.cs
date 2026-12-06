using System.Collections.Generic;
using System.Linq;
using Characters;
using Clients;
using GameDataObjects;
using Researchers;

namespace Bootstrap
{
    public static class SaveDataMapper
    {
        // Converts between the game's SaveData and the API's DTOs
        public static SaveData FromApiDto(ApiSaveDto api, int seed) => new SaveData
        {
            Seed = seed,
            IsFromSave = true,
            Player = api.Player == null ? null : new PlayerData
            {
                CurrentMoney = api.Player.CurrentMoney,
                TotalMoneyEarned = api.Player.TotalMoneyEarned,
                CurrentDay = api.Player.CurrentDay,
                StudyResults = api.Player.StudyResults ?? new Dictionary<int, int>(),
                // saves made before approaches were recorded don't have this, so start empty
                StudyApproaches = api.Player.StudyApproaches ?? new Dictionary<int, int>(),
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
                    r.Position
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
                Skin = r.Appearance.ToList()
            }).ToList(),

            Clients = save.Clients?.Select(c => new ApiClientDto
            {
                ClientId = c.Id,
                RequestId = c.RequestId,
                Skin = c.Appearance.ToList()
            }).ToList()
        };

        public static ApiPlayerDto ToApiPlayer(PlayerData player) => new ApiPlayerDto
        {
            CurrentMoney = player.CurrentMoney,
            TotalMoneyEarned = player.TotalMoneyEarned,
            CurrentDay = player.CurrentDay,
            StudyResults = player.StudyResults,
            StudyApproaches = player.StudyApproaches,
            OwnedUpgrades = player.OwnedUpgrades,
            MidGameQuizTaken = player.MidGameQuizTaken,
            GameOverCount = player.GameOverCount,
            GameOverPending = player.GameOverPending,
            RequestsCorrect = player.RequestsCorrect,
            RequestsIncorrect = player.RequestsIncorrect,
            QuizCorrect = player.QuizCorrect,
            QuizIncorrect = player.QuizIncorrect
        };
    }
}
