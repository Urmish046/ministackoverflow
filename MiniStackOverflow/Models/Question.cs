using System.ComponentModel.DataAnnotations;

namespace MiniStackOverflow.Models;

public class Question
{
    public int Id { get; set; }

    [Required(ErrorMessage = "A title is required.")]
    [StringLength(200, ErrorMessage = "The title cannot exceed 200 characters.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "A question body is required.")]
    [StringLength(10000, ErrorMessage = "The question body cannot exceed 10,000 characters.")]
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int ViewCount { get; set; } = 0;
    public int UserId { get; set; }
    public User? User { get; set; }
    public int? AcceptedAnswerId { get; set; }
    public Answer? AcceptedAnswer { get; set; }
    public List<Answer> Answers { get; set; } = new();
}