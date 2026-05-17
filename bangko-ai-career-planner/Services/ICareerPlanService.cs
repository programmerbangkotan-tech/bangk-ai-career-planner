using bangko_ai_career_planner.Models;

namespace bangko_ai_career_planner.Services;

/// <summary>
/// Business logic for managing career plans and user data.
/// </summary>
public interface ICareerPlanService
{
    /// <summary>Find or create a user by Clerk ID, username, and email.</summary>
    Task<User> EnsureUserAsync(string clerkUserId, string username, string email);

    /// <summary>Save a new career plan record.</summary>
    Task<CareerPlan> SavePlanAsync(CareerPlan plan);

    /// <summary>Get all plans for a user.</summary>
    Task<List<CareerPlan>> GetUserPlansAsync(int userId);

    /// <summary>Get a single plan by ID.</summary>
    Task<CareerPlan?> GetPlanByIdAsync(int planId);

    /// <summary>Find a user by email address.</summary>
    Task<User?> GetUserByEmailAsync(string email);

    /// <summary>Find a user by Clerk ID.</summary>
    Task<User?> GetUserByClerkIdAsync(string clerkUserId);
}