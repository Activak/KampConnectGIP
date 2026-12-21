namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

// Wat een ouder over het kamp ziet vóór de aanvraag (bewust beperkt: geen groepen, geen deelnemers)
public record InvitePreviewDto(
    Guid CampId,
    string CampName,
    string? Description,
    string? Location,
    DateOnly StartDate,
    DateOnly EndDate,
    int? AgeMin,
    int? AgeMax);
