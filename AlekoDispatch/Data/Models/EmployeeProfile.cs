using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AlekoDispatch.Common;
using AlekoDispatch.Data.Enums;
using Microsoft.AspNetCore.Identity;

namespace AlekoDispatch.Data.Models
{
    public class EmployeeProfile
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        [ForeignKey(nameof(UserId))]
        public IdentityUser User { get; set; } = null!;

        [Required]
        [MaxLength(ValidationConstants.EmployeeFullNameMaxLength)]
        public string FullName { get; set; } = null!;

        [Required]
        [MaxLength(ValidationConstants.EmployeePositionMaxLength)]
        public string Position { get; set; } = null!;

        [MaxLength(ValidationConstants.EmployeePhoneMaxLength)]
        public string? PhoneNumber { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal HourlyRate { get; set; }

        [Required]
        public DateTime HireDate { get; set; }

        public EmployeeAccountStatus Status { get; set; } = EmployeeAccountStatus.PendingApproval;

        public ICollection<DailyWorkLog> WorkLogs { get; set; }
            = new List<DailyWorkLog>();
    }
}
