using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Data;
using MiniStackOverflow.Helpers;
using MiniStackOverflow.Models;

namespace MiniStackOverflow.Controllers;

public class AnswersController : Controller
{
    private readonly AppDbContext _context;

    public AnswersController(AppDbContext context)
    {
        _context = context;
    }

    // Validate and save an answer from a signed-in user who does not own the question.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int questionId, [Bind("Body")] Answer answer)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        var question = await _context.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == questionId);
        if (question is null)
        {
            return NotFound();
        }

        var userId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey)!.Value;
        if (question.UserId == userId)
        {
            TempData["AnswerError"] = "You cannot answer your own question.";
            return RedirectToAction("Details", "Questions", new { id = questionId });
        }

        if (!ModelState.IsValid)
        {
            TempData["AnswerError"] = "Enter an answer before posting.";
            return RedirectToAction("Details", "Questions", new { id = questionId });
        }

        answer.QuestionId = questionId;
        answer.UserId = userId;
        answer.CreatedAt = DateTime.Now;
        _context.Answers.Add(answer);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Answer posted.";
        return RedirectToAction("Details", "Questions", new { id = questionId });
    }

    // Delete an answer and its comments/votes when its owner or an Admin requests it.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        var answer = await _context.Answers
            .Include(item => item.Comments)
            .Include(item => item.Votes)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (answer is null)
        {
            return NotFound();
        }

        var userId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey);
        if (answer.UserId != userId && !SessionHelper.IsAdmin(HttpContext.Session))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var questionId = answer.QuestionId;
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var acceptedQuestion = await _context.Questions
            .FirstOrDefaultAsync(question => question.AcceptedAnswerId == answer.Id);
        if (acceptedQuestion is not null)
        {
            acceptedQuestion.AcceptedAnswerId = null;
            await _context.SaveChangesAsync();
        }

        _context.Comments.RemoveRange(answer.Comments);
        _context.Votes.RemoveRange(answer.Votes);
        _context.Answers.Remove(answer);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Answer deleted.";
        return RedirectToAction("Details", "Questions", new { id = questionId });
    }

    // Accept or unaccept an answer when requested by the question owner.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int answerId)
    {
        var answer = await _context.Answers.FirstOrDefaultAsync(item => item.Id == answerId);
        if (answer is null)
        {
            return NotFound();
        }

        var question = await _context.Questions.FirstOrDefaultAsync(item => item.Id == answer.QuestionId);
        if (question is null)
        {
            return NotFound();
        }

        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            TempData["AnswerActionMessage"] = "Please log in to accept an answer.";
            return RedirectToAction("Details", "Questions", new { id = question.Id });
        }

        var userId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey);
        if (question.UserId != userId)
        {
            TempData["AnswerActionMessage"] = "Only the question owner can accept an answer.";
            return RedirectToAction("Details", "Questions", new { id = question.Id });
        }

        if (question.AcceptedAnswerId == answer.Id)
        {
            question.AcceptedAnswerId = null;
            TempData["Message"] = "Accepted answer removed.";
        }
        else
        {
            question.AcceptedAnswerId = answer.Id;
            TempData["Message"] = "Answer accepted.";
        }

        await _context.SaveChangesAsync();
        return RedirectToAction("Details", "Questions", new { id = question.Id });
    }
}
