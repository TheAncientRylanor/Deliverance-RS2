using Deliverance.Model.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Deliverance.Services.Database;

public class DeviceReport
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    public string? Occurrence { get; set; }

    [MaxLength(255)]
    public string? Detail { get; set; }
    [Required]
    public int OfficeReportId { get; set; }

    [Required]
    public int DeviceId { get; set; }

    [ForeignKey("OfficeReportId")]
    public OfficeReport? OfficeReport { get; set; }

    [ForeignKey("DeviceId")]
    public Device? Device { get; set; }

    public ReportOutcomeEnum? Outcome { get; set; }

    [MaxLength(1000)]
    public string? OutcomeReason { get; set; }

    public DateTime? OutcomeAt { get; set; }

    public Guid? OutcomeByUserUUID { get; set; }

    public User? OutcomeByUser { get; set; }
}