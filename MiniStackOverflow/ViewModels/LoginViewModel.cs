using System.ComponentModel.DataAnnotations;

namespace MiniStackOverflow.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(50)]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(72)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
