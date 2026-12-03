using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KapSolb.Models;

public class RequestItem
{
    public int RequestItemId { get; set; }

    public int RequestId { get; set; }
    [ForeignKey(nameof(RequestId))]
    public AssistanceRequest? Request { get; set; }

    public int MedicineId { get; set; }
    public Medicine? Medicine { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}