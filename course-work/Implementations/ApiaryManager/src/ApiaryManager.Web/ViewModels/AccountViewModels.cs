using System.ComponentModel.DataAnnotations;

namespace ApiaryManager.Web.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Имейлът е задължителен.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(256)]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Паролата е задължителна.")]
    [DataType(DataType.Password)]
    [StringLength(100)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запомни ме")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(100, ErrorMessage = "Името може да е най-много {1} символа.")]
    [Display(Name = "Име и фамилия")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имейлът е задължителен.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(256)]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Паролата е задължителна.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Паролата трябва да е между {2} и {1} символа.")]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Потвърдете паролата.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
    [Display(Name = "Потвърди паролата")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Ред в изгледа за управление на правата.</summary>
public class UserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime RegisteredOn { get; set; }
    public string? Role { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;
}

public class EditUserRoleViewModel
{
    public string Id { get; set; } = string.Empty;

    [Display(Name = "Име")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Изберете ниво на достъп.")]
    [Display(Name = "Ниво на достъп")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Блокиран")]
    public bool IsLockedOut { get; set; }
}
