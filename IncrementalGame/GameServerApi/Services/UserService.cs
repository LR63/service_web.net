using Microsoft.AspNetCore.Identity;
using GameServerApi.Models;
using GameServerApi.Services;

namespace GameServerApi.services;

public class UserService (BDDContext context, PasswordHasher<User> hasher, JwtService _jwtService)
{
    
}