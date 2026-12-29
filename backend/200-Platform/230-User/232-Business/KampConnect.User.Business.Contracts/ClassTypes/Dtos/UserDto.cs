using KampConnect.User.Data.Entity.User;

namespace KampConnect.User.Business.Contracts.ClassTypes.Dtos;

public record UserDto(
    Guid UserId,
    Guid? AuthUserId,
    string FirstName,
    string LastName,
    string BirthDate,
    string PreferredLanguage,
    string? PhoneNumber,
    UserStatus Status
);
