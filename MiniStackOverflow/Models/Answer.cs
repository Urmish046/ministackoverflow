using System.ComponentModel.DataAnnotations;

namespace MiniStackOverflow.Models;

public class Answer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "An answer is required.")]
    [StringLength(10000, ErrorMessage = "An answer cannot exceed 10,000 characters.")]
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public Question? AcceptedForQuestion { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public List<Vote> Votes { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
}