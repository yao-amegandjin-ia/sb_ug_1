using System.Collections.Generic;
using Newtonsoft.Json;

namespace DataLogging
{
    /// <summary>
    /// One line in the data log.
    /// Every event has the same outer fields (the "envelope", below), so every line can be read the same way,
    /// and a "data" object with the fields for that kind of event (see the Data Logging Guide for each type).
    /// </summary>
    /// <remarks>
    /// When this moves to a database, the envelope fields become the table's columns and "data" goes in a JSON column:
    ///     events(event_id PRIMARY KEY, session_id, player_id, seq, ts_utc, t, category, type, day, day_time_left,
    ///            build_version, schema_version, data JSON)
    /// </remarks>
    public class LogEvent
    {
        /// <summary>Bump this when an event's fields change meaning, so old and new logs can be told apart.</summary>
        public const int SchemaVersion = 1;

        // ----- who and when -----

        /// <summary>Unique id for this line (a GUID).</summary>
        [JsonProperty("event_id")] public string EventId;
        /// <summary>The play session. One session is one log file.</summary>
        [JsonProperty("session_id")] public string SessionId;
        /// <summary>Anonymous player id, kept on this device between sessions.</summary>
        [JsonProperty("player_id")] public string PlayerId;
        /// <summary>1, 2, 3... within the session. Sort by this.</summary>
        [JsonProperty("seq")] public int Seq;
        /// <summary>Real clock time, UTC, ISO 8601 with milliseconds.</summary>
        [JsonProperty("ts_utc")] public string TsUtc;
        /// <summary>Seconds since the session started (for durations).</summary>
        [JsonProperty("t")] public double T;

        // ----- what -----

        /// <summary>session, day, process, learning, quiz, firm, game or settings.</summary>
        [JsonProperty("category")] public string Category;
        /// <summary>The event type, e.g. client_enter, question_answered, quiz_end.</summary>
        [JsonProperty("type")] public string Type;

        // ----- where in the game -----

        /// <summary>Game day (0 before the lab has loaded).</summary>
        [JsonProperty("day")] public int Day;
        /// <summary>Seconds left on the day timer.</summary>
        [JsonProperty("day_time_left")] public float DayTimeLeft;

        /// <summary>Application.version (Player Settings, Version).</summary>
        [JsonProperty("build_version")] public string BuildVersion;
        /// <summary>The SchemaVersion this line was written with.</summary>
        [JsonProperty("schema_version")] public int Schema = SchemaVersion;

        // ----- the event's own fields -----

        /// <summary>The fields for this type of event.</summary>
        [JsonProperty("data")] public Dictionary<string, object> Data;

        /// <summary>The event as one JSON line.</summary>
        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.None);
        }
    }
}
