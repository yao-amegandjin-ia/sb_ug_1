// QuizLibrary - the quiz questions from Assets/Resources/Config/ResearchFrenzyQuizzes.csv, for the mid-game and
// post-game quizzes. DataManager loads it at startup with the other spreadsheets; if anything asks earlier,
// it loads itself the first time (the same as MethodLibrary).

using System.Collections.Generic;
using Config;
using Interfaces;

namespace GameDataObjects
{
    public class QuizQuestion
    {
        public int id;
        public QuizType quiz;
        public string question;
        public List<string> options = new List<string>();
        public int answer;   // index into options, starts at 0
    }

    // one question the player answered
    public class QuizAnswer
    {
        public QuizQuestion question;
        public int picked;
        public float seconds;

        public bool IsCorrect()
        {
            return picked == question.answer;
        }
    }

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
