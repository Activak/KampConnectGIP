using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace KampConnect.Identity.Tests.Fakes;

/// <summary>
/// Doet zich voor als een toestel met een passkey (zoals Face ID of Windows Hello), zodat de
/// tests de echte WebAuthn-controles van Fido2NetLib doorlopen.
/// <para>
/// Maakt een P-256-sleutelpaar (ES256), bouwt authenticatorData + clientDataJSON volgens de
/// WebAuthn-spec en ondertekent met de private sleutel. Geeft hetzelfde JSON-formaat terug als
/// wwwroot/js/passkey.js naar de server stuurt.
/// </para>
/// </summary>
public sealed class FakeAuthenticator : IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private byte[] _userHandle = [];

    public byte[] CredentialId { get; } = RandomNumberGenerator.GetBytes(32);
    public string RpId { get; set; } = "auth.test.kampconnect.be";
    public string Origin { get; set; } = "https://auth.test.kampconnect.be";
    public uint SignCount { get; set; }

    /// <summary>Antwoord op navigator.credentials.create() voor de gegeven options (JSON van de server).</summary>
    public string Create(string creationOptionsJson, Func<string, string>? tamperChallenge = null)
    {
        var options = JsonNode.Parse(creationOptionsJson)!;
        var challenge = options["challenge"]!.GetValue<string>();
        _userHandle = FromBase64Url(options["user"]!["id"]!.GetValue<string>());

        var clientData = ClientData("webauthn.create", tamperChallenge?.Invoke(challenge) ?? challenge);

        // authenticatorData met "attested credential data": AAGUID + credential-id + publieke sleutel
        var authData = Concat(
            SHA256.HashData(Encoding.UTF8.GetBytes(RpId)),
            [0x45],                                   // flags: UP (aanwezig) + UV (geverifieerd) + AT (credential data)
            BigEndian(SignCount),
            new byte[16],                             // AAGUID (allemaal nullen = onbekend toestel)
            [(byte)(CredentialId.Length >> 8), (byte)CredentialId.Length],
            CredentialId,
            CoseKey());

        // attestationObject in CBOR: { "fmt": "none", "attStmt": {}, "authData": <bytes> }
        var attestationObject = Concat(
            [0xA3],
            CborText("fmt"), CborText("none"),
            CborText("attStmt"), [0xA0],
            CborText("authData"), CborBytes(authData));

        return JsonSerializer.Serialize(new
        {
            id = ToBase64Url(CredentialId),
            rawId = ToBase64Url(CredentialId),
            type = "public-key",
            response = new
            {
                attestationObject = ToBase64Url(attestationObject),
                clientDataJSON = ToBase64Url(clientData),
                transports = new[] { "internal", "hybrid" }
            },
            clientExtensionResults = new { }
        });
    }

    /// <summary>
    /// Antwoord op navigator.credentials.get() voor de gegeven options. Verhoogt de teller,
    /// net als een echt toestel.
    /// </summary>
    /// <param name="signWith">Andere sleutel om mee te ondertekenen (om een vervalsing na te bootsen).</param>
    public string Get(string requestOptionsJson, ECDsa? signWith = null)
    {
        var challenge = JsonNode.Parse(requestOptionsJson)!["challenge"]!.GetValue<string>();
        var clientData = ClientData("webauthn.get", challenge);

        SignCount++;
        var authData = Concat(
            SHA256.HashData(Encoding.UTF8.GetBytes(RpId)),
            [0x05],                                   // flags: UP + UV
            BigEndian(SignCount));

        // Handtekening over authenticatorData || SHA-256(clientDataJSON), DER-formaat (zoals WebAuthn)
        var signature = (signWith ?? _key).SignData(
            Concat(authData, SHA256.HashData(clientData)),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence);

        return JsonSerializer.Serialize(new
        {
            id = ToBase64Url(CredentialId),
            rawId = ToBase64Url(CredentialId),
            type = "public-key",
            response = new
            {
                authenticatorData = ToBase64Url(authData),
                clientDataJSON = ToBase64Url(clientData),
                signature = ToBase64Url(signature),
                userHandle = ToBase64Url(_userHandle)
            },
            clientExtensionResults = new { }
        });
    }

    public void Dispose() => _key.Dispose();

    #region Helpers

    private byte[] ClientData(string type, string challenge) =>
        JsonSerializer.SerializeToUtf8Bytes(new { type, challenge, origin = Origin, crossOrigin = false });

    /// <summary>Publieke sleutel als COSE_Key (CBOR): { 1: 2 (EC2), 3: -7 (ES256), -1: 1 (P-256), -2: x, -3: y }.</summary>
    private byte[] CoseKey()
    {
        var p = _key.ExportParameters(false).Q;
        return Concat(
            [0xA5],
            [0x01], [0x02],          // kty: EC2
            [0x03], [0x26],          // alg: -7
            [0x20], [0x01],          // crv: P-256
            [0x21], CborBytes(p.X!), // x
            [0x22], CborBytes(p.Y!));// y
    }

    private static byte[] CborText(string value) => CborHeader(3, Encoding.UTF8.GetBytes(value));

    private static byte[] CborBytes(byte[] value) => CborHeader(2, value);

    private static byte[] CborHeader(int majorType, byte[] value)
    {
        var mt = (byte)(majorType << 5);
        byte[] header = value.Length switch
        {
            < 24 => [(byte)(mt | value.Length)],
            < 256 => [(byte)(mt | 24), (byte)value.Length],
            _ => [(byte)(mt | 25), (byte)(value.Length >> 8), (byte)value.Length]
        };
        return Concat(header, value);
    }

    private static byte[] BigEndian(uint value) =>
        [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    public static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] FromBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '='));
    }

    #endregion
}
