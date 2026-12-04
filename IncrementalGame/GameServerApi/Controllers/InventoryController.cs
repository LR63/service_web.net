using GameServerApi.Models;
using GameServerApi.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GameServerApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class InventoryController : ControllerBase
{
    private readonly BDDContext _context;
    private readonly HttpClient _httpClient;
    public InventoryController(BDDContext context, HttpClient client)
    {
        this._context = context;
        _httpClient = client;
        
        _httpClient.BaseAddress = new Uri("https://csharp.nouvet.fr/");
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


    // POST /api/Inventory/Buy/{itemId}
    [Authorize]
    [HttpPost("Buy/{itemId:int}")]
    public async Task<ActionResult<List<InventoryEntry>>> Buy(int itemId)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        var u = await _context.Users.FindAsync(userId);
        if (u == null)
        {
            return NotFound(new ErrorResponse("User not found", "USER_NOT_FOUND"));
        }

        var i = await _context.Items.FindAsync(itemId);
        if (i == null)
        {
            return NotFound(new ErrorResponse("Item not found", "ITEM_NOT_FOUND"));
        }

        var p = await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId);
        if (p == null)
        {
            return BadRequest(new ErrorResponse("No Progression", "NO_PROGRESSION"));
        }

        if (p.Count < i.Price)
        {
            return BadRequest(new ErrorResponse("Ptdrrr, t'es trop pauvre", "NOT_ENOUGH_MONEY"));
        }

        var inv_i = await _context.InventoryEntries.FirstOrDefaultAsync(inv_i => inv_i.UserId.Equals(userId) && inv_i.ItemId.Equals(itemId));
        if (inv_i != null && inv_i.Quantity + 1 > i.MaxQuantity)
        {
            return BadRequest(new ErrorResponse("Inventory full", "INVENTORY_FULL"));
        }

        if(inv_i == null)
        {
            InventoryEntry inv_ent = new InventoryEntry(userId, itemId, 1);
            _context.InventoryEntries.Add(inv_ent);
        }
        else
        {
            inv_i.Quantity += 1;
        }

        p.Count -= i.Price;
        p.TotalClickValue += i.ClickValue;

        await _context.SaveChangesAsync();

        return Ok(await _context.InventoryEntries.Where(inv => inv.UserId.Equals(userId)).ToListAsync());
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("Seed")]
    public async Task<ActionResult> Seed()
    {
        // Get items.json
        var response = await _httpClient.GetAsync("front4/items.json");
        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (Exception)
        {
            return BadRequest(new ErrorResponse("Seed failed","SEED_FAILED"));
        }
        var list = await response.Content.ReadFromJsonAsync<List<Item>>();
        if (list == null) return BadRequest(new ErrorResponse("Seed failed","SEED_FAILED"));
        
        // Empty Items and InventoryEntries
        await _context.InventoryEntries.ExecuteDeleteAsync();
        await _context.Items.ExecuteDeleteAsync();

        foreach (var p in _context.Progressions)
        {
            p.TotalClickValue = 0;
        }
        
        await _context.AddRangeAsync(list);

        await _context.SaveChangesAsync();
        
        return Ok(true);
    }

    // GET /api/Inventory/Items
    [AllowAnonymous]
    [HttpGet("Items")]
    public async Task<ActionResult> GetItems()
    {
        var items = await _context.Items.ToListAsync();
        if (items.Count == 0)
        {
            return NotFound(new ErrorResponse("No items", "NO_ITEMS"));
        }

        return Ok(items);
    }

    // GET /api/Inventory/UserInventory
    [Authorize]
    [HttpGet("UserInventory")]
    public async Task<ActionResult> GetInventory()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized(new ErrorResponse("Unauthorized", "UNAUTHORIZED"));
        }
        if (null == await _context.Users.FindAsync(userId))
        {
            return NotFound(new ErrorResponse("User not found", "USER_NOT_FOUND"));
        }

        var p = await _context.InventoryEntries.Where(p => p.UserId == userId).ToListAsync();
        if (null == p)
        {
            return NotFound(new ErrorResponse("No inventory found", "NO_INVENTORY"));
        }

        return Ok(p);
    }
}
