using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

/// <summary>
/// Inschrijven via een kampcode.
/// <para>Ouder (token zonder tenant): kamp bekijken en een aanvraag doen; de tenant volgt uit de code.</para>
/// <para>Leiding: openstaande aanvragen goedkeuren (kind wordt deelnemer, ouder krijgt toegang) of weigeren.</para>
/// </summary>
public interface IJoinRequestService
{
    public Task<JoinRequestResult> GetInvitePreviewAsync(string code, CancellationToken ct = default);

    public Task<JoinRequestResult> RequestJoinAsync(Guid guardianUserId, string code, JoinRequestCreate request, CancellationToken ct = default);

    public Task<JoinRequestResult> GetPendingJoinRequestsAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    public Task<JoinRequestResult> ApproveJoinRequestAsync(CampUserContext user, Guid campId, Guid joinRequestId, JoinRequestApprove request, CancellationToken ct = default);

    public Task<JoinRequestResult> RejectJoinRequestAsync(CampUserContext user, Guid campId, Guid joinRequestId, CancellationToken ct = default);
}
