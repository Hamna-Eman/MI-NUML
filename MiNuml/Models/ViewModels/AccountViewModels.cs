using System.ComponentModel.DataAnnotations;

namespace MiNuml.Models.ViewModels;

public class LoginVm
{
    [Required(ErrorMessage = "Enter your NUML email or Student ID")]
    [Display(Name = "NUML email or Student ID")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter your password"), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class RegisterVm
{
    [Required(ErrorMessage = "Student ID is required")]
    [RegularExpression(@"^\d{7}$", ErrorMessage = "Student ID must be exactly 7 digits")]
    [Display(Name = "Student ID")]
    public string StudentNumber { get; set; } = "";

    [Required(ErrorMessage = "Full name is required")]
    [RegularExpression(@"^[A-Za-z .]+$", ErrorMessage = "Name: letters only")]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Department is required"), StringLength(100)]
    public string Department { get; set; } = "";

    [Required(ErrorMessage = "Semester is required")]
    [Range(1, 8, ErrorMessage = "Semester is required")]
    public int? Semester { get; set; }

    [Required(ErrorMessage = "NUML email is required")]
    [RegularExpression(@"^(?i)numl-[sf]\d{2}-\d{5}@numl\.edu\.pk$", ErrorMessage = "Use your NUML email, e.g. numl-s25-31455@numl.edu.pk")]
    [Display(Name = "NUML email")]
    public string Email { get; set; } = "";

    [Display(Name = "Blood group")]
    public string BloodGroup { get; set; } = "-";

    public string? Allergy { get; set; }

    [Required(ErrorMessage = "Password is required"), MinLength(6, ErrorMessage = "Password needs at least 6 characters")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirm your password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords must match")]
    [DataType(DataType.Password), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}

public class ForgotVm
{
    [Required(ErrorMessage = "Enter your NUML email")]
    [EmailAddress(ErrorMessage = "Enter a valid email")]
    [Display(Name = "NUML email")]
    public string Email { get; set; } = "";
}

public class ResetVm
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter the 6-digit code")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "The code has 6 digits")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Enter a new password"), MinLength(6, ErrorMessage = "Password needs at least 6 characters")]
    [DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Confirm your password")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords must match")]
    [DataType(DataType.Password), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}
