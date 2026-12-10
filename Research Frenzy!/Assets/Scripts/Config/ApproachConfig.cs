using System.Collections.Generic;
using GameDataObjects;

namespace Config
{
    /// <summary>
    /// Columns (any order, extra columns are ignored):
    ///   Approach     which approach the row is: Quantitative, Qualitative or Mixed (QN, QL and MM work too)
    ///   Short        the short code the codex badge shows, e.g. QN
    ///   Title        the purple banner on the match screen
    ///   Description  shown in the codex AND on the match screen
    /// There are always exactly three approaches (they're part of the game's rules), so rows can only change text.
    /// </summary>
    public static class ApproachConfig
    {
        /// <summary>The CSV file name in Resources/Config.</summary>
        public const string FileName = "ResearchFrenzyApproaches.csv";

        static readonly string[] ApproachColumn = { "Approach", "Name" };
        static readonly string[] ShortColumn = { "Short", "Abbreviation", "Code" };
        static readonly string[] TitleColumn = { "Title", "Banner" };
        static readonly string[] DescriptionColumn = { "Description", "Explanation", "Info" };

        /// <summary>Reads the approaches CSV. Bad rows are skipped and reported.</summary>
        public static List<ApproachEntry> Parse(string csvText, ConfigReport report)
        {
            List<ApproachEntry> list = new List<ApproachEntry>();
            CsvTable table = CsvTable.Parse(csvText, FileName);
            if (!table.HasColumn(ApproachColumn))
            {
                report.Add(FileName, "the first row must have an \"Approach\" column. Using the built-in text.");
                return list;
            }

            for (int r = 0; r < table.RowCount; r++)
            {
                string typed = table.Get(r, ApproachColumn);
                ResearchApproach approach = ToApproach(typed);
                if (approach == ResearchApproach.None)
                {
                    report.Add(FileName, table.SpreadsheetRow(r),
                        $"\"{typed}\" isn't an approach. Use Quantitative, Qualitative or Mixed. Row skipped.");
                    continue;
                }
                list.Add(new ApproachEntry
                {
                    approach = approach,
                    name = typed,
                    shortName = table.Get(r, ShortColumn),
                    title = table.Get(r, TitleColumn),
                    description = table.Get(r, DescriptionColumn)
                });
            }
            return list;
        }

        /// <summary>
        /// The one way the game reads an approach someone typed, in this file AND in the requests file. Forgiving,
        /// like the methodology names: "Quantitative", "quant", "QN", "Mixed Methods", "MM", "both"...
        /// None if it isn't one (or the cell is blank).
        /// </summary>
        public static ResearchApproach ToApproach(string typed)
        {
            string key = CsvTable.Normalize(typed);
            if (key.StartsWith("quan") || key == "qn") return ResearchApproach.Quantitative;
            if (key.StartsWith("qual") || key == "ql") return ResearchApproach.Qualitative;
            if (key.StartsWith("mix") || key == "mm" || key == "both") return ResearchApproach.Mixed;
            return ResearchApproach.None;
        }
    }
}
