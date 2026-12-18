using GameServerApi.Exceptions;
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

public class UserServiceTests
{
    [Fact]
    public async Task RegisterAsync_ShouldCreateUser_WhenValidData()
    {
        // 1. ARRANGE

        // Une base en mémoire, avec un nom unique : chaque test part d'une base vide.
        var options = new DbContextOptionsBuilder<BDDContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new BDDContext(options);

        var passwordHasher = new PasswordHasher<User>();

        // JwtService n'est pas une interface : on utilise le vrai,
        // avec une configuration simulée qui fournit la clé.
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["JWTKey"]).Returns("UneCleSecreteTresLonguePourLesTests123456789");
        var jwtService = new JwtService(configMock.Object);

        var loggerMock = new Mock<ILogger<UserService>>();

        var userService = new UserService(context, passwordHasher, jwtService, loggerMock.Object);

        var userPass = new UserPass { Username = "TestUser", Password = "Password123!" };

        // 2. ACT
        var result = await userService.RegisterAsync(userPass);

        // 3. ASSERT
        Assert.NotNull(result.Token);
        Assert.Equal("TestUser", result.User.Pseudo);

        var userInDb = await context.Users.FirstOrDefaultAsync(u => u.Username == "TestUser");
        Assert.NotNull(userInDb);
        Assert.Equal(UserRole.Admin, userInDb.Role); // Le premier utilisateur est Admin
    }

    [Fact]
    public async Task WrongPassword_ShouldThrowGameException()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<BDDContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new BDDContext(options);

        var passwordHasher = new PasswordHasher<User>();
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["JWTKey"]).Returns("UneCleSecreteTresLonguePourLesTests123456789");
        var jwtService = new JwtService(configMock.Object);
        var loggerMock = new Mock<ILogger<UserService>>();

        var userService = new UserService(context, passwordHasher, jwtService, loggerMock.Object);

        var userPass = new UserPass { Username = "TestUser2", Password = "Password123!" };
        var wrongPassword = new UserPass { Username = "TestUser2", Password = "WrongPassword!" };

        // Act
        var result = await userService.RegisterAsync(userPass);

        // Assert
        var exception = await Assert.ThrowsAsync<GameException>(() => userService.LoginAsync(wrongPassword));
        Assert.Equal("INVALID_PASSWORD", exception.Code);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsUsernameExists_WhenAlreadyExists()
    {
        // 1. ARRANGE

        // Une base en mémoire, avec un nom unique : chaque test part d'une base vide.
        var options = new DbContextOptionsBuilder<BDDContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new BDDContext(options);

        var passwordHasher = new PasswordHasher<User>();

        // JwtService n'est pas une interface : on utilise le vrai,
        // avec une configuration simulée qui fournit la clé.
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["JWTKey"]).Returns("UneCleSecreteTresLonguePourLesTests123456789");
        var jwtService = new JwtService(configMock.Object);

        var loggerMock = new Mock<ILogger<UserService>>();

        var userService = new UserService(context, passwordHasher, jwtService, loggerMock.Object);

        var userPass = new UserPass { Username = "TestUser", Password = "Password123!" };

        var result = await userService.RegisterAsync(userPass);

        // 2. ACT
        var exception = await Assert.ThrowsAsync<GameException>(() => userService.RegisterAsync(userPass));
        
        // 3. ASSERT
        
        Assert.Equal("USERNAME_EXISTS", exception.Code);
    }
}
