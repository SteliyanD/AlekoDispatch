using AlekoDispatch.Common;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace AlekoDispatch.ViewModels.Maintenance
{
    public class MaintenanceRecordFormModel
    {
        [Required]
        [Display(Name = "Machine")]
        public int HeavyMachineId { get; set; }

        public string? MachineDisplayName { get; set; }

        public IEnumerable<SelectListItem> Machines { get; set; } = new List<SelectListItem>();

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Service Date")]
        public DateTime MaintenanceDate { get; set; } = DateTime.Today;

        [Required]
        [StringLength(ValidationConstants.MaintenanceDescriptionMaxLength,
            MinimumLength = ValidationConstants.MaintenanceDescriptionMinLength)]
        [Display(Name = "Work Performed / Description")]
        public string Description { get; set; } = null!;

        [Range(ValidationConstants.MaintenanceCostMinValue, ValidationConstants.MaintenanceCostMaxValue)]
        [Display(Name = "Cost (EUR)")]
        public decimal Cost { get; set; }

        [Range(ValidationConstants.MachineHoursMinValue, ValidationConstants.MachineHoursMaxValue)]
        [Display(Name = "Engine Hours at Service")]
        public double EngineHoursAtService { get; set; }

        [Required]
        [StringLength(ValidationConstants.MaintenancePerformedByMaxLength,
            MinimumLength = ValidationConstants.MaintenancePerformedByMinLength)]
        [Display(Name = "Performed By")]
        public string PerformedBy { get; set; } = null!;
    }
}