using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class TriviaQuestion
{
    [Key]
    public int QuestionId { get; set; }

    [Required, StringLength(300)]
    public string Question { get; set; } = "";

    [Required, StringLength(150)] public string ChoiceA { get; set; } = "";
    [Required, StringLength(150)] public string ChoiceB { get; set; } = "";
    [Required, StringLength(150)] public string ChoiceC { get; set; } = "";
    [Required, StringLength(150)] public string ChoiceD { get; set; } = "";

    [Required, StringLength(1)]
    public string CorrectChoice { get; set; } = "A";

    [StringLength(200)]
    public string? Hint { get; set; }

    [StringLength(400)]
    public string? Explanation { get; set; }

    public int Points { get; set; } = 10;

    [StringLength(50)]
    public string? Topic { get; set; }

    public DateTime? PlayDate { get; set; }
}