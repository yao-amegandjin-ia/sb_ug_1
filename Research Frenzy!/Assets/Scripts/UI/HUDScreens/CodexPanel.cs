// CodexPanel - left side panel that lists every research method.
// clicking a method opens its description under it. only one can be open at a time.
//  the three approaches (QN / QL / MM) are listed first, under their own heading, then the methods.
// Their text comes from ApproachLibrary, the same place the match screen gets it.

using System.Collections.Generic;
using GameDataObjects;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    public class CodexPanel : MonoBehaviour, IGameUIPart
    {
        VisualElement panel;
        List<Button> rows = new List<Button>();
        List<Label> texts = new List<Label>();
        int openIndex = -1;

        // called by GameUIPanel once the UI has loaded (and again if it reloads)
        public void Bind(VisualElement root)
        {
            panel = root.Q("codex");
            Button close = root.Q<Button>("codex-close");
            if (close != null) close.clicked += Close;

            ScrollView list = root.Q<ScrollView>("codex-list");
            list.Clear();
            rows.Clear();
            texts.Clear();
            openIndex = -1;
            
            list.Add(SectionTitle("APPROACHES"));
            foreach (ApproachEntry approach in ApproachLibrary.GetAll())
            {
                AddRow(list, approach.shortName, approach.name, approach.description, out Label badge);
                // the badge holds two letters instead of a number, so a smaller font and the lavender colour
                // keep it apart from the method numbers. Set in code so GameUI.uss doesn't need to change
                badge.style.fontSize = 18;
                badge.style.backgroundColor = new Color(0x86 / 255f, 0x83 / 255f, 0xCC / 255f);   // #8683CC
            }

            list.Add(SectionTitle("METHODS"));
            foreach (MethodEntry method in MethodLibrary.GetAll())
                AddRow(list, method.id.ToString(), method.name, method.description, out _);
        }
        
        void AddRow(ScrollView list, string badgeText, string nameText, string description, out Label badge)
        {
            int index = rows.Count;   // this row's place in rows/texts, for ToggleMethod
            Button row = new Button(() => ToggleMethod(index));
            row.AddToClassList("method-row");

            badge = new Label(badgeText);
            badge.AddToClassList("method-badge");
            Label name = new Label(nameText);
            name.AddToClassList("method-name");
            row.Add(badge);
            row.Add(name);

            Label text = new Label(description);
            text.AddToClassList("method-text");
            text.AddToClassList("hidden");

            list.Add(row);
            list.Add(text);
            rows.Add(row);
            texts.Add(text);
        }
        
        static Label SectionTitle(string text)
        {
            Label title = new Label(text);
            title.AddToClassList("section-title");
            return title;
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

        public void Open()
        {
            if (panel != null) panel.RemoveFromClassList("hidden");
        }

        public void Close()
        {
            if (panel != null) panel.AddToClassList("hidden");
        }

        public bool IsOpen()
        {
            return panel != null && !panel.ClassListContains("hidden");
        }
    }
}
