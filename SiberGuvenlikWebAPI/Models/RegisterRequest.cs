using System.ComponentModel.DataAnnotations;

namespace SiberGuvenlikWebAPI.Models;

public class RegisterRequest
{
    [Required(ErrorMessage = "Kullanýcý adý zorunludur")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Kullanýcý adý 3-50 karakter arasý olmalýdýr")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email zorunludur")]
    [EmailAddress(ErrorMessage = "Geçerli bir email adresi giriniz")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Þifre zorunludur")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Þifre en az 6 karakter olmalýdýr")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", 
        ErrorMessage = "Þifre en az bir büyük harf, bir küçük harf ve bir rakam içermelidir")]
    public string Password { get; set; } = string.Empty;
}
