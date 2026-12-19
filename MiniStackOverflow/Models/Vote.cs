namespace MiniStackOverflow.Models;

public class Vote
{
    public int Id { get; set; }
    public int Value { get; set; }
    public int AnswerId { get; set; }
    public Answer? Answer { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
}