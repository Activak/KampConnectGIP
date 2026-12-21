using KampConnect.Camp.Business.Contracts.ClassTypes;

namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>
/// POST /api/camps/{campId}/invite-codes.
/// Zonder ExpiresAt vervalt de code na een jaar; zonder MaxUses is ze onbeperkt bruikbaar.
/// Een nog actieve code met hetzelfde doel wordt ingetrokken (vernieuwen).
/// </summary>
public record InviteCodeCreate(InviteCodePurpose? Purpose, DateTime? ExpiresAt, int? MaxUses);
