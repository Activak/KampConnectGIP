using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

// Kampcodes beheren (enkel leiding en organisatiebeheerders). Inwisselen door ouders komt later.
public interface IInviteCodeService
{
    public Task<InviteCodeResult> GetInviteCodesAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    // Trekt een nog actieve code met hetzelfde doel in
    public Task<InviteCodeResult> CreateInviteCodeAsync(CampUserContext user, Guid campId, InviteCodeCreate request, CancellationToken ct = default);

    // Idempotent: een al ingetrokken code blijft ongewijzigd
    public Task<InviteCodeResult> RevokeInviteCodeAsync(CampUserContext user, Guid campId, Guid inviteCodeId, CancellationToken ct = default);
}
