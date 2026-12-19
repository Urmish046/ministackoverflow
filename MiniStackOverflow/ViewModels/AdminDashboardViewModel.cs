using MiniStackOverflow.Models;

namespace MiniStackOverflow.ViewModels;

public class AdminDashboardViewModel
{
    public int UserCount { get; set; }
    public int QuestionCount { get; set; }
    public int AnswerCount { get; set; }
    public int CommentCount { get; set; }
    public int VoteCount { get; set; }
    public List<Question> NewestQuestions { get; set; } = new();
    public List<User> NewestUsers { get; set; } = new();
}
