using System.Collections.Generic;
using Config;

namespace GameDataObjects
{
    /// <summary>One row of the approaches CSV.</summary>
    public class ApproachEntry
    {
        /// <summary>Qualitative, quantitative or mixed methods.</summary>
        public ResearchApproach approach;
        /// <summary>
        /// "Quantitative"
        /// </summary>
        public string name;
        /// <summary>
        /// "QN"
        /// </summary>
        public string shortName;
        /// <summary>
        /// the match screen banner, "QUANTITATIVE RESEARCH: COUNT AND MEASURE"
        /// </summary>
        public string title;
        /// <summary>
        /// the codex text and the match screen description
        /// </summary>
        public string description;
    }

    /// <summary>The research approaches loaded from ResearchFrenzyApproaches.csv.</summary>
    public static class ApproachLibrary
    {
        /// <summary>The three approaches in the order the game shows them.</summary>
        public static readonly ResearchApproach[] Order =
            { ResearchApproach.Quantitative, ResearchApproach.Qualitative, ResearchApproach.Mixed };

        static Dictionary<ResearchApproach, ApproachEntry> entries;   // null until loaded

        /// <summary>QN, QL and MM, in that order.</summary>
        public static List<ApproachEntry> GetAll()
        {
            List<ApproachEntry> list = new List<ApproachEntry>();
            foreach (ResearchApproach a in Order) list.Add(Get(a));
            return list;
        }

        /// <summary>One approach. None gives the "pick an approach" text the match screen shows before a pick.</summary>
        public static ApproachEntry Get(ResearchApproach approach)
        {
            if (entries == null) Load(null);
            if (entries.TryGetValue(approach, out ApproachEntry e)) return e;
            return BuiltIn(approach);
        }

        /// <summary>"Quantitative (QN)". Used for the picked approach on the match screen.</summary>
        public static string Label(ResearchApproach approach)
        {
            ApproachEntry e = Get(approach);
            return string.IsNullOrEmpty(e.shortName) ? e.name : $"{e.name} ({e.shortName})";
        }

        /// <summary>
        /// (Re)reads the spreadsheet. Missing approaches or cells fall back to the built-in text.
        /// Problems go into the report if one is given, otherwise they're logged.
        /// </summary>
        public static void Load(ConfigReport report)
        {
            bool logHere = report == null;
            if (logHere) report = new ConfigReport();
            entries = new Dictionary<ResearchApproach, ApproachEntry>();
            foreach (ResearchApproach a in Order) entries[a] = BuiltIn(a);

            string text = ConfigFiles.Read(ApproachConfig.FileName, report);
            if (text != null)
                foreach (ApproachEntry fromFile in ApproachConfig.Parse(text, report))
                {
                    ApproachEntry e = entries[fromFile.approach];
                    // an empty cell keeps the built-in text, so a half-filled row still works
                    if (!string.IsNullOrEmpty(fromFile.name)) e.name = fromFile.name;
                    if (!string.IsNullOrEmpty(fromFile.shortName)) e.shortName = fromFile.shortName;
                    if (!string.IsNullOrEmpty(fromFile.title)) e.title = fromFile.title;
                    if (!string.IsNullOrEmpty(fromFile.description)) e.description = fromFile.description;
                }
            if (logHere) ConfigFiles.Log(report);
        }

        // fallback
        static ApproachEntry BuiltIn(ResearchApproach a)
        {
            switch (a)
            {
                case ResearchApproach.Quantitative:
                    return new ApproachEntry { approach = a, name = "Quantitative", shortName = "QN",
                        title = "QUANTITATIVE RESEARCH: COUNT AND MEASURE",
                        description = "Want to know how many or how much? Quantitative research collects numbers from many people, " +
                                      "like surveys, measurements and experiments, so results can be counted and compared." };
                case ResearchApproach.Qualitative:
                    return new ApproachEntry { approach = a, name = "Qualitative", shortName = "QL",
                        title = "QUALITATIVE RESEARCH: LEARN THE WHY",
                        description = "Want to know why? Qualitative research explores people's reasons, feelings, and experiences " +
                                      "through interviews and open-ended questions, in their own words." };
                case ResearchApproach.Mixed:
                    return new ApproachEntry { approach = a, name = "Mixed Methods", shortName = "MM",
                        title = "MIXED METHODS: NUMBERS AND REASONS",
                        description = "Need both? Mixed methods combine numbers with people's own explanations, " +
                                      "to measure what is happening and understand why." };
                default:
                    return new ApproachEntry { approach = ResearchApproach.None, name = "", shortName = "",
                        title = "PICK AN APPROACH",
                        description = "Is this a question about numbers, about reasons, or both? Choose an approach above." };
            }
        }
    }
}
