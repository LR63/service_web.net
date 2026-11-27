using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GameServerApi.Models;
using Microsoft.EntityFrameworkCore;


namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class InventoryController(BDDContext context) : ControllerBase
{

    // GET /api/Inventory/Items
    [HttpGet("Items")]
    public async Task<ActionResult> GetItems()
    {
        var items = await context.Items.ToListAsync();
        if (items.Count == 0)
        {
            return NotFound(new ErrorResponse("No items", "NO_ITEMS"));
        }

        return Ok(items);
    }

    // GET /api/Inventory/UserInventory/{userId}
    [HttpGet("UserInventory/{userId:int}")]
    public async Task<ActionResult> GetInventory(int userId)
    {
        if (null == await context.Users.FindAsync(userId))
        {
            return NotFound(new ErrorResponse("User not found", "USER_NOT_FOUND"));
        }

        var p = await context.InventoryEntries.Where(p => p.UserId == userId).ToListAsync();
        if (null == p)
        {
            return NotFound(new ErrorResponse("No inventory found", "NO_INVENTORY"));
        }

        return Ok(p);
    }
}
