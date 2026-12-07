using KapSolb.Models;

namespace KapSolb.Data;

public static class TriviaSeeder
{
    private const int QuestionsPerDay = 5;
    private const int DaysAhead = 3;   // today + the next 2 days

    public static void EnsureQuestions(ApplicationDbContext context)
    {
        var pool = Pool();

        for (int offset = 0; offset < DaysAhead; offset++)
        {
            var day = DateTime.Today.AddDays(offset);
            var next = day.AddDays(1);

            // Skip days that already have questions
            if (context.TriviaQuestions.Any(q => q.PlayDate >= day && q.PlayDate < next)) continue;

            for (int i = 0; i < QuestionsPerDay; i++)
            {
                var src = pool[(offset * QuestionsPerDay + i) % pool.Count];
                context.TriviaQuestions.Add(new TriviaQuestion
                {
                    Question = src.Question,
                    ChoiceA = src.ChoiceA,
                    ChoiceB = src.ChoiceB,
                    ChoiceC = src.ChoiceC,
                    ChoiceD = src.ChoiceD,
                    CorrectChoice = src.CorrectChoice,
                    Hint = src.Hint,
                    Explanation = src.Explanation,
                    Points = src.Points,
                    Topic = src.Topic,
                    PlayDate = day
                });
            }
        }

        context.SaveChanges();
    }

    private static List<TriviaQuestion> Pool() => new()
    {
        new TriviaQuestion
        {
            Question = "Which mosquito spreads dengue?",
            ChoiceA = "Aedes aegypti", ChoiceB = "Anopheles", ChoiceC = "Culex", ChoiceD = "Mansonia",
            CorrectChoice = "A", Hint = "It bites during the day.",
            Explanation = "Aedes aegypti breeds in clean standing water and bites mostly in the daytime.",
            Points = 10, Topic = "Dengue Prevention & Sanitation"
        },
        new TriviaQuestion
        {
            Question = "How often should you empty and scrub containers that hold standing water?",
            ChoiceA = "Once a month", ChoiceB = "Once a week", ChoiceC = "Once a year", ChoiceD = "Never",
            CorrectChoice = "B", Hint = "Mosquito eggs need about a week to grow.",
            Explanation = "Emptying and scrubbing containers weekly breaks the mosquito life cycle.",
            Points = 10, Topic = "Dengue Prevention & Sanitation"
        },
        new TriviaQuestion
        {
            Question = "Which is a good way to prevent dengue at home?",
            ChoiceA = "Leave water containers uncovered", ChoiceB = "Cover water storage and remove stagnant water",
            ChoiceC = "Keep old tires outside", ChoiceD = "Let gutters stay clogged",
            CorrectChoice = "B", Hint = "Mosquitoes need standing water to breed.",
            Explanation = "Covering water storage and removing stagnant water leaves mosquitoes nowhere to breed.",
            Points = 10, Topic = "Dengue Prevention & Sanitation"
        },
        new TriviaQuestion
        {
            Question = "At least how long should you scrub your hands with soap and water?",
            ChoiceA = "5 seconds", ChoiceB = "20 seconds", ChoiceC = "2 minutes", ChoiceD = "3 seconds",
            CorrectChoice = "B", Hint = "Sing \"Happy Birthday\" twice.",
            Explanation = "Scrubbing for at least 20 seconds removes most germs.",
            Points = 10, Topic = "Handwashing & Hygiene"
        },
        new TriviaQuestion
        {
            Question = "When should you wash your hands?",
            ChoiceA = "Only when they look dirty", ChoiceB = "Before eating and after using the toilet",
            ChoiceC = "Only after exercise", ChoiceD = "Only on weekends",
            CorrectChoice = "B", Hint = "Think about meals and the bathroom.",
            Explanation = "Washing before eating and after using the toilet stops germs from spreading.",
            Points = 10, Topic = "Handwashing & Hygiene"
        },
        new TriviaQuestion
        {
            Question = "Which drink helps give children calcium for strong bones?",
            ChoiceA = "Soft drinks", ChoiceB = "Milk", ChoiceC = "Sweetened juice", ChoiceD = "Energy drinks",
            CorrectChoice = "B", Hint = "It comes from cows.",
            Explanation = "Milk is a good source of calcium, which builds strong bones and teeth.",
            Points = 10, Topic = "Nutrition for Kids"
        },
        new TriviaQuestion
        {
            Question = "In Pinggang Pinoy, which foods are the \"Glow\" foods?",
            ChoiceA = "Rice and bread", ChoiceB = "Fish and eggs", ChoiceC = "Vegetables and fruits", ChoiceD = "Sugar and candy",
            CorrectChoice = "C", Hint = "They are colorful.",
            Explanation = "Glow foods are vegetables and fruits. They give vitamins and minerals.",
            Points = 10, Topic = "Nutrition for Kids"
        },
        new TriviaQuestion
        {
            Question = "What is the normal BMI range?",
            ChoiceA = "Below 18.5", ChoiceB = "25.0 - 29.9", ChoiceC = "18.5 - 24.9", ChoiceD = "Above 30",
            CorrectChoice = "C", Hint = "It's the middle range.",
            Explanation = "A BMI of 18.5 - 24.9 is considered normal weight.",
            Points = 10, Topic = "Healthy Living"
        },
        new TriviaQuestion
        {
            Question = "How many hours of sleep do most adults need each night?",
            ChoiceA = "2 to 3 hours", ChoiceB = "7 to 9 hours", ChoiceC = "12 to 14 hours", ChoiceD = "4 to 5 hours",
            CorrectChoice = "B", Hint = "Almost a full working day, minus a little.",
            Explanation = "Most adults need 7 to 9 hours of sleep for good health.",
            Points = 10, Topic = "Healthy Living"
        },
        new TriviaQuestion
        {
            Question = "At least how many minutes of moderate exercise per week do adults need?",
            ChoiceA = "15 minutes", ChoiceB = "150 minutes", ChoiceC = "1,500 minutes", ChoiceD = "5 minutes",
            CorrectChoice = "B", Hint = "About 30 minutes, 5 days a week.",
            Explanation = "150 minutes of moderate activity a week is the usual guide for adults.",
            Points = 10, Topic = "Healthy Living"
        }
    };
}