namespace KapSolb.ViewModels
{
    // Trivia home page
    public class TriviaHomeViewModel
    {
        public string Topic { get; set; } = "";
        public int QuestionCount { get; set; }
        public int TotalPoints { get; set; }
        public int HighestScore { get; set; }
        public int CurrentStreak { get; set; }
    }

    public class TriviaChoiceViewModel
    {
        public string Letter { get; set; } = "";   // "A", "B", "C", "D"
        public string Text { get; set; } = "";
    }

    // One question for the play screen (the correct answer is NOT included)
    public class TriviaQuestionViewModel
    {
        public int QuestionId { get; set; }
        public string Topic { get; set; } = "";
        public string Question { get; set; } = "";
        public List<TriviaChoiceViewModel> Choices { get; set; } = new();
        public string? Hint { get; set; }
        public int Points { get; set; }
    }

    public class TriviaPlayViewModel
    {
        public string Topic { get; set; } = "";
        public List<TriviaQuestionViewModel> Questions { get; set; } = new();
    }

    // Submit button sends this (JSON)
    public class TriviaAnswerInputViewModel
    {
        public int QuestionId { get; set; }
        public string? Choice { get; set; }   // "A" to "D", or null if skipped
    }

    public class TriviaAnswerResultViewModel
    {
        public bool Correct { get; set; }
        public string CorrectChoice { get; set; } = "";
        public string? Explanation { get; set; }
        public int PointsEarned { get; set; }
    }

    // After the last question (JSON)
    public class TriviaFinishInputViewModel
    {
        public List<TriviaAnswerInputViewModel> Answers { get; set; } = new();
    }

    // "Yehey!!!" popup
    public class TriviaFinishResultViewModel
    {
        public int Score { get; set; }
        public int HighestScore { get; set; }
        public int CurrentStreak { get; set; }
    }
}