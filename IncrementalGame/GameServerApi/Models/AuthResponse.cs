using System;
using GameServerApi.Models;
public record AuthResponse(string Token, UserPublic User);