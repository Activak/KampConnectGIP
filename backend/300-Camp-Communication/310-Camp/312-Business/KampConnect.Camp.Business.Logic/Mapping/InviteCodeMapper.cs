using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Data.Entity.Invitations;

namespace KampConnect.Camp.Business.Logic.Mapping;

using EntityPurpose = KampConnect.Camp.Data.Entity.Invitations.InviteCodePurpose;
using Purpose = KampConnect.Camp.Business.Contracts.ClassTypes.InviteCodePurpose;

internal static class InviteCodeMapper
{
    public static InviteCodeDto ToDto(this CampInviteCode code, DateTime now)
    {
        return new InviteCodeDto(InviteCodeId: code.invite_code_id,
                                 CampId: code.camp_id,
                                 Purpose: code.purpose.ToContract(),
                                 Code: code.code,
                                 CreatedAt: code.created_at,
                                 ExpiresAt: code.expires_at,
                                 MaxUses: code.max_uses,
                                 UseCount: code.use_count,
                                 RevokedAt: code.revoked_at,
                                 IsActive: InviteCodeRules.IsActive(code, now));
    }

    public static Purpose ToContract(this EntityPurpose purpose)
    {
        return purpose switch
        {
            EntityPurpose.guardian => Purpose.Guardian,
            EntityPurpose.staff => Purpose.Staff,
            _ => throw new InvalidOperationException($"Invalid invite code purpose: {purpose}")
        };
    }

    public static EntityPurpose ToEntity(this Purpose purpose)
    {
        return purpose switch
        {
            Purpose.Guardian => EntityPurpose.guardian,
            Purpose.Staff => EntityPurpose.staff,
            _ => throw new InvalidOperationException($"Invalid invite code purpose: {purpose}")
        };
    }
}
