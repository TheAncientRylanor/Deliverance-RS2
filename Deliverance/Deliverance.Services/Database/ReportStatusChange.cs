using Deliverance.Model.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Deliverance.Services.Database;

public class ReportStatusChange
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int ReportId { get; set; }

    [MaxLength(50)]
    public string? FromStatus { get; set; }

    [MaxLength(50)]
    public string? ToStatus { get; set; }

    public int? DeviceId { get; set; }

    public ReportOutcomeEnum? Outcome { get; set; }

    public Guid ChangedByUserUUID { get; set; }

    public DateTime ChangedAt { get; set; }

    [MaxLength(1000)]
    public string? Reason { get; set; }

    public Report? Report { get; set; }

    public Device? Device { get; set; }

    public User? ChangedByUser { get; set; }
}
