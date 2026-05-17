using System.ComponentModel.DataAnnotations;

namespace bangko_ai_career_planner.Models;

public class User
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string? ClerkId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CareerPlan> CareerPlans { get; set; } = new();
}