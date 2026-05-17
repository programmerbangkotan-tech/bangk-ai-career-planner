using bangko_ai_career_planner.Models;
using Microsoft.EntityFrameworkCore;

namespace bangko_ai_career_planner.Services;

public class CareerPlanService : ICareerPlanService
{
    private readonly AppDbContext _db;

    public CareerPlanService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<User> EnsureUserAsync(string clerkUserId, string username, string email)
    {
        // Prefer matching user by Clerk ID, then fall back to email if available.
        var user = await _db.Users.FirstOrDefaultAsync(u => u.ClerkId == clerkUserId);
        if (user is not null)
            return user;

        if (!string.IsNullOrWhiteSpace(email))
        {
            user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is not null)
            {
                if (string.IsNullOrWhiteSpace(user.ClerkId))
                {
                    user.ClerkId = clerkUserId;
                    _db.Users.Update(user);
                    await _db.SaveChangesAsync();
                }

                return user;
            }
        }

        user = new User
        {
            ClerkId = clerkUserId,
            Username = username,
            Email = email,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<CareerPlan> SavePlanAsync(CareerPlan plan)
    {
        if (plan.Id != 0)
        {
            // 🔹 SKENARIO UPDATE: Jika ID bukan 0, beri tahu EF Core untuk mengupdate entitas ini
            _db.CareerPlans.Update(plan);
        }
        else
        {
            // 🔹 SKENARIO INSERT: Jika ID adalah 0, biarkan SQL Server generate ID baru (Identity)
            _db.CareerPlans.Add(plan);
        }

        await _db.SaveChangesAsync();
        return plan;
    }

    public async Task<List<CareerPlan>> GetUserPlansAsync(int userId)
    {
        return await _db.CareerPlans
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<CareerPlan?> GetPlanByIdAsync(int planId)
    {
        return await _db.CareerPlans
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == planId);
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetUserByClerkIdAsync(string clerkUserId)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.ClerkId == clerkUserId);
    }
}