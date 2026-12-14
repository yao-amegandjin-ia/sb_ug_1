using System.Collections.Generic;
using Config;
using Interfaces;

namespace GameDataObjects
{
    /// <summary>One quiz question from ResearchFrenzyQuizzes.csv.</summary>
    public class QuizQuestion
    {
        /// <summary>Question id.</summary>
        public int id;
        /// <summary>Which quiz it belongs to.</summary>
        public QuizType quiz;
        /// <summary>The question text.</summary>
        public string question;
        /// <summary>The answer options, in order.</summary>
        public List<string> options = new List<string>();
        /// <summary>
        /// index into options, starts at 0
        /// </summary>
        public int answer;
    }

    /// <summary>
    /// one question the player answered
    /// </summary>
    public class QuizAnswer
    {
        /// <summary>The question answered.</summary>
        public QuizQuestion question;
        /// <summary>Index of the option picked.</summary>
        public int picked;
        /// <summary>Seconds spent on the question.</summary>
        public float seconds;

        /// <summary>True if the picked option is the right one.</summary>
        public bool IsCorrect()
        {
            return picked == question.answer;
        }
    }

    /// <summary>
    /// The quiz questions from Assets/Resources/Config/ResearchFrenzyQuizzes.csv, for the mid-game and
    /// post-game quizzes. DataManager loads it at startup with the other spreadsheets; if anything asks earlier,
    /// it loads itself the first time (the same as MethodLibrary).
    /// </summary>
    public static class QuizLibrary
    {
        static List<QuizQuestion> questions;   // both quizzes, null until loaded

        /// <summary>The questions of one quiz, in the order of the spreadsheet. A new list each time, so it can be shuffled.</summary>
        public static List<QuizQuestion> For(QuizType type)
        {
            if (questions == null) Load(null);
            List<QuizQuestion> list = new List<QuizQuestion>();
            foreach (QuizQuestion q in questions)
                if (q.quiz == type) list.Add(q);
            return list;
        }

        /// <summary>(Re)reads the spreadsheet. Problems go into the report if one is given, otherwise they're logged.</summary>
        public static void Load(ConfigReport report)
        {
            bool logHere = report == null;
            if (logHere) report = new ConfigReport();

            string text = ConfigFiles.Read(QuizConfig.FileName, report);
            questions = text != null ? QuizConfig.Parse(text, report) : new List<QuizQuestion>();

            if (logHere) ConfigFiles.Log(report);
        }
    }
}
