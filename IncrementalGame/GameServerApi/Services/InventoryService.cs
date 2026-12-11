namespace GameServerApi.Services;

using GameServerApi.Models;
using GameServerApi.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

public class InventoryService
{
    private readonly BDDContext _context;
    private readonly HttpClient _httpClient;
    public InventoryService(BDDContext context, HttpClient httpClient)
    {
        _context = context;
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("https://csharp.nouvet.fr/");
    }

    public async Task<List<InventoryEntry>> BuyItemAsync(int userId, int itemId)
    {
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

        if (inv_i == null)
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
}