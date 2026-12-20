namespace KampConnect.Camp.Business.Contracts.ClassTypes;

/// <summary>
/// Wie roept de Camp-service aan: organisatie en gebruiker uit het token.
/// <para>IsStaff = leiding of organisatiebeheerder (ziet alle kampen van de organisatie).
/// Anders gaat het om een ouder, die enkel kampen van zijn eigen kinderen ziet.</para>
/// </summary>
public record CampUserContext(int TenantId, Guid UserId, bool IsStaff);
