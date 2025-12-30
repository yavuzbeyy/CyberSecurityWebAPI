using System.ComponentModel.DataAnnotations;

namespace SiberGuvenlikWebAPI.Models;

public class LoginRequest
{
    [Required(ErrorMessage = "Kullanýcý adý zorunludur")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Kullanýcý adý 3-50 karakter arasý olmalýdýr")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Þifre zorunludur")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Þifre en az 6 karakter olmalýdýr")]
    public string Password { get; set; } = string.Empty;
}
