using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Data;
using MiniStackOverflow.Helpers;
using MiniStackOverflow.Models;

namespace MiniStackOverflow.Controllers;

public class QuestionsController : Controller
{
    private readonly AppDbContext _context;

    public QuestionsController(AppDbContext context)
    {
        _context = context;
    }

    // Search, filter and sort questions for guests and signed-in users.
    public async Task<IActionResult> Index(string? search, string? filter, string? sortOrder)
    {
        search = search?.Trim();
        var selectedFilter = filter?.ToLowerInvariant() switch
        {
            "unanswered" => "unanswered",
            "answered" => "answered",
            "accepted" => "accepted",
            _ => "all"
        };
        var selectedSortOrder = sortOrder?.ToLowerInvariant() switch
        {
            "oldest" => "oldest",
            "mostanswers" => "mostAnswers",
            _ => "newest"
        };

        ViewData["Search"] = search ?? string.Empty;
        ViewData["Filter"] = selectedFilter;
        ViewData["SortOrder"] = selectedSortOrder;

        var questionsQuery = _context.Questions
            .Include(question => question.User)
            .Include(question => question.Answers)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            questionsQuery = questionsQuery.Where(question =>
                question.Title.Contains(search) || question.Body.Contains(search));
        }

        questionsQuery = selectedFilter switch
        {
            "unanswered" => questionsQuery.Where(question => !question.Answers.Any()),
            "answered" => questionsQuery.Where(question => question.Answers.Any()),
            "accepted" => questionsQuery.Where(question => question.AcceptedAnswerId.HasValue),
            _ => questionsQuery
        };

        questionsQuery = selectedSortOrder switch
        {
            "oldest" => questionsQuery.OrderBy(question => question.CreatedAt),
            "mostAnswers" => questionsQuery
                .OrderByDescending(question => question.Answers.Count)
                .ThenByDescending(question => question.CreatedAt),
            _ => questionsQuery.OrderByDescending(question => question.CreatedAt)
        };

        return View(await questionsQuery.ToListAsync());
    }

    // Show one question and its answers to guests and signed-in users.
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var question = await _context.Questions
            .Include(item => item.User)
            .Include(item => item.Answers)
                .ThenInclude(answer => answer.User)
            .Include(item => item.Answers)
                .ThenInclude(answer => answer.Votes)
            .Include(item => item.Answers)
                .ThenInclude(answer => answer.Comments)
                    .ThenInclude(comment => comment.User)
            .FirstOrDefaultAsync(item => item.Id == id.Value);

        if (question is null)
        {
            return NotFound();
        }

        var viewedKey = $"ViewedQuestion_{question.Id}";
        if (HttpContext.Session.GetString(viewedKey) is null)
        {
            question.ViewCount++;
            await _context.SaveChangesAsync();
            HttpContext.Session.SetString(viewedKey, "true");
        }

        question.Answers = question.Answers
            .OrderByDescending(answer => question.AcceptedAnswerId == answer.Id)
            .ThenByDescending(answer => answer.Votes.Sum(vote => vote.Value))
            .ThenByDescending(answer => answer.CreatedAt)
            .ToList();

        var authorIds = question.Answers
            .Select(answer => answer.UserId)
            .Concat(question.Answers.SelectMany(answer => answer.Comments.Select(comment => comment.UserId)))
            .Append(question.UserId)
            .Distinct()
            .ToList();
        ViewData["Reputations"] = await GetReputationsAsync(authorIds);

        return View(question);
    }

    // Display the question form to signed-in users.
    [HttpGet]
    public IActionResult Create()
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }

    // Validate and save a new question for the signed-in user.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Body")] Question question)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        if (!ModelState.IsValid)
        {
            return View(question);
        }

        question.UserId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey)!.Value;
        question.CreatedAt = DateTime.Now;
        _context.Questions.Add(question);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Question posted.";
        return RedirectToAction(nameof(Details), new { id = question.Id });
    }

    // Display the edit form to the question owner or an Admin.
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        if (id is null)
        {
            return NotFound();
        }

        var question = await _context.Questions
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.Id == id.Value);

        if (question is null)
        {
            return NotFound();
        }

        if (!CanManageQuestion(question))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        return View(question);
    }

    // Validate changes and save them when the user owns the question or is an Admin.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Title,Body")] Question question)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        var existingQuestion = await _context.Questions.FirstOrDefaultAsync(item => item.Id == id);
        if (existingQuestion is null)
        {
            return NotFound();
        }

        if (!CanManageQuestion(existingQuestion))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        question.Id = id;
        if (!ModelState.IsValid)
        {
            return View(question);
        }

        existingQuestion.Title = question.Title;
        existingQuestion.Body = question.Body;
        await _context.SaveChangesAsync();

        TempData["Message"] = "Question updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Display a deletion confirmation to the question owner or an Admin.
    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        if (id is null)
        {
            return NotFound();
        }

        var question = await _context.Questions
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.Id == id.Value);

        if (question is null)
        {
            return NotFound();
        }

        if (!CanManageQuestion(question))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        return View(question);
    }

    // Delete dependent comments and votes before answers and the question.
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        var question = await _context.Questions
            .Include(item => item.Answers)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (question is null)
        {
            return NotFound();
        }

        if (!CanManageQuestion(question))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        question.AcceptedAnswerId = null;
        await _context.SaveChangesAsync();

        var answerIds = question.Answers.Select(answer => answer.Id).ToList();
        var comments = await _context.Comments
            .Where(comment => answerIds.Contains(comment.AnswerId))
            .ToListAsync();
        var votes = await _context.Votes
            .Where(vote => answerIds.Contains(vote.AnswerId))
            .ToListAsync();

        _context.Comments.RemoveRange(comments);
        _context.Votes.RemoveRange(votes);
        _context.Answers.RemoveRange(question.Answers);
        _context.Questions.Remove(question);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Question deleted.";
        return RedirectToAction(nameof(Index));
    }

    private bool CanManageQuestion(Question question)
    {
        var session = HttpContext.Session;
        return SessionHelper.IsAdmin(session) ||
            HttpContext.Session.GetInt32(SessionHelper.UserIdKey) == question.UserId;
    }

    private async Task<Dictionary<int, int>> GetReputationsAsync(List<int> userIds)
    {
        var reputations = userIds.ToDictionary(userId => userId, _ => 0);

        var voteScores = await _context.Votes
            .Where(vote => userIds.Contains(vote.Answer!.UserId))
            .GroupBy(vote => vote.Answer!.UserId)
            .Select(group => new
            {
                UserId = group.Key,
                Score = group.Sum(vote => vote.Value == 1 ? 10 : -2)
            })
            .ToListAsync();

        foreach (var voteScore in voteScores)
        {
            reputations[voteScore.UserId] += voteScore.Score;
        }

        var acceptedCounts = await _context.Answers
            .Where(answer => userIds.Contains(answer.UserId) && answer.AcceptedForQuestion != null)
            .GroupBy(answer => answer.UserId)
            .Select(group => new { UserId = group.Key, Count = group.Count() })
            .ToListAsync();

        foreach (var acceptedCount in acceptedCounts)
        {
            reputations[acceptedCount.UserId] += acceptedCount.Count * 15;
        }

        return reputations;
    }
}
