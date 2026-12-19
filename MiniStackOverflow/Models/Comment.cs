using System.ComponentModel.DataAnnotations;

namespace MiniStackOverflow.Models;

public class Comment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "A comment is required.")]
    [StringLength(300, ErrorMessage = "A comment cannot exceed 300 characters.")]
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int AnswerId { get; set; }
    public Answer? Answer { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
}