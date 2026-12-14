using System.Collections.Generic;
using GameDataObjects;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Left side panel that lists every research method.
    /// clicking a method opens its description under it. only one can be open at a time.
    /// the three approaches (QN / QL / MM) are listed first, under their own heading, then the methods.
    /// Their text comes from ApproachLibrary, the same place the match screen gets it.
    /// </summary>
    public class CodexPanel : GamePanel
    {
        List<Button> rows = new List<Button>();
        List<Label> texts = new List<Label>();
        int openIndex = -1;

        /// <inheritdoc/>
        protected override string PanelName => "codex";

        /// <summary>Shows the codex.</summary>
        public void Open() => Show();

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            HookButton("codex-close", Close);

            ScrollView list = Find<ScrollView>("codex-list");
            if (list == null) return;
            list.Clear();
            rows.Clear();
            texts.Clear();
            openIndex = -1;

            list.Add(SummaryUI.Text("APPROACHES", "section-title"));
            foreach (ApproachEntry approach in ApproachLibrary.GetAll())
            {
                AddRow(list, approach.shortName, approach.name, approach.description, out Label badge);
                // the badge holds two letters instead of a number, so a smaller font and the lavender colour
                // keep it apart from the method numbers. Set in code so GameUI.uss doesn't need to change
                badge.style.fontSize = 18;
                badge.style.backgroundColor = new Color(0x86 / 255f, 0x83 / 255f, 0xCC / 255f);   // #8683CC
            }

            list.Add(SummaryUI.Text("METHODS", "section-title"));
            foreach (MethodEntry method in MethodLibrary.GetAll())
                AddRow(list, method.id.ToString(), method.name, method.description, out _);
        }

        void AddRow(ScrollView list, string badgeText, string nameText, string description, out Label badge)
        {
            int index = rows.Count;   // this row's place in rows/texts, for ToggleMethod
            Button row = new Button(() => ToggleMethod(index));
            row.AddToClassList("method-row");

            badge = SummaryUI.Text(badgeText, "method-badge");
            row.Add(badge);
            row.Add(SummaryUI.Text(nameText, "method-name"));

            Label text = SummaryUI.Text(description, "method-text");
            text.AddToClassList("hidden");

            list.Add(row);
            list.Add(text);
            rows.Add(row);
            texts.Add(text);
        }
        

        void ToggleMethod(int index)
        {
            // close whatever is open first
            if (openIndex >= 0)
            {
                rows[openIndex].RemoveFromClassList("open");
                texts[openIndex].AddToClassList("hidden");
            }

            if (openIndex == index)
            {
                openIndex = -1; // clicked the open one again, so just close it
                return;
            }

            openIndex = index;
            rows[index].AddToClassList("open");
            texts[index].RemoveFromClassList("hidden");
        }
    }
}
