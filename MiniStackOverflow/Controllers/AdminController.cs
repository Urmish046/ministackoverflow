using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Data;
using MiniStackOverflow.Helpers;
using MiniStackOverflow.Models;
using MiniStackOverflow.ViewModels;

namespace MiniStackOverflow.Controllers;

public class AdminController : Controller
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    // Show database totals and the five newest questions and users.
    public async Task<IActionResult> Index()
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var model = new AdminDashboardViewModel
        {
            UserCount = await _context.Users.CountAsync(),
            QuestionCount = await _context.Questions.CountAsync(),
            AnswerCount = await _context.Answers.CountAsync(),
            CommentCount = await _context.Comments.CountAsync(),
            VoteCount = await _context.Votes.CountAsync(),
            NewestQuestions = await _context.Questions
                .Include(question => question.User)
                .OrderByDescending(question => question.CreatedAt)
                .Take(5)
                .ToListAsync(),
            NewestUsers = await _context.Users
                .OrderByDescending(user => user.CreatedAt)
                .Take(5)
                .ToListAsync()
        };

        return View(model);
    }

    // List all questions with their authors and answer counts.
    public async Task<IActionResult> Questions()
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var questions = await _context.Questions
            .Include(question => question.User)
            .Include(question => question.Answers)
            .OrderByDescending(question => question.CreatedAt)
            .ToListAsync();

        return View(questions);
    }

    // List all answers with their authors and question titles.
    public async Task<IActionResult> Answers()
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var answers = await _context.Answers
            .Include(answer => answer.User)
            .Include(answer => answer.Question)
            .OrderByDescending(answer => answer.CreatedAt)
            .ToListAsync();

        return View(answers);
    }

    // List all comments with their authors.
    public async Task<IActionResult> Comments()
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var comments = await _context.Comments
            .Include(comment => comment.User)
            .OrderByDescending(comment => comment.CreatedAt)
            .ToListAsync();

        return View(comments);
    }

    // List all registered users.
    public async Task<IActionResult> Users()
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var users = await _context.Users
            .OrderBy(user => user.Username)
            .ToListAsync();

        return View(users);
    }

    // Delete a question after clearing its accepted-answer reference and dependent content.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(int id)
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var question = await _context.Questions.FirstOrDefaultAsync(item => item.Id == id);
        if (question is null)
        {
            TempData["Error"] = "Question not found.";
            return RedirectToAction(nameof(Questions));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await DeleteQuestionTreeAsync(question);
        await transaction.CommitAsync();

        TempData["Message"] = "Question and its related content were deleted.";
        return RedirectToAction(nameof(Questions));
    }

    // Delete an answer after clearing accepted-answer references and its comments/votes.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAnswer(int id)
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var answer = await _context.Answers.FirstOrDefaultAsync(item => item.Id == id);
        if (answer is null)
        {
            TempData["Error"] = "Answer not found.";
            return RedirectToAction(nameof(Answers));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await DeleteAnswersWithDependenciesAsync(new List<Answer> { answer });
        await transaction.CommitAsync();

        TempData["Message"] = "Answer and its related content were deleted.";
        return RedirectToAction(nameof(Answers));
    }

    // Delete a comment from the Admin comments list.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(int id)
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var comment = await _context.Comments.FirstOrDefaultAsync(item => item.Id == id);
        if (comment is null)
        {
            TempData["Error"] = "Comment not found.";
            return RedirectToAction(nameof(Comments));
        }

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Comment deleted.";
        return RedirectToAction(nameof(Comments));
    }

    // Delete a user and all content that depends on their account.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int id)
    {
        if (!RequireAdmin())
        {
            return RedirectToAction("Index", "Questions");
        }

        var user = await _context.Users.FirstOrDefaultAsync(item => item.Id == id);
        if (user is null)
        {
            TempData["Error"] = "User not found.";
            return RedirectToAction(nameof(Users));
        }

        if (HttpContext.Session.GetInt32(SessionHelper.UserIdKey) == user.Id)
        {
            TempData["Error"] = "You cannot delete your own Admin account.";
            return RedirectToAction(nameof(Users));
        }

        if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase) &&
            await _context.Users.CountAsync(item => item.Role == "Admin") <= 1)
        {
            TempData["Error"] = "The last Admin account cannot be deleted.";
            return RedirectToAction(nameof(Users));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var userComments = await _context.Comments
            .Where(comment => comment.UserId == user.Id)
            .ToListAsync();
        var userVotes = await _context.Votes
            .Where(vote => vote.UserId == user.Id)
            .ToListAsync();
        _context.Comments.RemoveRange(userComments);
        _context.Votes.RemoveRange(userVotes);
        await _context.SaveChangesAsync();

        var userQuestions = await _context.Questions
            .Where(question => question.UserId == user.Id)
            .ToListAsync();
        var userQuestionIds = userQuestions.Select(question => question.Id).ToList();
        var otherQuestionsAnswers = await _context.Answers
            .Where(answer => answer.UserId == user.Id && !userQuestionIds.Contains(answer.QuestionId))
            .ToListAsync();
        await DeleteAnswersWithDependenciesAsync(otherQuestionsAnswers);

        foreach (var question in userQuestions)
        {
            await DeleteQuestionTreeAsync(question);
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "User and their related content were deleted.";
        return RedirectToAction(nameof(Users));
    }

    private async Task DeleteQuestionTreeAsync(Question question)
    {
        question.AcceptedAnswerId = null;
        await _context.SaveChangesAsync();

        var answers = await _context.Answers
            .Where(answer => answer.QuestionId == question.Id)
            .ToListAsync();
        await DeleteAnswersWithDependenciesAsync(answers);

        _context.Questions.Remove(question);
        await _context.SaveChangesAsync();
    }

    private async Task DeleteAnswersWithDependenciesAsync(List<Answer> answers)
    {
        if (answers.Count == 0)
        {
            return;
        }

        var answerIds = answers.Select(answer => answer.Id).ToList();
        var questionsWithAcceptedAnswers = await _context.Questions
            .Where(question => question.AcceptedAnswerId.HasValue &&
                answerIds.Contains(question.AcceptedAnswerId.Value))
            .ToListAsync();
        foreach (var question in questionsWithAcceptedAnswers)
        {
            question.AcceptedAnswerId = null;
        }
        await _context.SaveChangesAsync();

        var comments = await _context.Comments
            .Where(comment => answerIds.Contains(comment.AnswerId))
            .ToListAsync();
        var votes = await _context.Votes
            .Where(vote => answerIds.Contains(vote.AnswerId))
            .ToListAsync();
        _context.Comments.RemoveRange(comments);
        _context.Votes.RemoveRange(votes);
        await _context.SaveChangesAsync();

        _context.Answers.RemoveRange(answers);
        await _context.SaveChangesAsync();
    }

    private bool RequireAdmin()
    {
        if (SessionHelper.IsAdmin(HttpContext.Session))
        {
            return true;
        }

        TempData["Error"] = "You must be an Admin to access that page.";
        return false;
    }
}
