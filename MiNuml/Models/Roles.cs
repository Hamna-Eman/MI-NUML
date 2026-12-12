namespace MiNuml.Models;

public static class Roles
{
    public const string MedicalOfficer = "MedicalOfficer";
    public const string Dispenser = "Dispenser";
    public const string Student = "Student";
    public const string Staff = MedicalOfficer + "," + Dispenser;

    public static string Display(string role) => role switch
    {
        MedicalOfficer => "Medical Officer",
        Dispenser => "Dispenser",
        _ => "Student"
    };
}
