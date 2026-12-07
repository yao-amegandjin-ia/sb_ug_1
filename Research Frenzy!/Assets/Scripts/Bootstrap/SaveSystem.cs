using System;
using System.Collections.Generic;
using GameDataObjects;
using Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Bootstrap
{
    /// <summary>
    /// Implement this base class to create the new adapter for the cyclone commons api!
    /// </summary>
    public abstract class BaseSaveSystem : ISaveSystem
    {
        public readonly string apiBaseUrl;
        public BaseSaveSystem(string apiBaseUrl)
        {
            this.apiBaseUrl = apiBaseUrl;
        }

        /// <summary>Where the saves go, for the Console and the data log. The API address unless a save system says otherwise.</summary>
        public virtual string Describe() => apiBaseUrl;

        public abstract Awaitable EndGame(PlayerData finalPlayerState);
        public abstract Awaitable<SaveData> LoadGame();
        public abstract Awaitable SaveGame(SaveData saveData);
        public abstract Awaitable SaveQuizData(QuizType quizType, Dictionary<int, int> responses);

        public virtual async Awaitable DeleteSave()
        {
            Debug.Log($"{GetType().Name}: deleting a save isn't supported here. The next save will replace it.");
            await Awaitable.NextFrameAsync();
        }
    }

    /// <summary>
    /// This is the concrete adapter implementation for the SaveSystem. Implement a seperate concrete class and inject the new dependency to switch this out. 
    /// </summary>
    public class SaveSystem : BaseSaveSystem
    {
        private string _playerId;
        private string _sessionId;

        private int _seed;
        private DateTime _lastPlayed;

        /// <param name="playerId">Null if there's no player id yet: the API makes one.</param>
        /// <param name="seed">Seed for a new session.</param>
        public SaveSystem(string apiBaseUrl, string playerId, int seed) : base(apiBaseUrl)
        {
            _playerId = playerId;
            _seed = seed;
        }

        public SaveSystem(string apiBaseUrl) : base(apiBaseUrl)
        {
        }

        // Calls the create-or-resume endpoint on every load. Load is only called on game start up.
        public override async Awaitable<SaveData> LoadGame()
        {
            await CheckServerHealth();

            // An empty create-or-resume body makes the API create a seed and player id.
            string responseString = await CreateOrResume(_playerId, _seed);
            JObject response = JObject.Parse(responseString);

            _sessionId = response["session_id"].Value<string>();
            _playerId = response["player_uuid"].Value<string>();
            _lastPlayed = response["last_played"]?.Value<DateTime>() ?? DateTime.Now;
            _seed = response["seed"].Value<int>();

            string endpointURL = apiBaseUrl + $"/sessions/{_sessionId}/save";

            using (UnityWebRequest webRequest = UnityWebRequest.Get(endpointURL))
            {
                await webRequest.SendWebRequest();

                // No save yet = day one
                if (webRequest.responseCode == 404)
                {
                    return new SaveData
                    {
                        Seed = _seed,
                        Player = new PlayerData { CurrentDay = 1, CurrentMoney = 0, TotalMoneyEarned = 0 },
                    };
                }
                ThrowIfFailed(webRequest);

                ApiSaveDto apiSave = JsonConvert.DeserializeObject<ApiSaveDto>(webRequest.downloadHandler.text);
                if (apiSave == null) throw new Exception("The API returned an empty save response.");

                return SaveDataMapper.FromApiDto(apiSave, _seed);
            }
        }

        public override async Awaitable SaveGame(SaveData saveData)
        {
            if (saveData == null) throw new ArgumentNullException(nameof(saveData));
            RequireSession();

            await CheckServerHealth();
            string endpointURL = apiBaseUrl + $"/sessions/{_sessionId}/save";
            string body = JsonConvert.SerializeObject(SaveDataMapper.ToApiDto(saveData));
            await PutJson(endpointURL, body);
        }

        private async Awaitable<string> CreateOrResume(string playerId, int seed)
        {
            string endpointURL = apiBaseUrl + "/sessions";
            string body = playerId == null
                ? "{}"
                : JsonConvert.SerializeObject(new { player_uuid = playerId, seed = seed });

            using (UnityWebRequest webRequest = UnityWebRequest.Post(endpointURL, body, "application/json"))
            {
                await webRequest.SendWebRequest();
                ThrowIfFailed(webRequest);
                return webRequest.downloadHandler.text;
            }
        }

        // Throws if the server isn't healthy (or can't be reached).
        private async Awaitable CheckServerHealth()
        {
            using (UnityWebRequest webRequest = UnityWebRequest.Get(apiBaseUrl + "/health"))
            {
                await webRequest.SendWebRequest();
                ThrowIfFailed(webRequest);
            }
        }

        // Pass a null PlayerData if not sending back a final player state
        public override async Awaitable EndGame(PlayerData finalPlayerState)
        {
            RequireSession();
            await CheckServerHealth();
            string endpointURL = apiBaseUrl + $"/sessions/{_sessionId}/end";
            string body = finalPlayerState == null
                ? JsonConvert.SerializeObject(new { player = "{}" })
                : JsonConvert.SerializeObject(new { player = SaveDataMapper.ToApiPlayer(finalPlayerState) });

            using (UnityWebRequest webRequest = UnityWebRequest.Post(endpointURL, body, "application/json"))
            {
                await webRequest.SendWebRequest();
                ThrowIfFailed(webRequest);
            }
        }

        public override async Awaitable SaveQuizData(QuizType quizType, Dictionary<int, int> responses)
        {
            RequireSession();
            await CheckServerHealth();
            string quiz = quizType == QuizType.MidGame ? "mid-game" : "post-game";
            string endpointURL = apiBaseUrl + $"/sessions/{_sessionId}/quizzes/{quiz}";
            string body = JsonConvert.SerializeObject(new { responses });
            await PutJson(endpointURL, body);
        }

        private void RequireSession()
        {
            if (string.IsNullOrEmpty(_sessionId))
                throw new InvalidOperationException("Call LoadGame() to create or resume a session before saving.");
        }

        private static async Awaitable PutJson(string endpointURL, string body)
        {
            using (UnityWebRequest webRequest = UnityWebRequest.Put(endpointURL, body))
            {
                webRequest.SetRequestHeader("Content-Type", "application/json");
                await webRequest.SendWebRequest();
                ThrowIfFailed(webRequest);
            }
        }

        private static void ThrowIfFailed(UnityWebRequest webRequest)
        {
            if (webRequest.result != UnityWebRequest.Result.Success)
                throw new Exception($"{webRequest.responseCode}: {webRequest.error}\n{webRequest.downloadHandler?.text}");
        }
    }
}
