using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Data;
using MiniStackOverflow.Helpers;
using MiniStackOverflow.Models;

namespace MiniStackOverflow.Controllers;

public class CommentsController : Controller
{
    private readonly AppDbContext _context;

    public CommentsController(AppDbContext context)
    {
        _context = context;
    }

    // Validate and save a comment from a signed-in user.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int answerId, [Bind("Body")] Comment comment)
    {
        var answer = await _context.Answers.FirstOrDefaultAsync(item => item.Id == answerId);
        if (answer is null)
        {
            return NotFound();
        }

        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            TempData["CommentMessage"] = "Please log in to add a comment.";
            return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
        }

        if (!ModelState.IsValid)
        {
            TempData[$"CommentError_{answerId}"] = "A comment is required and must be 300 characters or fewer.";
            return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
        }

        comment.AnswerId = answerId;
        comment.UserId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey)!.Value;
        comment.CreatedAt = DateTime.Now;
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Comment added.";
        return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
    }

    // Delete a comment when requested by its owner or an Admin.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var comment = await _context.Comments
            .Include(item => item.Answer)
                .ThenInclude(answer => answer!.Question)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (comment is null || comment.Answer?.Question is null)
        {
            return NotFound();
        }

        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            TempData["CommentMessage"] = "Please log in to delete comments.";
            return RedirectToAction("Details", "Questions", new { id = comment.Answer.Question.Id });
        }

        var userId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey);
        if (comment.UserId != userId && !SessionHelper.IsAdmin(HttpContext.Session))
        {
            TempData["CommentMessage"] = "You can delete only your own comments.";
            return RedirectToAction("Details", "Questions", new { id = comment.Answer.Question.Id });
        }

        var questionId = comment.Answer.Question.Id;
        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Comment deleted.";
        return RedirectToAction("Details", "Questions", new { id = questionId });
    }
}
