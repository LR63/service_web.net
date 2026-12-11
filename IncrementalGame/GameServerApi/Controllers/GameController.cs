using Microsoft.AspNetCore.Mvc;
using GameServerApi.Models;
using GameServerApi.Services;
using System.Security.Claims;
using GameServerApi.Exceptions;
using Microsoft.AspNetCore.Authorization;
using GameServerApi.Models.DTO;

namespace GameServerApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class GameController(GameService gameService) : ControllerBase
{

    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            throw new GameException("Invalid token", "INVALID_TOKEN", StatusCodes.Status401Unauthorized);
        }
        return userId;
    }

    // GET /api/Game/Progression
    [Authorize]
    [HttpGet("Progression")]
    public async Task<ActionResult> GetProgression()
    {
        var p = await gameService.GetProgressionAsync(GetUserId());
        return Ok(p);
    }

    // GET /api/Game/Initialize
    [Authorize]
    [HttpGet("Initialize")]
    public async Task<ActionResult> Initialize()
    {
        var p = await gameService.InitializeAsync(GetUserId());
        return Ok(p);
    }

    // GET /api/Game/Click
    [Authorize]
    [HttpGet("Click")]
    public async Task<ActionResult> Click()
    {
        var progression = await gameService.ClickAsync(GetUserId());
        return Ok(new
        {
            count = progression.Count,
            multiplier = progression.Multiplier,
            totalClickValue = progression.TotalClickValue
        });
    }

    // GET /api/Game/ResetCost
    [Authorize]
    [HttpGet("ResetCost")]
    public async Task<ActionResult<ResetCostResponse>> GetRestCost()
    {
        var resetCostResponse = await gameService.GetProgressionAsync(GetUserId());
        return Ok(resetCostResponse);
    }

    // POST /api/Game/Reset
    [Authorize]
    [HttpPost("Reset")]
    public async Task<ActionResult<Progression>> Reset()
    {
        var userProgression = await gameService.ResetAsync(GetUserId());
        return Ok(userProgression);
    }

    // GET /api/Game/BestScore
    [Authorize]
    [HttpGet("BestScore")]
    public async Task<ActionResult<BestScoreResponse>> GetBestScore()
    {
        var bestScore = await gameService.GetBestScoreAsync();
        return Ok(bestScore);
    }
}
