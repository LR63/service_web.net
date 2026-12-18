using GameServerApi.Exceptions;
using GameServerApi.Models;
using GameServerApi.Models.DTO;
using GameServerApi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.services;

public class UserService(
    BDDContext context,
    PasswordHasher<User> hasher,
    JwtService _jwtService,
    ILogger<UserService> logger)
{
    public async Task<UserPublic> GetUserAsync(int id)
    {
        var u = await context.Users.FindAsync(id);

        if (null != u)
        {
            return new UserPublic(u);
        }

        throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);
    }

    public async Task<List<UserPublic>> GetAllAsync()
    {
        return await context.Users.Select(u => new UserPublic(u)).ToListAsync();
    }


    public async Task<AuthResponse> RegisterAsync(UserPass userPass)
    {
        var userfound = await context.Users.FirstOrDefaultAsync(u => userPass.Username.Equals(u.Username));

        if (null == userfound)
        {
            User user = new(userPass.Username);

            if (!await context.Users.Where(u => UserRole.Admin == u.Role).AnyAsync())
                user.Role = UserRole.Admin;
            user.Password = hasher.HashPassword(user, userPass.Password);
            context.Users.Add(user);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                throw new GameException("Échec lors de l'inscription", "REGISTRATION_FAILED",
                    StatusCodes.Status404NotFound);
            }

            string token = _jwtService.GenerateToken(user);
            logger.LogInformation("User {Username} successfully registered with role {Role}",user.Username, user.Role);
            return new AuthResponse(token, new UserPublic(user));
        }

        throw new GameException("Nom d'utilisateur déjà pris", "USERNAME_EXISTS", StatusCodes.Status400BadRequest);
    }

    public async Task<AuthResponse> LoginAsync(UserPass userPass)
    {
        User? user = await context.Users.FirstOrDefaultAsync(x => x.Username.Equals(userPass.Username));

        if (null != user)
        {
            var result = hasher.VerifyHashedPassword(user, user.Password, userPass.Password);
            if (result != PasswordVerificationResult.Failed)
            {
                string token = _jwtService.GenerateToken(user);
                logger.LogInformation("User {Username} successfully logged in", user.Username);
                return new AuthResponse(token, new UserPublic(user));
            }

            throw new GameException("Incorrect password", "INVALID_PASSWORD", StatusCodes.Status401Unauthorized);
        }

        throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);
    }

    public async Task<UserPublic> UpdateAsync(int id, UserUpdate update)
    {
        User? u = await context.Users.FindAsync(id);

        if (null != u)
        {
            u.Username = update.Username;
            u.Role = update.Role;

            if (!string.IsNullOrWhiteSpace(update.Password))
                u.Password = hasher.HashPassword(u, update.Password);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new GameException("Concurrency error", "CONCURRENCY_ERROR", StatusCodes.Status409Conflict);
            }
            logger.LogInformation("User {Username} successfully updated with role {Role}", update.Username, update.Role);
            return new UserPublic(u);
        }

        throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        User? u = await context.Users.FindAsync(id);
        if (null == u)
            throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);

        context.Users.Remove(u);
        await context.SaveChangesAsync();

        Progression? uprog = await context.Progressions.FirstOrDefaultAsync(p => id == p.UserId);
        InventoryEntry? uinv = await context.InventoryEntries.FirstOrDefaultAsync(p => id == p.UserId);

        if (null != uprog)
        {
            context.Progressions.Remove(uprog);
            await context.SaveChangesAsync();
        }

        if (null != uinv)
        {
            context.InventoryEntries.Remove(uinv);
            await context.SaveChangesAsync();
        }
        logger.LogInformation("User {Username} successfully deleted", u.Username);
        return true;
    }

    public async Task<List<UserPublic>> AllAdminAsync()
    {
        return await context.Users.Where(u => UserRole.Admin == u.Role).Select(u => new UserPublic(u)).ToListAsync();
    }

    public async Task<List<UserPublic>> SearchAsync(string name)
    {
        return await context.Users.Where(u => u.Username.Contains(name)).Select(u => new UserPublic(u)).ToListAsync();
    }
}