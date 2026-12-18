using Microsoft.Data.Sqlite;
using GameServerApi.Models;
using GameServerApi.Models.DTO;
using GameServerApi.services;
using GameServerApi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace GameServerApi.Tests;

public class InventoryServiceTests
{
    [Fact]
    public async Task BuyAsync_ShouldDebitMoney_ShouldIncreaseTotalClickValue_ShouldAddItemToInventory()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<BDDContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new BDDContext(options);
        await context.Database.EnsureCreatedAsync();
        
        // Arrange
        var user = new User("Alice","password",UserRole.Admin);
        context.Users.Add(user);
        await context.SaveChangesAsync();
        
        var item = new Item("Cursor", 10, 1, 1);
        var progression = new Progression(user.Id);
        progression.Count = 15;
        
        context.Items.Add(item);
        context.Progressions.Add(progression);
        
        await context.SaveChangesAsync();

        var inventoryService =
            new InventoryService(context, new HttpClient(), new Mock<ILogger<InventoryService>>().Object);
        
        // Act
        var result = await inventoryService.BuyItemAsync(user.Id,item.Id);
        
        // Assert
        Assert.Single(result);
        Assert.Equal(1,result[0].Quantity);
        
        var progressionIdDb = await context.Progressions.FirstOrDefaultAsync(p => p.UserId == user.Id);
        Assert.Equal(5,progressionIdDb!.Count);
        Assert.Equal(1,progressionIdDb!.TotalClickValue);
    }
}