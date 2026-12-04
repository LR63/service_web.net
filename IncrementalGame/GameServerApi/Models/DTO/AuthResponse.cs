using System;
using GameServerApi.Models.DTO;
public record AuthResponse(string Token, UserPublic User);