using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Constants;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Invitations;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;

public class InviteCodeService(
    ICampRepository campRepository,
    ICampInviteCodeRepository inviteCodeRepository,
    TimeProvider timeProvider,
    ILogger<InviteCodeService> logger) : IInviteCodeService
{
    // Pogingen om een vrije code te vinden; met 31^8 mogelijkheden is een botsing al zeldzaam
    private const int MaxGenerateAttempts = 5;

    #region GetInviteCodesAsync
    public async Task<InviteCodeResult> GetInviteCodesAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return InviteCodeResult.Fail(error);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var codes = await inviteCodeRepository.GetInviteCodesByCampIdAsync(campId, ct);

        return InviteCodeResult.Ok(inviteCodes: codes.Select(c => c.ToDto(now)).ToList());
    }
    #endregion

    #region CreateInviteCodeAsync
    public async Task<InviteCodeResult> CreateInviteCodeAsync(CampUserContext user, Guid campId, InviteCodeCreate request, CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = request.ExpiresAt is null ? now + InviteCodeRules.DefaultLifetime : ToUtc(request.ExpiresAt.Value);

        var validator = new CampValidator()
            .Required("Purpose", request.Purpose)
            .InviteCodeLimits(expiresAt, request.MaxUses, now);

        if (!validator.IsValid) return InviteCodeResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return InviteCodeResult.Fail(error);
        }

        // Na het kamp heeft niemand nog een reden om in te schrijven
        if (camp.status is EntityCampStatus.passed or EntityCampStatus.archived)
        {
            return InviteCodeResult.Fail(CampError.CampClosed);
        }

        var purpose = request.Purpose!.Value.ToEntity();

        // Eén actieve code per doel: een nieuwe code vervangt de vorige (bv. als ze uitgelekt is)
        foreach (var previous in await inviteCodeRepository.GetUnrevokedInviteCodesAsync(campId, purpose, ct))
        {
            Revoke(previous, user.UserId, now);
        }

        var inviteCode = new CampInviteCode
        {
            invite_code_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            purpose = purpose,
            code = await GenerateUniqueCodeAsync(ct),
            created_by_user_id = user.UserId,
            created_at = now,
            expires_at = expiresAt,
            max_uses = request.MaxUses,
            use_count = 0
        };

        inviteCodeRepository.Add(inviteCode);
        await inviteCodeRepository.SaveChangesAsync(ct);

        logger.LogInformation("Invite code {InviteCodeId} ({Purpose}) created for camp {CampId} by user {UserId}",
            inviteCode.invite_code_id, purpose, camp.camp_id, user.UserId);

        return InviteCodeResult.Ok(inviteCode: inviteCode.ToDto(now));
    }
    #endregion

    #region RevokeInviteCodeAsync
    public async Task<InviteCodeResult> RevokeInviteCodeAsync(CampUserContext user, Guid campId, Guid inviteCodeId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return InviteCodeResult.Fail(error);
        }

        var inviteCode = await inviteCodeRepository.GetInviteCodeByIdAsync(campId, inviteCodeId, ct);
        if (inviteCode is null)
        {
            return InviteCodeResult.Fail(CampError.InviteCodeNotFound);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (inviteCode.revoked_at is null)
        {
            Revoke(inviteCode, user.UserId, now);
            await inviteCodeRepository.SaveChangesAsync(ct);

            logger.LogInformation("Invite code {InviteCodeId} revoked by user {UserId}", inviteCodeId, user.UserId);
        }

        return InviteCodeResult.Ok(inviteCode: inviteCode.ToDto(now));
    }
    #endregion

    #region Helpers
    private static void Revoke(CampInviteCode inviteCode, Guid userId, DateTime now)
    {
        inviteCode.revoked_at = now;
        inviteCode.revoked_by_user_id = userId;
        inviteCode.updated_at = now;
    }

    private async Task<string> GenerateUniqueCodeAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < MaxGenerateAttempts; attempt++)
        {
            var code = InviteCodeRules.Generate();
            if (!await inviteCodeRepository.CodeExistsAsync(code, ct))
            {
                return code;
            }
        }

        throw new InvalidOperationException("Could not generate a unique invite code.");
    }

    // PostgreSQL (timestamptz) aanvaardt enkel UTC; een datum zonder tijdzone beschouwen we als UTC
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
    #endregion
}
