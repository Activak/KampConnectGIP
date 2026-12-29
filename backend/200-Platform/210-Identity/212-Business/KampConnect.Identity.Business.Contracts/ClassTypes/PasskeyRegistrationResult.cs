namespace KampConnect.Identity.Business.Contracts.ClassTypes;

/// <summary>Waarom het toevoegen van een passkey mislukte.</summary>
public enum PasskeyRegistrationError
{
    None,
    /// <summary>Het antwoord van het toestel is ongeldig, hoort niet bij deze options of deze gebruiker.</summary>
    InvalidResponse,
    /// <summary>Deze passkey is al geregistreerd.</summary>
    AlreadyRegistered
}

/// <summary>Resultaat van <c>IPasskeyService.CompleteRegistrationAsync</c>.</summary>
public record PasskeyRegistrationResult(bool Succeeded, PasskeyRegistrationError Error)
{
    public static PasskeyRegistrationResult Success() => new(true, PasskeyRegistrationError.None);
    public static PasskeyRegistrationResult Fail(PasskeyRegistrationError error) => new(false, error);
}
