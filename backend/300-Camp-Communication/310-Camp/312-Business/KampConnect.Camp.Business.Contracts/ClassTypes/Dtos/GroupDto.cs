namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

public record GroupDto(
    Guid GroupId,
    Guid CampId,
    string Name,
    int? AgeMin,
    int? AgeMax);
