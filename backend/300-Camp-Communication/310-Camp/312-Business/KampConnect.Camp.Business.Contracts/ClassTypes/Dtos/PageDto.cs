namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

// Eén pagina resultaten (zie Page in de OpenAPI)
public record PageDto<T>(
    List<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
