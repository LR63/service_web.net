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
        var items = await context.InventoryEntries.ToListAsync();
        if (items.Count == 0)
        {
            return NotFound(new ErrorResponse("No items", "NO_ITEMS"));
        }

        return Ok(items);
    }
}
