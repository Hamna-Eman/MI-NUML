using System.ComponentModel.DataAnnotations;

namespace MiNuml.Models;

public class AppUser
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, StringLength(100)]
    public string Email { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    [Required, StringLength(30)]
    public string Role { get; set; } = Roles.Student;

    // Only students are linked to a Student record
    public int? StudentId { get; set; }
    public Student? Student { get; set; }

    // Password-reset (demo OTP)
    [StringLength(10)]
    public string? ResetCode { get; set; }
    public DateTime? ResetCodeExpiry { get; set; }
}
