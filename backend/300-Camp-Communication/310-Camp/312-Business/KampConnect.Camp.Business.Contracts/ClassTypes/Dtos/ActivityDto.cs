namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

public record ActivityDto(
    Guid ActivityId,
    string Title,
    string? Description,
    Guid? GroupId,
    DateTime StartsAt,
    DateTime? EndsAt);
