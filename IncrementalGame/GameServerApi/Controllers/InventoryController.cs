using GameServerApi.Models;
using GameServerApi.Models.DTO;
using GameServerApi.Services;
using GameServerApi.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GameServerApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class InventoryController(InventoryService inventoryService) : ControllerBase
{
    private readonly InventoryService _inventoryService = inventoryService;

    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            throw new GameException("Invalid token", "INVALID_TOKEN", StatusCodes.Status401Unauthorized);
        }
        return userId;
    }

    // POST /api/Inventory/Buy/{itemId}
    [Authorize]
    [HttpPost("Buy/{itemId:int}")]
    public async Task<ActionResult<List<InventoryEntry>>> Buy(int itemId)
    {
        List<InventoryEntry> inventory = await _inventoryService.BuyItemAsync(GetUserId(), itemId);
        return Ok(inventory);
    }


    [Authorize(Roles = "Admin")]
    [HttpPost("Seed")]
    public async Task<ActionResult> Seed()
    {
        var p = await _inventoryService.SeedAsync();
        return Ok(p);
    }

    // GET /api/Inventory/Items
    [AllowAnonymous]
    [HttpGet("Items")]
    public async Task<ActionResult> GetItems()
    {
        var items = await _inventoryService.GetItemsAsync();
        return Ok(items);
    }

    // GET /api/Inventory/UserInventory
    [Authorize]
    [HttpGet("UserInventory")]
    public async Task<ActionResult> GetInventory()
    {
        var inventory = await _inventoryService.GetInventoryAsync(GetUserId());
        return Ok(inventory);
    }
}
