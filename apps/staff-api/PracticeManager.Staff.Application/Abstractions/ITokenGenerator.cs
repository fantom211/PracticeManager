using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Application.Abstractions;

public interface ITokenGenerator
{
    (string Token, DateTimeOffset ExpiresAt) Generate(AppUser user);
}
