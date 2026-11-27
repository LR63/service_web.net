using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GameServerApi.Models;
using Microsoft.EntityFrameworkCore;


namespace GameServerApi.Controllers;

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
    
    
    [HttpGet("Seed")]
    public async Task<ActionResult> Seed()
    {
        // Get items.json
        var response = await _httpClient.GetAsync("front4/items.json");
        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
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

    // GET /api/Inventory/UserInventory/{userId}
    [HttpGet("UserInventory/{userId:int}")]
    public async Task<ActionResult> GetInventory(int userId)
    {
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
