using System.Collections.Generic;
using GameDataObjects;
using Interfaces;

namespace Config
{
    /// <summary>
    /// Turns ResearchFrenzyQuizzes.csv into the list of QuizQuestion the quizzes use.
    /// </summary>
    /// <remarks>
    /// Columns: ID, Quiz (Mid or Post), Question, A, B, C, D, Answer (the letter of the right option).
    /// Empty option cells are skipped, so a question can have 2 or 3 options too.
    /// Plain C# like the other parsers: QuizLibrary reads the file and keeps the questions.
    /// </remarks>
    public static class QuizConfig
    {
        /// <summary>The CSV file name in Resources/Config.</summary>
        public const string FileName = "ResearchFrenzyQuizzes.csv";

        static readonly string[] OptionLetters = { "A", "B", "C", "D" };

        /// <summary>Reads the text of the quizzes file. Rows with problems are skipped and listed in the report.</summary>
        public static List<QuizQuestion> Parse(string csvText, ConfigReport report)
        {
            List<QuizQuestion> questions = new List<QuizQuestion>();
            CsvTable table = CsvTable.Parse(csvText, FileName);
            for (int row = 0; row < table.RowCount; row++)
            {
                QuizQuestion q = ReadRow(table, row, report);
                if (q != null) questions.Add(q);
            }
            return questions;
        }

        // one row of the spreadsheet, or null (with a report entry) if something in it is wrong
        static QuizQuestion ReadRow(CsvTable table, int row, ConfigReport report)
        {
            int line = table.SpreadsheetRow(row);
            QuizQuestion q = new QuizQuestion();

            if (!int.TryParse(table.Get(row, "ID"), out q.id))
            {
                report.Add(FileName, line, "the ID isn't a number");
                return null;
            }

            string quiz = table.Get(row, "Quiz").ToLower();
            if (quiz.StartsWith("mid")) q.quiz = QuizType.MidGame;
            else if (quiz.StartsWith("post")) q.quiz = QuizType.PostGame;
            else
            {
                report.Add(FileName, line, "Quiz should be Mid or Post");
                return null;
            }

            q.question = table.Get(row, "Question");
            if (q.question == "")
            {
                report.Add(FileName, line, "the question is empty");
                return null;
            }

            int answerIndex = -1;
            string answer = table.Get(row, "Answer").ToUpper();
            foreach (string letter in OptionLetters)
            {
                string option = table.Get(row, letter);
                if (option == "") continue;
                if (letter == answer) answerIndex = q.options.Count;
                q.options.Add(option);
            }

            if (q.options.Count < 2)
            {
                report.Add(FileName, line, "needs at least 2 options");
                return null;
            }
            if (answerIndex < 0)
            {
                report.Add(FileName, line, "Answer should be the letter of one of the options (A, B, C or D)");
                return null;
            }
            q.answer = answerIndex;
            return q;
        }
    }
}
