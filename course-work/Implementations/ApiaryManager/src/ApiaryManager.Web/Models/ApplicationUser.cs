using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ApiaryManager.Web.Models;

/// <summary>Регистриран потребител на системата (ASP.NET Core Identity).</summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public DateTime RegisteredOn { get; set; } = DateTime.UtcNow;
}

/// <summary>Нивата на достъп. Ниво 0 (Гост) е нерегистриран потребител и няма роля.</summary>
public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";

    public static readonly string[] All = { User, Admin };

    public static string DisplayName(string? role) => role switch
    {
        Admin => "Администратор (ниво 2)",
        User => "Потребител (ниво 1)",
        _ => "Без роля"
    };
}
