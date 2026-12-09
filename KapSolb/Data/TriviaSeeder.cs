using KapSolb.Models;

namespace KapSolb.Data;

public static class TriviaSeeder
{
    private const int QuestionsPerDay = 5;
    private const int DaysAhead = 3;   // safety net: today + the next 2 days

    public static void EnsureQuestions(ApplicationDbContext context)
    {
        // 1. Question bank: questions with no date, grouped by topic.
        //    Adds any starter question that isn't in the bank yet.
        var bankTexts = context.TriviaQuestions
            .Where(q => q.PlayDate == null)
            .Select(q => q.Question.ToLower())
            .ToList();

        foreach (var src in Pool())
        {
            if (!bankTexts.Contains(src.Question.ToLower()))
            {
                context.TriviaQuestions.Add(src);   // PlayDate stays empty = bank
            }
        }
        context.SaveChanges();

        // 2. Safety net: if the admin hasn't posted a topic for today or the next 2 days,
        //    post one automatically so residents always have a game.
        var bank = context.TriviaQuestions
            .Where(q => q.PlayDate == null && q.Topic != null && q.Topic != "")
            .ToList();

        var topics = bank
            .GroupBy(q => q.Topic!)
            .Where(g => g.Count() >= QuestionsPerDay)
            .Select(g => g.Key)
            .OrderBy(t => t)
            .ToList();

        if (topics.Count == 0) return;

        for (int offset = 0; offset < DaysAhead; offset++)
        {
            var day = DateTime.Today.AddDays(offset);
            var next = day.AddDays(1);

            // Skip days that already have questions (posted by an admin or earlier)
            if (context.TriviaQuestions.Any(q => q.PlayDate >= day && q.PlayDate < next)) continue;

            var topic = topics[day.DayOfYear % topics.Count];   // a different topic each day

            var picks = bank
                .Where(q => q.Topic == topic)
                .OrderBy(_ => Random.Shared.Next())
                .Take(QuestionsPerDay);

            foreach (var src in picks)
            {
                context.TriviaQuestions.Add(CopyForDate(src, day));
            }
        }

        context.SaveChanges();
    }

    // A copy of a bank question for one play date (the bank question stays reusable)
    public static TriviaQuestion CopyForDate(TriviaQuestion src, DateTime day) => new()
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
        PlayDate = day.Date
    };

    // Starter question bank: 5 questions per topic
    private static List<TriviaQuestion> Pool() => new()
    {
        // ---------- Dengue Prevention & Sanitation ----------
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
            Question = "Which is a common early sign of dengue?",
            ChoiceA = "Sudden high fever", ChoiceB = "Itchy ears", ChoiceC = "Sneezing only", ChoiceD = "Dry hair",
            CorrectChoice = "A", Hint = "It starts quickly and feels very hot.",
            Explanation = "Dengue often starts with a sudden high fever, along with headache and body pains.",
            Points = 10, Topic = "Dengue Prevention & Sanitation"
        },
        new TriviaQuestion
        {
            Question = "What should you do if you think you have dengue?",
            ChoiceA = "Take aspirin and wait", ChoiceB = "Go to the health center and drink plenty of fluids",
            ChoiceC = "Ignore it", ChoiceD = "Exercise hard to sweat it out",
            CorrectChoice = "B", Hint = "See a health worker and stay hydrated.",
            Explanation = "Get checked at the health center and drink fluids. Avoid aspirin and ibuprofen because they can raise the risk of bleeding.",
            Points = 10, Topic = "Dengue Prevention & Sanitation"
        },

        // ---------- Handwashing & Hygiene ----------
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
            Question = "What should you use to wash your hands?",
            ChoiceA = "Water only", ChoiceB = "Soap and clean water", ChoiceC = "Juice", ChoiceD = "Cooking oil",
            CorrectChoice = "B", Hint = "Bubbles help!",
            Explanation = "Soap and clean water lift dirt and germs off your skin much better than water alone.",
            Points = 10, Topic = "Handwashing & Hygiene"
        },
        new TriviaQuestion
        {
            Question = "What is the best way to dry your hands after washing?",
            ChoiceA = "Wipe them on your clothes", ChoiceB = "Use a clean towel or let them air dry",
            ChoiceC = "Use a dirty rag", ChoiceD = "Touch your face until dry",
            CorrectChoice = "B", Hint = "Clean hands need something clean.",
            Explanation = "A clean towel or air drying keeps germs from getting back on your hands.",
            Points = 10, Topic = "Handwashing & Hygiene"
        },
        new TriviaQuestion
        {
            Question = "What should you cover your mouth with when you cough or sneeze?",
            ChoiceA = "Your bare hands", ChoiceB = "Your elbow or a tissue", ChoiceC = "Nothing", ChoiceD = "Your food",
            CorrectChoice = "B", Hint = "Not your hands!",
            Explanation = "Coughing into your elbow or a tissue keeps germs off your hands and away from others.",
            Points = 10, Topic = "Handwashing & Hygiene"
        },

        // ---------- Nutrition for Kids ----------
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
            Question = "In Pinggang Pinoy, rice, bread and root crops are called what?",
            ChoiceA = "Go foods", ChoiceB = "Grow foods", ChoiceC = "Glow foods", ChoiceD = "Slow foods",
            CorrectChoice = "A", Hint = "They give you energy to move.",
            Explanation = "Go foods like rice, bread and root crops give the body energy.",
            Points = 10, Topic = "Nutrition for Kids"
        },
        new TriviaQuestion
        {
            Question = "Which are \"Grow\" foods that help children build muscles?",
            ChoiceA = "Fish, eggs and beans", ChoiceB = "Candy and chips", ChoiceC = "Soft drinks", ChoiceD = "Butter only",
            CorrectChoice = "A", Hint = "They are rich in protein.",
            Explanation = "Grow foods like fish, eggs, meat and beans give protein for growth and strong muscles.",
            Points = 10, Topic = "Nutrition for Kids"
        },
        new TriviaQuestion
        {
            Question = "Which is the healthiest snack for kids?",
            ChoiceA = "Banana", ChoiceB = "Potato chips", ChoiceC = "Candy", ChoiceD = "Soft drink",
            CorrectChoice = "A", Hint = "It's a fruit.",
            Explanation = "Fruits like bananas give vitamins and fiber without too much sugar or salt.",
            Points = 10, Topic = "Nutrition for Kids"
        },

        // ---------- Healthy Living ----------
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
        },
        new TriviaQuestion
        {
            Question = "Which habit is good for your heart?",
            ChoiceA = "Smoking", ChoiceB = "Regular exercise", ChoiceC = "Skipping meals", ChoiceD = "Eating a lot of salt",
            CorrectChoice = "B", Hint = "Get moving!",
            Explanation = "Regular exercise strengthens the heart and helps control blood pressure.",
            Points = 10, Topic = "Healthy Living"
        },
        new TriviaQuestion
        {
            Question = "What is a healthy way to handle stress?",
            ChoiceA = "Talk to someone you trust and get enough rest", ChoiceB = "Stay up all night",
            ChoiceC = "Skip meals", ChoiceD = "Drink lots of soft drinks",
            CorrectChoice = "A", Hint = "You don't have to handle it alone.",
            Explanation = "Talking to someone you trust, resting and staying active are healthy ways to cope with stress.",
            Points = 10, Topic = "Healthy Living"
        }
    };
}