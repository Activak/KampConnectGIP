namespace KampConnect.Camp.Business.Contracts.Constants;

public static class CampErrorCodes
{
    // Algemene validatie errors
    public const string Required = "Required";
    public const string TooLong = "TooLong";

    // Periode validatie errors
    public const string EndBeforeStart = "Period.EndBeforeStart";

    // Leeftijd validatie errors
    public const string AgeNegative = "Age.Negative";
    public const string AgeMinAboveMax = "Age.MinAboveMax";

    // Kampcode validatie errors
    public const string ExpiresInPast = "ExpiresAt.InPast";
    public const string MaxUsesInvalid = "MaxUses.Invalid";

    // Paging validatie errors
    public const string PageInvalid = "Page.Invalid";
    public const string PageSizeInvalid = "PageSize.Invalid";
}
