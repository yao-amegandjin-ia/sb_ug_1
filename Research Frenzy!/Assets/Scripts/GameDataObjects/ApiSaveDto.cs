using System.Collections.Generic;
using Newtonsoft.Json;

namespace GameDataObjects
{
    // These classes define the current JSON structure of the API. They keep the JSON serialization separate from
    // the data objects the game uses (the adapter pattern: SaveDataMapper converts between them).
    public class ApiSaveDto
    {
        [JsonProperty("player")]
        public ApiPlayerDto Player { get; set; }

        [JsonProperty("researchers")]
        public List<ApiResearcherDto> Researchers { get; set; }

        [JsonProperty("clients")]
        public List<ApiClientDto> Clients { get; set; }
    }

    public class ApiPlayerDto
    {
        [JsonProperty("current_money")]
        public int CurrentMoney { get; set; }

        [JsonProperty("total_money_earned")]
        public int TotalMoneyEarned { get; set; }

        [JsonProperty("current_day")]
        public int CurrentDay { get; set; }

        [JsonProperty("study_results")]
        public Dictionary<int, int> StudyResults { get; set; }

        // request ID -> approach number (0 None, 1 Quantitative, 2 Qualitative, 3 Mixed)
        [JsonProperty("study_approaches")]
        public Dictionary<int, int> StudyApproaches { get; set; }

        [JsonProperty("owned_upgrades")]
        public Dictionary<string, int> OwnedUpgrades { get; set; }

        [JsonProperty("mid_game_quiz_taken")]
        public bool MidGameQuizTaken { get; set; }

        [JsonProperty("game_over_count")]
        public int GameOverCount { get; set; }

        [JsonProperty("game_over_pending")]
        public bool GameOverPending { get; set; }

        [JsonProperty("requests_correct")]
        public int RequestsCorrect { get; set; }

        [JsonProperty("requests_incorrect")]
        public int RequestsIncorrect { get; set; }

        [JsonProperty("quiz_correct")]
        public int QuizCorrect { get; set; }

        [JsonProperty("quiz_incorrect")]
        public int QuizIncorrect { get; set; }
    }

    public class ApiResearcherDto
    {
        [JsonProperty("researcher_id")]
        public int ResearcherId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("position")]
        public int Position { get; set; }

        [JsonProperty("experience")]
        public int Experience { get; set; }

        [JsonProperty("speed")]
        public int Speed { get; set; }

        [JsonProperty("quality")]
        public int Quality { get; set; }

        [JsonProperty("methodologies")]
        public List<int> Methodologies { get; set; }

        [JsonProperty("skin")]
        public List<int> Skin { get; set; }

        // true for researchers from the Starting Researchers list. Missing in older saves (reads as false)
        [JsonProperty("is_starter")]
        public bool IsStarter { get; set; }
    }

    public class ApiClientDto
    {
        [JsonProperty("client_id")]
        public int ClientId { get; set; }

        [JsonProperty("request_id")]
        public int RequestId { get; set; }

        [JsonProperty("skin")]
        public List<int> Skin { get; set; }
    }

    public class ApiSessionDto
    {
        [JsonProperty("session_id")]
        public string SessionId { get; set; }

        [JsonProperty("player_uuid")]
        public string PlayerUuid { get; set; }

        [JsonProperty("last_played")]
        public System.DateTime? LastPlayed { get; set; }

        [JsonProperty("seed")]
        public int Seed { get; set; }
    }
}
