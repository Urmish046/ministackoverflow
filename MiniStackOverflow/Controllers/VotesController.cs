using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Data;
using MiniStackOverflow.Helpers;
using MiniStackOverflow.Models;

namespace MiniStackOverflow.Controllers;

public class VotesController : Controller
{
    private readonly AppDbContext _context;

    public VotesController(AppDbContext context)
    {
        _context = context;
    }

    // Add, change, or remove a vote unless the request is from a guest or answer owner.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vote(int answerId, int value)
    {
        var answer = await _context.Answers
            .FirstOrDefaultAsync(item => item.Id == answerId);

        if (answer is null)
        {
            return NotFound();
        }

        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            TempData["VoteMessage"] = "Please log in before voting on an answer.";
            return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
        }

        var userId = HttpContext.Session.GetInt32(SessionHelper.UserIdKey)!.Value;
        if (answer.UserId == userId)
        {
            TempData["VoteMessage"] = "You cannot vote on your own answer.";
            return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
        }

        if (value != 1 && value != -1)
        {
            TempData["VoteMessage"] = "Choose an upvote or downvote.";
            return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
        }

        var existingVote = await _context.Votes
            .FirstOrDefaultAsync(vote => vote.AnswerId == answerId && vote.UserId == userId);

        string message;
        if (existingVote is null)
        {
            _context.Votes.Add(new Vote
            {
                AnswerId = answerId,
                UserId = userId,
                Value = value
            });
            message = value == 1 ? "Your upvote was added." : "Your downvote was added.";
        }
        else if (existingVote.Value == value)
        {
            _context.Votes.Remove(existingVote);
            message = "Your vote was removed.";
        }
        else
        {
            existingVote.Value = value;
            message = value == 1 ? "Your vote was changed to an upvote." : "Your vote was changed to a downvote.";
        }

        await _context.SaveChangesAsync();
        TempData["VoteMessage"] = message;
        return RedirectToAction("Details", "Questions", new { id = answer.QuestionId });
    }
}
