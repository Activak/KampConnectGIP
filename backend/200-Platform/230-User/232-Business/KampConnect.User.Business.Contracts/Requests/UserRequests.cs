namespace KampConnect.User.Business.Contracts.Requests;

/// <summary>
/// Profiel aanmaken voor de ingelogde gebruiker. PhoneNumber is optioneel, in internationaal formaat (bv. +32470123456).
/// </summary>
public record UserCreate(string FirstName, string LastName, string BirthDate, string PreferredLanguage, string? PhoneNumber = null);
