namespace GameServerApi.Services;

using System.Security.Claims;
using GameServerApi.Exceptions;
using GameServerApi.Models;
using GameServerApi.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            throw new GameException("Unauthorized", "UNAUTHORIZED", StatusCodes.Status401Unauthorized);
        }
        var u = await _context.Users.FindAsync(userId);
        if (u == null)
        {
            throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);
        }

        var i = await _context.Items.FindAsync(itemId);
        if (i == null)
        {
            throw new GameException("Item not found", "ITEM_NOT_FOUND", StatusCodes.Status404NotFound);
        }

        var p = await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId);
        if (p == null)
        {
            throw new GameException("No Progression", "NO_PROGRESSION", StatusCodes.Status400BadRequest);
        }

        if (p.Count < i.Price)
        {
            throw new GameException("Ptdrrr, t'es trop pauvre", "NOT_ENOUGH_MONEY", StatusCodes.Status400BadRequest);
        }

        var inv_i = await _context.InventoryEntries.FirstOrDefaultAsync(inv_i => inv_i.UserId.Equals(userId) && inv_i.ItemId.Equals(itemId));
        if (inv_i != null && inv_i.Quantity + 1 > i.MaxQuantity)
        {
            throw new GameException("Inventory full", "INVENTORY_FULL", StatusCodes.Status400BadRequest);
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

        return await _context.InventoryEntries.Where(inv => inv.UserId.Equals(userId)).ToListAsync();
    }

    public async Task<bool> SeedAsync()
    {
        // Get items.json
        var response = await _httpClient.GetAsync("front4/items.json");
        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (Exception)
        {
            throw new GameException("Seed failed", "SEED_FAILED", StatusCodes.Status400BadRequest);
        }
        var list = await response.Content.ReadFromJsonAsync<List<Item>>();
        if (list == null) throw new GameException("Seed failed", "SEED_FAILED", StatusCodes.Status400BadRequest);

        // Empty Items and InventoryEntries
        await _context.InventoryEntries.ExecuteDeleteAsync();
        await _context.Items.ExecuteDeleteAsync();

        foreach (var p in _context.Progressions)
        {
            p.TotalClickValue = 0;
        }

        await _context.AddRangeAsync(list);

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<List<Item>> GetItemsAsync()
    {
        var items = await _context.Items.ToListAsync();
        if (items.Count == 0)
        {
            throw new GameException("No items", "NO_ITEMS", StatusCodes.Status404NotFound);
        }

        return items;
    }

    public async Task<ActionResult> GetInventory()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            throw new GameException("Unauthorized", "UNAUTHORIZED", StatusCodes.Status401Unauthorized);
        }
        if (null == await _context.Users.FindAsync(userId))
        {
            throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);
        }

        var p = await _context.InventoryEntries.Where(p => p.UserId == userId).ToListAsync();
        if (null == p)
        {
            throw new GameException("No inventory found", "NO_INVENTORY", StatusCodes.Status404NotFound);
        }

        return p;
    }
}