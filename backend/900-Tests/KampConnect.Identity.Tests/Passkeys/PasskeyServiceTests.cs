using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Fido2NetLib;
using KampConnect.Identity.Business.Contracts.ClassTypes;
using KampConnect.Identity.Business.Logic.Implementation;
using KampConnect.Identity.Data.Entity.Users;
using KampConnect.Identity.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace KampConnect.Identity.Tests.Passkeys;

public class PasskeyServiceTests : IDisposable
{
    private readonly FakeStore _store = new();
    private readonly FakeAuthenticator _authenticator = new();
    private readonly KampConnectIdentitySettings _settings = new()
    {
        Issuer = "https://auth.test.kampconnect.be/"
    };
    private readonly PasskeyService _sut;

    public PasskeyServiceTests()
    {
        var fido2 = new Fido2(IdentityBusinessEx.CreateFido2Configuration(_settings));
        _sut = new PasskeyService(
            fido2,
            new FakeUserRepository(_store),
            new FakeUserPasskeyRepository(_store),
            Options.Create(_settings),
            NullLogger<PasskeyService>.Instance);
    }

    public void Dispose() => _authenticator.Dispose();

    /// <summary>Voegt via de service een passkey toe voor de gebruiker (zoals de pagina dat doet).</summary>
    private async Task RegisterAsync(User user)
    {
        var options = await _sut.BeginRegistrationAsync(user.user_id);
        var result = await _sut.CompleteRegistrationAsync(user.user_id, options!, _authenticator.Create(options!));
        Assert.True(result.Succeeded);
    }

    private async Task<LoginResult> LoginAsync(ECDsa? signWith = null)
    {
        var options = _sut.BeginLogin();
        return await _sut.CompleteLoginAsync(options, _authenticator.Get(options, signWith), "127.0.0.1");
    }

    #region Configuratie

    [Fact]
    public void Configuration_DerivesRpIdAndOriginFromIssuer()
    {
        var config = IdentityBusinessEx.CreateFido2Configuration(_settings);

        Assert.Equal("auth.test.kampconnect.be", config.RPID);
        Assert.Equal(["https://auth.test.kampconnect.be"], config.Origins);
    }

    [Fact]
    public void Configuration_UsesExplicitSettings()
    {
        _settings.Passkeys.RpId = "test.kampconnect.be";
        _settings.Passkeys.Origins = ["https://auth.test.kampconnect.be/", "http://localhost:5009"];

        var config = IdentityBusinessEx.CreateFido2Configuration(_settings);

        Assert.Equal("test.kampconnect.be", config.RPID);
        Assert.Equal(["https://auth.test.kampconnect.be", "http://localhost:5009"], config.Origins);
    }

    [Fact]
    public void Configuration_WithoutIssuerOrSettings_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            IdentityBusinessEx.CreateFido2Configuration(new KampConnectIdentitySettings()));
    }

    #endregion

    #region Registratie

    [Fact]
    public async Task BeginRegistration_RequiresDiscoverableCredentialAndUserVerification()
    {
        var user = _store.AddUser();

        var options = JsonNode.Parse((await _sut.BeginRegistrationAsync(user.user_id))!)!;

        Assert.Equal("required", options["authenticatorSelection"]!["residentKey"]!.GetValue<string>());
        Assert.Equal("required", options["authenticatorSelection"]!["userVerification"]!.GetValue<string>());
        Assert.Equal(FakeAuthenticator.ToBase64Url(user.user_id.ToByteArray()), options["user"]!["id"]!.GetValue<string>());
        Assert.Equal(user.email, options["user"]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task BeginRegistration_UnknownUser_ReturnsNull()
    {
        Assert.Null(await _sut.BeginRegistrationAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task BeginRegistration_ExcludesExistingPasskeys()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);

        var options = JsonNode.Parse((await _sut.BeginRegistrationAsync(user.user_id))!)!;

        var excluded = options["excludeCredentials"]!.AsArray();
        Assert.Single(excluded);
        Assert.Equal(FakeAuthenticator.ToBase64Url(_authenticator.CredentialId), excluded[0]!["id"]!.GetValue<string>());
    }

    [Fact]
    public async Task CompleteRegistration_Valid_StoresPasskey()
    {
        var user = _store.AddUser();
        Assert.False(await _sut.HasPasskeyAsync(user.user_id));

        await RegisterAsync(user);

        var passkey = Assert.Single(_store.Passkeys);
        Assert.Equal(user.user_id, passkey.user_id);
        Assert.Equal(_authenticator.CredentialId, passkey.credential_id);
        Assert.NotEmpty(passkey.public_key);
        Assert.Equal("internal,hybrid", passkey.transports);
        Assert.True(await _sut.HasPasskeyAsync(user.user_id));
    }

    [Fact]
    public async Task CompleteRegistration_OptionsOfOtherUser_Fails()
    {
        var victim = _store.AddUser("slachtoffer@kampconnect.be");
        var attacker = _store.AddUser("aanvaller@kampconnect.be");
        var attackerOptions = await _sut.BeginRegistrationAsync(attacker.user_id);

        // Options van de aanvaller gebruiken om een passkey bij het slachtoffer te steken
        var result = await _sut.CompleteRegistrationAsync(victim.user_id, attackerOptions!, _authenticator.Create(attackerOptions!));

        Assert.Equal(PasskeyRegistrationError.InvalidResponse, result.Error);
        Assert.Empty(_store.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistration_WrongChallenge_Fails()
    {
        var user = _store.AddUser();
        var options = await _sut.BeginRegistrationAsync(user.user_id);

        var response = _authenticator.Create(options!, tamperChallenge: _ => FakeAuthenticator.ToBase64Url(new byte[16]));
        var result = await _sut.CompleteRegistrationAsync(user.user_id, options!, response);

        Assert.Equal(PasskeyRegistrationError.InvalidResponse, result.Error);
        Assert.Empty(_store.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistration_WrongOrigin_Fails()
    {
        var user = _store.AddUser();
        var options = await _sut.BeginRegistrationAsync(user.user_id);
        _authenticator.Origin = "https://auth.phishing.example";

        var result = await _sut.CompleteRegistrationAsync(user.user_id, options!, _authenticator.Create(options!));

        Assert.Equal(PasskeyRegistrationError.InvalidResponse, result.Error);
    }

    [Fact]
    public async Task CompleteRegistration_SameCredentialTwice_AlreadyRegistered()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);

        var options = await _sut.BeginRegistrationAsync(user.user_id);
        var result = await _sut.CompleteRegistrationAsync(user.user_id, options!, _authenticator.Create(options!));

        Assert.Equal(PasskeyRegistrationError.AlreadyRegistered, result.Error);
        Assert.Single(_store.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistration_GarbageJson_Fails()
    {
        var user = _store.AddUser();
        var options = await _sut.BeginRegistrationAsync(user.user_id);

        var result = await _sut.CompleteRegistrationAsync(user.user_id, options!, "{ geen geldige json");

        Assert.Equal(PasskeyRegistrationError.InvalidResponse, result.Error);
    }

    #endregion

    #region Inloggen

    [Fact]
    public void BeginLogin_AllowsAnyPasskeyAndRequiresUserVerification()
    {
        var options = JsonNode.Parse(_sut.BeginLogin())!;

        Assert.Empty(options["allowCredentials"]!.AsArray());
        Assert.Equal("required", options["userVerification"]!.GetValue<string>());
        Assert.Equal("auth.test.kampconnect.be", options["rpId"]!.GetValue<string>());
    }

    [Fact]
    public async Task CompleteLogin_Valid_SucceedsAndUpdatesCounter()
    {
        var user = _store.AddUser();
        user.failed_login_count = 3;
        await RegisterAsync(user);

        var result = await LoginAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(user.user_id, result.UserId);
        Assert.Equal(0, user.failed_login_count);
        Assert.NotNull(user.last_login);
        var passkey = Assert.Single(_store.Passkeys);
        Assert.Equal(1, passkey.sign_count);
        Assert.NotNull(passkey.last_used);
        var attempt = Assert.Single(_store.LoginAttempts);
        Assert.True(attempt.is_successful);
        Assert.Equal(user.user_id, attempt.user_id);
    }

    [Fact]
    public async Task CompleteLogin_SignedWithOtherKey_Fails()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);
        using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var result = await LoginAsync(signWith: otherKey);

        Assert.False(result.Succeeded);
        Assert.Equal(LoginFailure.InvalidCredentials, result.Failure);
        var attempt = Assert.Single(_store.LoginAttempts);
        Assert.False(attempt.is_successful);
        Assert.Equal("passkey_invalid", attempt.failure_reason);
    }

    [Fact]
    public async Task CompleteLogin_UnknownPasskey_Fails()
    {
        _store.AddUser();
        // Geen registratie: de server kent deze passkey niet
        var options = _sut.BeginLogin();
        var result = await _sut.CompleteLoginAsync(options, _authenticator.Get(options), null);

        Assert.Equal(LoginFailure.InvalidCredentials, result.Failure);
        Assert.Equal("passkey_unknown", Assert.Single(_store.LoginAttempts).failure_reason);
    }

    [Fact]
    public async Task CompleteLogin_ReplayOfSameResponse_Fails()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);
        var options = _sut.BeginLogin();
        var response = _authenticator.Get(options);

        Assert.True((await _sut.CompleteLoginAsync(options, response, null)).Succeeded);
        // Zelfde antwoord nog eens: de teller is niet gestegen → geweigerd (mogelijk gekloonde passkey)
        Assert.False((await _sut.CompleteLoginAsync(options, response, null)).Succeeded);
    }

    [Fact]
    public async Task CompleteLogin_WrongOrigin_Fails()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);
        _authenticator.Origin = "https://auth.phishing.example";

        Assert.Equal(LoginFailure.InvalidCredentials, (await LoginAsync()).Failure);
    }

    [Fact]
    public async Task CompleteLogin_LockedUser_LockedOut()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);
        user.locked_until = DateTime.UtcNow.AddMinutes(10);

        var result = await LoginAsync();

        Assert.Equal(LoginFailure.LockedOut, result.Failure);
        Assert.Equal(user.locked_until, result.LockedUntilUtc);
    }

    [Fact]
    public async Task CompleteLogin_InactiveUser_Inactive()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);
        user.is_active = false;

        Assert.Equal(LoginFailure.Inactive, (await LoginAsync()).Failure);
    }

    [Fact]
    public async Task CompleteLogin_EmailNotVerified_Fails()
    {
        var user = _store.AddUser();
        await RegisterAsync(user);
        user.email_verified_timestamp = null;

        Assert.Equal(LoginFailure.EmailNotVerified, (await LoginAsync()).Failure);
    }

    [Fact]
    public async Task CompleteLogin_GarbageJson_Fails()
    {
        var result = await _sut.CompleteLoginAsync(_sut.BeginLogin(), "nope", null);

        Assert.Equal(LoginFailure.InvalidCredentials, result.Failure);
    }

    #endregion
}
