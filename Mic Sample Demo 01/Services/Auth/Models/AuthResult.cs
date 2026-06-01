namespace Mic_Sample_Demo_01.Services.Auth.Models;

public sealed record AuthResult(
    bool Succeeded,
    AuthSession? Session,
    string? ErrorMessage)
{
    public static AuthResult Success(AuthSession session)
    {
        return new AuthResult(true, session, null);
    }

    public static AuthResult Failure(string errorMessage)
    {
        return new AuthResult(false, null, errorMessage);
    }
}
