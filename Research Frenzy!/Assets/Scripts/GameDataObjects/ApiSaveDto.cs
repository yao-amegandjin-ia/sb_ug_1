using System.Collections.Generic;
using Newtonsoft.Json;

namespace GameDataObjects
{
    /// <summary>
    /// These classes define the current JSON structure of the API. They keep the JSON serialization separate from
    /// the data objects the game uses (the adapter pattern: SaveDataMapper converts between them).
    /// </summary>
    public class ApiSaveDto
    {
        /// <summary>The player's data.</summary>
        [JsonProperty("player")]
        public ApiPlayerDto Player { get; set; }

        /// <summary>Every researcher, hired or not.</summary>
        [JsonProperty("researchers")]
        public List<ApiResearcherDto> Researchers { get; set; }

        /// <summary>Clients coming back tomorrow.</summary>
        [JsonProperty("clients")]
        public List<ApiClientDto> Clients { get; set; }
    }

    /// <summary>The player part of the save, as JSON.</summary>
    public class ApiPlayerDto
    {
        /// <summary>Money now.</summary>
        [JsonProperty("current_money")]
        public int CurrentMoney { get; set; }

        /// <summary>All money earned.</summary>
        [JsonProperty("total_money_earned")]
        public int TotalMoneyEarned { get; set; }

        /// <summary>The day being played.</summary>
        [JsonProperty("current_day")]
        public int CurrentDay { get; set; }

        /// <summary>Methodology picked, by request id.</summary>
        [JsonProperty("study_results")]
        public Dictionary<int, int> StudyResults { get; set; }

        /// <summary>
        /// request ID -&gt; approach number (0 None, 1 Quantitative, 2 Qualitative, 3 Mixed)
        /// </summary>
        [JsonProperty("study_approaches")]
        public Dictionary<int, int> StudyApproaches { get; set; }

        /// <summary>Upgrade level, by upgrade id.</summary>
        [JsonProperty("owned_upgrades")]
        public Dictionary<string, int> OwnedUpgrades { get; set; }

        /// <summary>True once the mid-game quiz is done.</summary>
        [JsonProperty("mid_game_quiz_taken")]
        public bool MidGameQuizTaken { get; set; }

        /// <summary>Days that ended in a game over.</summary>
        [JsonProperty("game_over_count")]
        public int GameOverCount { get; set; }

        /// <summary>Saved while on the game over screen.</summary>
        [JsonProperty("game_over_pending")]
        public bool GameOverPending { get; set; }

        /// <summary>Requests handled correctly.</summary>
        [JsonProperty("requests_correct")]
        public int RequestsCorrect { get; set; }

        /// <summary>Requests handled wrongly.</summary>
        [JsonProperty("requests_incorrect")]
        public int RequestsIncorrect { get; set; }

        /// <summary>Quiz answers right.</summary>
        [JsonProperty("quiz_correct")]
        public int QuizCorrect { get; set; }

        /// <summary>Quiz answers wrong.</summary>
        [JsonProperty("quiz_incorrect")]
        public int QuizIncorrect { get; set; }
    }

    /// <summary>One researcher, as JSON.</summary>
    public class ApiResearcherDto
    {
        /// <summary>Unique id.</summary>
        [JsonProperty("researcher_id")]
        public int ResearcherId { get; set; }

        /// <summary>Display name.</summary>
        [JsonProperty("name")]
        public string Name { get; set; }

        /// <summary>Cubicle number, 0 when not hired.</summary>
        [JsonProperty("position")]
        public int Position { get; set; }

        /// <summary>XP points.</summary>
        [JsonProperty("experience")]
        public int Experience { get; set; }

        /// <summary>Speed level.</summary>
        [JsonProperty("speed")]
        public int Speed { get; set; }

        /// <summary>Quality level.</summary>
        [JsonProperty("quality")]
        public int Quality { get; set; }

        /// <summary>Methodology ids they know.</summary>
        [JsonProperty("methodologies")]
        public List<int> Methodologies { get; set; }

        /// <summary>Look as part indexes: body, hair, shirt, pants, body type.</summary>
        [JsonProperty("skin")]
        public List<int> Skin { get; set; }

        /// <summary>
        /// true for researchers from the Starting Researchers list. Missing in older saves (reads as false)
        /// </summary>
        [JsonProperty("is_starter")]
        public bool IsStarter { get; set; }
    }

    /// <summary>One returning client, as JSON.</summary>
    public class ApiClientDto
    {
        /// <summary>Unique id.</summary>
        [JsonProperty("client_id")]
        public int ClientId { get; set; }

        /// <summary>The request they bring.</summary>
        [JsonProperty("request_id")]
        public int RequestId { get; set; }

        /// <summary>Look as part indexes: body, hair, shirt, pants, body type.</summary>
        [JsonProperty("skin")]
        public List<int> Skin { get; set; }
    }

    /// <summary>A play session as the API returns it.</summary>
    public class ApiSessionDto
    {
        /// <summary>Session id from the server.</summary>
        [JsonProperty("session_id")]
        public string SessionId { get; set; }

        /// <summary>The player's id.</summary>
        [JsonProperty("player_uuid")]
        public string PlayerUuid { get; set; }

        /// <summary>When the session was last saved.</summary>
        [JsonProperty("last_played")]
        public System.DateTime? LastPlayed { get; set; }

        /// <summary>The playthrough seed.</summary>
        [JsonProperty("seed")]
        public int Seed { get; set; }
    }
}
