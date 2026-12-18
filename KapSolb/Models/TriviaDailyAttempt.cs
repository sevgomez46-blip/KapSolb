using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Models
{
    [PrimaryKey(nameof(UserId), nameof(PlayDay))]
    public class TriviaDailyAttempt
    {
        public int UserId { get; set; }

        public DateTime PlayDay { get; set; }

        public string QuestionIdsJson { get; set; } = "[]";

        public string AnswersJson { get; set; } = "[]";

        public int Score { get; set; }

        public bool IsFinished { get; set; }

        public DateTime StartedAt { get; set; }

        public DateTime? FinishedAt { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}