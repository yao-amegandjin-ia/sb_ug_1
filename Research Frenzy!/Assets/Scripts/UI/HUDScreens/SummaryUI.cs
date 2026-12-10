using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Builds the pieces the results screens share, so each screen only says WHAT to show.
    /// The day summary, the quiz results, the game over screen and the game summary all use the same tiles, cards and
    /// answer rows (the summary-tile, study-card and answer-row classes in GameUI.uss).
    /// </summary>
    /// <remarks>
    ///   Tile       a big number with a small label under it ("3" / "BEST"), coloured by a class (best, good, wrong, lost)
    ///   Card       a white card with a title on the left and a row of tags on the right
    ///   Tag        a coloured result tag ("BEST METHOD", "CORRECT")
    ///   AnswerRow  "YOUR ANSWER  [5] Survey" (the badge is only there when there's a methodology)
    ///   Money / FormatTime   "$1,250" and "2:05", written the same way everywhere
    /// </remarks>
    public static class SummaryUI
    {
        /// <summary>A label with one USS class. Most of the pieces below are made of these.</summary>
        public static Label Text(string text, string className)
        {
            Label label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        /// <summary>A summary tile: the value big, the label small under it. colorClass is best, good, wrong or lost.</summary>
        public static VisualElement Tile(string label, string value, string colorClass)
        {
            VisualElement tile = new VisualElement();
            tile.AddToClassList("summary-tile");
            tile.AddToClassList(colorClass);
            tile.Add(Text(value, "tile-value"));
            tile.Add(Text(label, "tile-label"));
            return tile;
        }

        /// <summary>
        /// A result card with its top row: the title on the left, and an empty box on the right (given back as right)
        /// for the tags, money, time... rightClass is the USS class of that box (study-tags or quiz-card-right).
        /// Add the rest of the card (problem text, answer rows) to the card that comes back.
        /// </summary>
        public static VisualElement Card(string title, string rightClass, out VisualElement right)
        {
            VisualElement card = new VisualElement();
            card.AddToClassList("study-card");

            VisualElement top = new VisualElement();
            top.AddToClassList("study-card-top");
            top.Add(Text(title, "study-client"));

            right = new VisualElement();
            right.AddToClassList(rightClass);
            top.Add(right);

            card.Add(top);
            return card;
        }

        /// <summary>A coloured tag, e.g. "BEST METHOD". colorClass is best, good, wrong or lost.</summary>
        public static Label Tag(string text, string colorClass)
        {
            Label tag = Text(text, "result-tag");
            tag.AddToClassList(colorClass);
            return tag;
        }

        /// <summary>"YOUR ANSWER  [5]  Survey". methodId above 0 adds the methodology's number badge.</summary>
        public static VisualElement AnswerRow(string label, string text, int methodId = 0)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("answer-row");
            row.Add(Text(label, "answer-label"));

            if (methodId > 0)
            {
                Label badge = Text(methodId.ToString(), "method-badge");
                badge.AddToClassList("small-badge");
                row.Add(badge);
            }

            row.Add(Text(text, "answer-text"));
            return row;
        }

        /// <summary>"$1,250"</summary>
        public static string Money(int amount) => "$" + amount.ToString("N0");

        /// <summary>"2:05" from 125 seconds. Round the seconds first the way the screen needs (up for a countdown).</summary>
        public static string FormatTime(int totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            return (totalSeconds / 60) + ":" + (totalSeconds % 60).ToString("00");
        }
    }
}
