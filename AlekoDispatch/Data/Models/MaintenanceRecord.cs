using AlekoDispatch.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlekoDispatch.Data.Models
{
    public class MaintenanceRecord
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int HeavyMachineId { get; set; }

        [ForeignKey(nameof(HeavyMachineId))]
        public virtual HeavyMachine HeavyMachine { get; set; } = null!;

        [Required]
        [DataType(DataType.Date)]
        public DateTime MaintenanceDate { get; set; }

        [Required]
        [MaxLength(ValidationConstants.MaintenanceDescriptionMaxLength)]
        public string Description { get; set; } = null!;

        [Range(ValidationConstants.MaintenanceCostMinValue, ValidationConstants.MaintenanceCostMaxValue)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; }

        [Range(ValidationConstants.MachineHoursMinValue, ValidationConstants.MachineHoursMaxValue)]
        public double EngineHoursAtService { get; set; }

        [Required]
        [MaxLength(ValidationConstants.MaintenancePerformedByMaxLength)]
        public string PerformedBy { get; set; } = null!;
    }
}