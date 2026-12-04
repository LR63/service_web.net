namespace GameServerApi.Services;

public class JwtService
{
    private readonly string _jwtKey;
    public JwtService(IConfiguration configuration)
    {
        _jwtKey = configuration["JWTKey"];
    }
}
