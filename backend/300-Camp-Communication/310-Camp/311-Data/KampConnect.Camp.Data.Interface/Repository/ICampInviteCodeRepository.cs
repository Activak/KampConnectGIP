using KampConnect.Camp.Data.Entity.Invitations;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface ICampInviteCodeRepository
{
    // Alle codes van een kamp, nieuwste eerst (ook ingetrokken en vervallen)
    public Task<List<CampInviteCode>> GetInviteCodesByCampIdAsync(Guid campId, CancellationToken ct = default);

    public Task<CampInviteCode?> GetInviteCodeByIdAsync(Guid campId, Guid inviteCodeId, CancellationToken ct = default);

    // Codes van dit doel die nog niet ingetrokken zijn (vervallen of niet: dat beslist de business-laag)
    public Task<List<CampInviteCode>> GetUnrevokedInviteCodesAsync(Guid campId, InviteCodePurpose purpose, CancellationToken ct = default);

    // Om botsingen bij het genereren te vermijden (de unieke index is het vangnet)
    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);

    // Inwisselen: code (al genormaliseerd) inclusief het kamp
    public Task<CampInviteCode?> GetInviteCodeByCodeAsync(string code, CancellationToken ct = default);

    // Verhoogt use_count in één UPDATE, enkel als het maximum nog niet bereikt is.
    // false = de code is (intussen) op: zo nemen twee ouders nooit allebei de laatste plek.
    public Task<bool> TryUseAsync(Guid inviteCodeId, CancellationToken ct = default);

    public void Add(CampInviteCode inviteCode);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
