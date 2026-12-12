using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public static class RefreshTokenData
{
    public static List<RefreshToken> Tokens { get; } = new();

    public static RefreshToken? Find(string token)
    {
        return Tokens.FirstOrDefault(item => item.Token == token);
    }

    public static void RevokeAllForUser(int userId)
    {
        foreach (var token in Tokens.Where(item => item.UserId == userId))
        {
            token.RevokedUtc ??= DateTime.UtcNow;
        }
    }
}
