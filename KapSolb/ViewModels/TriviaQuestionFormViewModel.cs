using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // Add / edit trivia question form
    public class TriviaQuestionFormViewModel
    {
        public int QuestionId { get; set; }   // 0 = new

        [Required(ErrorMessage = "Enter the question.")]
        [StringLength(300)]
        public string Question { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter choice A.")]
        [StringLength(150)]
        [Display(Name = "Choice A")]
        public string ChoiceA { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter choice B.")]
        [StringLength(150)]
        [Display(Name = "Choice B")]
        public string ChoiceB { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter choice C.")]
        [StringLength(150)]
        [Display(Name = "Choice C")]
        public string ChoiceC { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter choice D.")]
        [StringLength(150)]
        [Display(Name = "Choice D")]
        public string ChoiceD { get; set; } = string.Empty;

        [Required(ErrorMessage = "Pick the correct answer.")]
        [RegularExpression("^[ABCD]$", ErrorMessage = "Correct answer must be A, B, C or D.")]
        [Display(Name = "Correct Answer")]
        public string CorrectChoice { get; set; } = "A";

        [StringLength(200)]
        public string? Hint { get; set; }

        [StringLength(400)]
        public string? Explanation { get; set; }

        [Range(1, 100, ErrorMessage = "Points must be from 1 to 100.")]
        public int Points { get; set; } = 10;

        [Required(ErrorMessage = "Enter the topic.")]
        [StringLength(50)]
        public string Topic { get; set; } = string.Empty;

        // Empty = the question goes to the question bank (used by "Post a topic")
        [DataType(DataType.Date)]
        [Display(Name = "Play Date")]
        public DateTime? PlayDate { get; set; }
    }

    // A topic in the "Post a topic" dropdown (questions in the bank)
    public record TriviaTopicOption(string Topic, int Count);

    // A posted day in the "Upcoming posts" list
    public record TriviaPostRow(DateTime Date, string Topic, int Count, bool Started);
}