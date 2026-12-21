using KampConnect.Camp.Business.Contracts.Constants;

namespace KampConnect.Camp.Business.Logic.Helpers;

internal sealed class CampValidator
{
    private readonly Dictionary<string, List<string>> _errors = new Dictionary<string, List<string>>();

    public bool IsValid => _errors.Count == 0;

    // Verplichte tekst met maximale lengte (lengtes volgen het databaseschema)
    public CampValidator RequiredText(string field, string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            AddError(field, CampErrorCodes.Required);
        }
        else if (value.Trim().Length > maxLength)
        {
            AddError(field, CampErrorCodes.TooLong);
        }
        return this;
    }

    // Optionele tekst met maximale lengte
    public CampValidator OptionalText(string field, string? value, int maxLength)
    {
        if (value is not null && value.Trim().Length > maxLength)
        {
            AddError(field, CampErrorCodes.TooLong);
        }
        return this;
    }

    // Verplichte id (een ontbrekende Guid in JSON wordt Guid.Empty)
    public CampValidator RequiredId(string field, Guid value)
    {
        if (value == Guid.Empty)
        {
            AddError(field, CampErrorCodes.Required);
        }
        return this;
    }

    // Verplichte waarde (bv. een enum die ontbreekt in de request)
    public CampValidator Required<T>(string field, T? value) where T : struct
    {
        if (value is null)
        {
            AddError(field, CampErrorCodes.Required);
        }
        return this;
    }

    // Periode van een kamp: beide datums ingevuld en einde niet voor start
    public CampValidator Period(DateOnly startDate, DateOnly endDate)
    {
        if (startDate == default)
        {
            AddError("StartDate", CampErrorCodes.Required);
        }
        if (endDate == default)
        {
            AddError("EndDate", CampErrorCodes.Required);
        }
        if (startDate != default && endDate != default && endDate < startDate)
        {
            AddError("EndDate", CampErrorCodes.EndBeforeStart);
        }
        return this;
    }

    // Tijdstippen van een activiteit: einde na start
    public CampValidator Period(DateTime startsAt, DateTime endsAt)
    {
        if (startsAt == default)
        {
            AddError("StartsAt", CampErrorCodes.Required);
        }
        if (endsAt == default)
        {
            AddError("EndsAt", CampErrorCodes.Required);
        }
        if (startsAt != default && endsAt != default && endsAt <= startsAt)
        {
            AddError("EndsAt", CampErrorCodes.EndBeforeStart);
        }
        return this;
    }

    // Leeftijden: niet negatief en min niet boven max
    public CampValidator Ages(int? ageMin, int? ageMax)
    {
        if (ageMin < 0)
        {
            AddError("AgeMin", CampErrorCodes.AgeNegative);
        }
        if (ageMax < 0)
        {
            AddError("AgeMax", CampErrorCodes.AgeNegative);
        }
        if (ageMin is not null && ageMax is not null && ageMin > ageMax)
        {
            AddError("AgeMin", CampErrorCodes.AgeMinAboveMax);
        }
        return this;
    }

    // Kampcode: vervaldatum in de toekomst en (indien opgegeven) minstens één keer bruikbaar
    public CampValidator InviteCodeLimits(DateTime expiresAt, int? maxUses, DateTime now)
    {
        if (expiresAt <= now)
        {
            AddError("ExpiresAt", CampErrorCodes.ExpiresInPast);
        }
        if (maxUses is not null && maxUses < 1)
        {
            AddError("MaxUses", CampErrorCodes.MaxUsesInvalid);
        }
        return this;
    }

    // Paging volgens de OpenAPI: page >= 1, pageSize 1..100
    public CampValidator Paging(int page, int pageSize)
    {
        if (page < 1)
        {
            AddError("Page", CampErrorCodes.PageInvalid);
        }
        if (pageSize < 1 || pageSize > 100)
        {
            AddError("PageSize", CampErrorCodes.PageSizeInvalid);
        }
        return this;
    }

    public IDictionary<string, string[]> Errors => _errors.ToDictionary(e => e.Key, e => e.Value.ToArray());

    private void AddError(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list)) _errors[field] = list = new List<string>();
        list.Add(message);
    }
}
