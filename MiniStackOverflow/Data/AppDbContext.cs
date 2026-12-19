using Microsoft.EntityFrameworkCore;
using MiniStackOverflow.Models;

namespace MiniStackOverflow.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<Answer> Answers { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<Vote> Votes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(user => user.Username).HasMaxLength(50).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(user => user.Role).HasMaxLength(20).IsRequired();
            entity.HasIndex(user => user.Username).IsUnique();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.Property(question => question.Title).HasMaxLength(200).IsRequired();
            entity.Property(question => question.Body).HasMaxLength(10000).IsRequired();
            entity.HasOne(question => question.User)
                .WithMany()
                .HasForeignKey(question => question.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(question => question.AcceptedAnswer)
                .WithOne(answer => answer.AcceptedForQuestion)
                .HasForeignKey<Question>(question => question.AcceptedAnswerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Answer>(entity =>
        {
            entity.Property(answer => answer.Body).HasMaxLength(10000).IsRequired();
            entity.HasOne(answer => answer.Question)
                .WithMany(question => question.Answers)
                .HasForeignKey(answer => answer.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(answer => answer.User)
                .WithMany()
                .HasForeignKey(answer => answer.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.Property(comment => comment.Body).HasMaxLength(2000).IsRequired();
            entity.HasOne(comment => comment.Answer)
                .WithMany(answer => answer.Comments)
                .HasForeignKey(comment => comment.AnswerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(comment => comment.User)
                .WithMany()
                .HasForeignKey(comment => comment.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.HasIndex(vote => new { vote.UserId, vote.AnswerId }).IsUnique();
            entity.ToTable(table => table.HasCheckConstraint("CK_Votes_Value", "Value IN (-1, 1)"));
            entity.HasOne(vote => vote.Answer)
                .WithMany(answer => answer.Votes)
                .HasForeignKey(vote => vote.AnswerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(vote => vote.User)
                .WithMany()
                .HasForeignKey(vote => vote.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}