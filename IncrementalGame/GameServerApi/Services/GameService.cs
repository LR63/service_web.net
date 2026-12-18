using GameServerApi.Exceptions;
using GameServerApi.Models;
using GameServerApi.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Services;

public class GameService(BDDContext context, ILogger<GameService> logger)
{
    private static int CalculateResetCost(int multiplier)
    {
        const double baseCost = 100.0;
        const double growthFactor = 1.5;
        var cost = baseCost * Math.Pow(growthFactor, multiplier - 1);
        return (int)Math.Floor(cost);
    }

    public async Task<Progression> GetProgressionAsync(int userId)
    {
        var p = await context.Progressions.FirstOrDefaultAsync(p => p.UserId.Equals(userId));
        if (null == p)
        {
            throw new GameException("No progression", "NO_PROGRESSION", StatusCodes.Status400BadRequest);
        }

        return p;
    }

    public async Task<Progression> InitializeAsync(int userId)
    {
        if (null == await context.Users.FindAsync(userId))
        {
            throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);
        }

        var p = await context.Progressions.FirstOrDefaultAsync(p => p.UserId.Equals(userId));
        if (null != p)
        {
            throw new GameException("Progression exists", "PROGRESSION_EXISTS", StatusCodes.Status400BadRequest);
        }

        p = new Progression(userId);
        context.Progressions.Add(p);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            throw new GameException("Échec lors de l'initialisation", "INITIALIZATION_FAILED",
                StatusCodes.Status400BadRequest);
        }
        logger.LogInformation("Successfully initialized progression of user {UserId}", userId);
        return p;
    }

    public async Task<Progression> ClickAsync(int userId)
    {
        var progression = await context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId);
        if (progression == null)
        {
            throw new GameException("No progression", "NO_PROGRESSION", StatusCodes.Status400BadRequest);
        }

        progression.Count += (1 + progression.TotalClickValue) * progression.Multiplier;
        await context.SaveChangesAsync();
        logger.LogDebug("User {User} clicked",userId);
        return progression;
    }

    public async Task<ResetCostResponse> GetRestCostAsync(int userId)
    {
        var userProgression = await context.Progressions.FirstOrDefaultAsync(p => p.UserId.Equals(userId));
        if (null == userProgression)
        {
            throw new GameException("User has no progression", "NO_PROGRESSION", StatusCodes.Status400BadRequest);
        }

        return new ResetCostResponse(GameService.CalculateResetCost(userProgression.Multiplier));
    }

    public async Task<Progression> ResetAsync(int userId)
    {
        var userProgression = await context.Progressions.FirstOrDefaultAsync(p => p.UserId.Equals(userId));
        if (null == userProgression)
        {
            throw new GameException("User has no progression", "NO_PROGRESSION", StatusCodes.Status400BadRequest);
        }

        var resetCost = GameService.CalculateResetCost(userProgression.Multiplier);
        if (userProgression.Count >= resetCost)
        {
            userProgression.BestScore = Math.Max(userProgression.BestScore, userProgression.Count);
            userProgression.Count = 0;
            userProgression.Multiplier += 1;
            userProgression.TotalClickValue = 0;
            List<InventoryEntry> inventaire =
                await context.InventoryEntries.Where(i => i.UserId == userId).ToListAsync();
            foreach (var item in inventaire)
            {
                context.InventoryEntries.Remove(item);
                await context.SaveChangesAsync();
            }

            await context.SaveChangesAsync();
        }
        else
        {
            throw new GameException("Not enough points to reset", "INSUFFICIENT_CLICKS",
                StatusCodes.Status400BadRequest);
        }
        
        logger.LogInformation("Progression of user {userId} successfully reset", userId);
        return userProgression;
    }

    public async Task<BestScoreResponse> GetBestScoreAsync()
    {
        if (!await context.Progressions.AnyAsync())
        {
            throw new GameException("No progressions found", "NO_PROGRESSIONS", StatusCodes.Status404NotFound);
        }

        var bestUser = await context.Progressions.OrderByDescending(p => p.BestScore).FirstAsync();
        var bestScore = bestUser.BestScore;
        return new BestScoreResponse(bestUser.UserId, bestScore);
    }
}