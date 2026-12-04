using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using GameServerApi.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using GameServerApi.Models.DTO;

namespace GameServerApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class GameController(BDDContext context) : ControllerBase
{
    private static int CalculateResetCost(int multiplier)
    {
        const double baseCost = 100.0;
        const double growthFactor = 1.5;
        var cost = baseCost * Math.Pow(growthFactor, multiplier - 1);
        return (int)Math.Floor(cost);
    }

    private int? GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return null;
        }
        return userId;
    }

    // GET /api/Game/Progression
    [Authorize]
    [HttpGet("Progression")]
    public async Task<ActionResult> GetProgression()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        var p = await context.Progressions.FirstOrDefaultAsync(p=>p.UserId.Equals(userId));
        if (null == p)
        {
            return BadRequest(new ErrorResponse("No progression", "NO_PROGRESSION"));
        }

        return Ok(p);
    }

    // GET /api/Game/Initialize
    [Authorize]
    [HttpGet("Initialize")]
    public async Task<ActionResult> Initialize()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        if (null == await context.Users.FindAsync(userId))
        {
            return NotFound(new ErrorResponse("User not found", "USER_NOT_FOUND"));
        }
        
        var p = await context.Progressions.FirstOrDefaultAsync(p=>p.UserId.Equals(userId));
        if (null != p)
        {
            return BadRequest(new ErrorResponse("Progression exists", "PROGRESSION_EXISTS"));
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
            return BadRequest(new ErrorResponse("Échec lors de l'initialisation", "INITIALIZATION_FAILED"));
        }

        return Ok(p);
    }

    // GET /api/Game/Click
    [Authorize]
    [HttpGet("Click")]
    public async Task<ActionResult> Click()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        if (null == await context.Users.FindAsync(userId))
        {
            return NotFound(new ErrorResponse("User not found", "USER_NOT_FOUND"));
        }
        
        var p = await context.Progressions.FirstOrDefaultAsync(p=>p.UserId.Equals(userId));
        if (null == p)
        {
            return BadRequest(new ErrorResponse("No progression", "NO_PROGRESSION"));
        }

        p.Count += (1 + p.TotalClickValue) * p.Multiplier;
        await context.SaveChangesAsync();
        return Ok(new ClickResponse(p.Count,p.Multiplier, p.TotalClickValue));
    }

    // GET /api/Game/ResetCost
    [Authorize]
    [HttpGet("ResetCost")]
    public async Task<ActionResult<ResetCostResponse>> GetRestCost()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        var userProgression = await context.Progressions.FirstOrDefaultAsync(p => p.UserId.Equals(userId));
        if (null == userProgression)
        {
            return BadRequest(new ErrorResponse("User has no progression", "NO_PROGRESSION"));
        }
        return Ok(new ResetCostResponse(CalculateResetCost(userProgression.Multiplier)));
    }

    // POST /api/Game/Reset
    [Authorize]
    [HttpPost("Reset")]
    public async Task<ActionResult<Progression>> Reset()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        var userProgression = await context.Progressions.FirstOrDefaultAsync(p => p.UserId.Equals(userId));
        if (null == userProgression)
        {
            return BadRequest(new ErrorResponse("User has no progression", "NO_PROGRESSION"));
        }
        var resetCost = CalculateResetCost(userProgression.Multiplier);
        if (userProgression.Count >= resetCost)
        {
            userProgression.BestScore = Math.Max(userProgression.BestScore, userProgression.Count);
            userProgression.Count = 0;
            userProgression.Multiplier += 1;
            userProgression.TotalClickValue = 0;
            List<InventoryEntry> inventaire = await context.InventoryEntries.Where(i => i.UserId == userId).ToListAsync();
            foreach (var item in inventaire)
            {
                context.InventoryEntries.Remove(item);
                await context.SaveChangesAsync();
            }
            await context.SaveChangesAsync();
        }
        else
        {
            return BadRequest(new ErrorResponse("Not enough points to reset", "INSUFFICIENT_CLICKS"));
        }
        return Ok(userProgression);
    }

    // GET /api/Game/BestScore
    [Authorize]
    [HttpGet("BestScore")]
    public async Task<ActionResult<BestScoreResponse>> GetBestScore()
    {
        if (!await context.Progressions.AnyAsync())
        {
            return NotFound(new ErrorResponse("No progressions found", "NO_PROGRESSIONS"));
        }
        var bestUser = await context.Progressions.OrderByDescending(p => p.BestScore).FirstAsync();
        var bestScore = bestUser.BestScore;
        return Ok(new BestScoreResponse(bestUser.UserId, bestScore));
    }
}
