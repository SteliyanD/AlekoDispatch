using System.ComponentModel.DataAnnotations;
using AlekoDispatch.Common;
using AlekoDispatch.Data.Enums;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeEditFormModel
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(
            ValidationConstants.EmployeeFullNameMaxLength,
            MinimumLength = ValidationConstants.EmployeeFullNameMinLength,
            ErrorMessage = "The {0} must be between {2} and {1} characters long.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = null!;

        [Required]
        [StringLength(
            ValidationConstants.EmployeePositionMaxLength,
            MinimumLength = ValidationConstants.EmployeePositionMinLength,
            ErrorMessage = "The {0} must be between {2} and {1} characters long.")]
        [Display(Name = "Position")]
        public string Position { get; set; } = null!;

        [Phone]
        [MaxLength(ValidationConstants.EmployeePhoneMaxLength)]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Required]
        [Range(
            ValidationConstants.EmployeeHourlyRateMinValue,
            ValidationConstants.EmployeeHourlyRateMaxValue,
            ErrorMessage = "Hourly rate must be between {1} and {2} EUR.")]
        [Display(Name = "Hourly Rate (EUR)")]
        public decimal HourlyRate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Hire Date")]
        public DateTime HireDate { get; set; }

        [Display(Name = "Account Status")]
        public EmployeeAccountStatus Status { get; set; }

        [Required]
        [Display(Name = "System Role")]
        public string Role { get; set; } = "Employee";
    }
}
