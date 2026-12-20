namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

public record CampDto(
    Guid CampId,
    string Name,
    string? Description,
    string? Location,
    DateOnly StartDate,
    DateOnly EndDate,
    int? AgeMin,
    int? AgeMax,
    CampStatus Status,
    bool IsPublished,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
