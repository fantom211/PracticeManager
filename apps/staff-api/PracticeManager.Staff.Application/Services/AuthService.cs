using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Auth;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly PasswordService _passwords;
    private readonly ITokenGenerator _tokens;
    private readonly ICurrentUser _current;
    private readonly TimeProvider _clock;

    public AuthService(IAppDbContext db, PasswordService passwords, ITokenGenerator tokens, ICurrentUser current, TimeProvider clock)
    {
        _db = db;
        _passwords = passwords;
        _tokens = tokens;
        _current = current;
        _clock = clock;
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken)
                   ?? throw Errors.Unprocessable("Неверный email или пароль");
        if (!user.IsActive) throw Errors.Forbidden("Учётная запись отключена");
        if (!_passwords.Verify(user, password, user.PasswordHash))
            throw Errors.Unprocessable("Неверный email или пароль");

        user.LastLoginAt = _clock.GetUtcNow();
        await _db.SaveChangesAsync(cancellationToken);
        var (token, expires) = _tokens.Generate(user);
        return new LoginResult(token, "Bearer", expires, Profile(user));
    }

    public async Task<object> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var id = _current.UserId ?? throw Errors.Forbidden("Требуется авторизация");
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
                   ?? throw Errors.Forbidden("Пользователь не найден");
        return Profile(user);
    }

    public async Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var id = _current.UserId ?? throw Errors.Forbidden("Требуется авторизация");
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
                   ?? throw Errors.Forbidden("Пользователь не найден");
        if (!_passwords.Verify(user, currentPassword, user.PasswordHash))
            throw Errors.Unprocessable("Текущий пароль указан неверно");
        PasswordService.ValidatePolicy(newPassword);
        user.PasswordHash = _passwords.Hash(user, newPassword);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static object Profile(AppUser user) => new
    {
        id = user.Id,
        email = user.Email,
        displayName = user.DisplayName,
        role = user.Role.ToString(),
        teacherId = user.TeacherId
    };
}
