using Microsoft.AspNetCore.Identity;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Application.Auth;

public sealed class PasswordService
{
    private readonly PasswordHasher<AppUser> _hasher = new();

    public string Hash(AppUser user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(AppUser user, string password, string hash)
        => _hasher.VerifyHashedPassword(user, hash, password) == PasswordVerificationResult.Success;

    public static void ValidatePolicy(string password)
    {
        if (password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw Errors.BadRequest("Пароль должен содержать минимум 8 символов, букву и цифру");
    }
}
