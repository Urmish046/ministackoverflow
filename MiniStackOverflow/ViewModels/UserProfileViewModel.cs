using MiniStackOverflow.Models;

namespace MiniStackOverflow.ViewModels;

public class UserProfileViewModel
{
    public User User { get; set; } = null!;
    public int Reputation { get; set; }
    public List<Question> Questions { get; set; } = new();
    public List<Answer> Answers { get; set; } = new();
}
