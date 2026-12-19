using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Data;
using MiniStackOverflow.Helpers;
using MiniStackOverflow.Models;
using MiniStackOverflow.ViewModels;

namespace MiniStackOverflow.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;

    public AccountController(AppDbContext context)
    {
        _context = context;
    }

    // Display the registration form.
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // Validate registration details and save a new user with a hashed password.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        model.Username = model.Username?.Trim() ?? "";
        model.Email = model.Email?.Trim() ?? "";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _context.Users.AnyAsync(user => user.Username == model.Username))
        {
            ModelState.AddModelError(nameof(model.Username), "That username is already in use.");
        }

        if (await _context.Users.AnyAsync(user => user.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "That email is already in use.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new User
        {
            Username = model.Username,
            Email = model.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
            Role = "User"
        };

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "That username or email is already in use.");
            return View(model);
        }

        TempData["Message"] = "Registration successful. Please log in.";
        return RedirectToAction(nameof(Login));
    }

    // Display the login form.
    [HttpGet]
    public IActionResult Login()
    {
        if (SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Index", "Questions");
        }

        return View();
    }

    // Check credentials and store the user's identity in session.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var username = model.Username.Trim();
        var user = await _context.Users.SingleOrDefaultAsync(existingUser => existingUser.Username == username);

        if (user is null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Username or password is incorrect.");
            return View(model);
        }

        SessionHelper.SignIn(HttpContext.Session, user);
        return RedirectToAction("Index", "Questions");
    }

    // Display a confirmation page before ending the current session.
    [HttpGet]
    public IActionResult Logout()
    {
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction(nameof(Login));
        }

        return View();
    }

    // Clear the current session and return to the questions list.
    [HttpPost]
    [ActionName("Logout")]
    [ValidateAntiForgeryToken]
    public IActionResult LogoutPost()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Questions");
    }

    // Show a public profile with the user's questions, answers, and reputation.
    [HttpGet]
    public async Task<IActionResult> Profile(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(item => item.Id == id);
        if (user is null)
        {
            return NotFound();
        }

        var upvotes = await _context.Votes
            .CountAsync(vote => vote.Value == 1 && vote.Answer!.UserId == id);
        var downvotes = await _context.Votes
            .CountAsync(vote => vote.Value == -1 && vote.Answer!.UserId == id);
        var acceptedAnswers = await _context.Answers
            .CountAsync(answer => answer.UserId == id && answer.AcceptedForQuestion != null);
        var questions = await _context.Questions
            .Where(question => question.UserId == id)
            .OrderByDescending(question => question.CreatedAt)
            .ToListAsync();
        var answers = await _context.Answers
            .Include(answer => answer.Question)
            .Where(answer => answer.UserId == id)
            .OrderByDescending(answer => answer.CreatedAt)
            .ToListAsync();

        var model = new UserProfileViewModel
        {
            User = user,
            Reputation = upvotes * 10 - downvotes * 2 + acceptedAnswers * 15,
            Questions = questions,
            Answers = answers
        };

        return View(model);
    }

}
