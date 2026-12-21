using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Implementation;
using KampConnect.Camp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Camp.Tests.InviteCodes;

using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;

public class InviteCodeServiceTests
{
    private readonly FakeStore _store = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly InviteCodeService _sut;

    private static readonly CampUserContext Staff = new(TenantId: 1, UserId: Guid.NewGuid(), IsStaff: true);
    private static readonly CampUserContext Guardian = new(TenantId: 1, UserId: Guid.NewGuid(), IsStaff: false);

    private static readonly InviteCodeCreate GuardianCode = new(InviteCodePurpose.Guardian, null, null);

    public InviteCodeServiceTests()
    {
        _sut = new InviteCodeService(
            new FakeCampRepository(_store),
            new FakeCampInviteCodeRepository(_store),
            _time,
            NullLogger<InviteCodeService>.Instance);
    }

    #region Create
    [Fact]
    public async Task CreateInviteCode_Defaults_EightReadableCharactersValidForOneYear()
    {
        var camp = _store.AddCamp();

        var result = await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode);

        Assert.True(result.Succeeded);
        var code = result.InviteCode!;
        Assert.Equal(8, code.Code.Length);
        Assert.DoesNotContain(code.Code, c => "0O1IL".Contains(c));
        Assert.Equal(code.Code.ToUpperInvariant(), code.Code);
        Assert.Equal(_time.Now.UtcDateTime.AddDays(365), code.ExpiresAt);
        Assert.Null(code.MaxUses);
        Assert.True(code.IsActive);
        Assert.Equal(Staff.UserId, Assert.Single(_store.InviteCodes).created_by_user_id);
    }

    [Fact]
    public async Task CreateInviteCode_SecondCodeSamePurpose_RevokesPrevious()
    {
        var camp = _store.AddCamp();
        var first = await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode);

        var second = await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode);

        Assert.True(second.Succeeded);
        Assert.NotEqual(first.InviteCode!.Code, second.InviteCode!.Code);
        var previous = _store.InviteCodes.Single(c => c.invite_code_id == first.InviteCode.InviteCodeId);
        Assert.NotNull(previous.revoked_at);
        Assert.Equal(Staff.UserId, previous.revoked_by_user_id);
    }

    [Fact]
    public async Task CreateInviteCode_OtherPurpose_KeepsGuardianCode()
    {
        var camp = _store.AddCamp();
        await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode);

        await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode with { Purpose = InviteCodePurpose.Staff });

        Assert.All(_store.InviteCodes, c => Assert.Null(c.revoked_at));
    }

    [Fact]
    public async Task CreateInviteCode_InvalidLimits_ReturnsValidationErrors()
    {
        var camp = _store.AddCamp();
        var request = new InviteCodeCreate(null, _time.Now.UtcDateTime.AddDays(-1), 0);

        var result = await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, request);

        Assert.Equal(CampError.ValidationFailed, result.Error);
        Assert.True(result.ValidationErrors!.ContainsKey("Purpose"));
        Assert.True(result.ValidationErrors.ContainsKey("ExpiresAt"));
        Assert.True(result.ValidationErrors.ContainsKey("MaxUses"));
        Assert.Empty(_store.InviteCodes);
    }

    [Theory]
    [InlineData(EntityCampStatus.passed)]
    [InlineData(EntityCampStatus.archived)]
    public async Task CreateInviteCode_FinishedCamp_ReturnsCampClosed(EntityCampStatus status)
    {
        var camp = _store.AddCamp(status: status);

        var result = await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode);

        Assert.Equal(CampError.CampClosed, result.Error);
    }
    #endregion

    #region Access
    [Fact]
    public async Task CreateInviteCode_Guardian_ReturnsNotAuthorized()
    {
        var camp = _store.AddCamp();

        var result = await _sut.CreateInviteCodeAsync(Guardian, camp.camp_id, GuardianCode);

        Assert.Equal(CampError.NotAuthorized, result.Error);
        Assert.Empty(_store.InviteCodes);
    }

    [Fact]
    public async Task GetInviteCodes_OtherTenant_ReturnsNotFound()
    {
        var camp = _store.AddCamp(tenantId: 2);

        var result = await _sut.GetInviteCodesAsync(Staff, camp.camp_id);

        Assert.Equal(CampError.CampNotFound, result.Error);
    }
    #endregion

    #region Revoke and IsActive
    [Fact]
    public async Task RevokeInviteCode_TwiceKeepsFirstRevocation()
    {
        var camp = _store.AddCamp();
        var created = await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, GuardianCode);
        var id = created.InviteCode!.InviteCodeId;

        var first = await _sut.RevokeInviteCodeAsync(Staff, camp.camp_id, id);
        _time.Now = _time.Now.AddHours(1);
        var second = await _sut.RevokeInviteCodeAsync(Staff, camp.camp_id, id);

        Assert.False(first.InviteCode!.IsActive);
        Assert.Equal(first.InviteCode.RevokedAt, second.InviteCode!.RevokedAt);
    }

    [Fact]
    public async Task RevokeInviteCode_UnknownId_ReturnsNotFound()
    {
        var camp = _store.AddCamp();

        var result = await _sut.RevokeInviteCodeAsync(Staff, camp.camp_id, Guid.NewGuid());

        Assert.Equal(CampError.InviteCodeNotFound, result.Error);
    }

    [Fact]
    public async Task GetInviteCodes_ExpiredOrUsedUp_IsNotActive()
    {
        var camp = _store.AddCamp();
        await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, new InviteCodeCreate(InviteCodePurpose.Guardian, _time.Now.UtcDateTime.AddDays(1), null));
        await _sut.CreateInviteCodeAsync(Staff, camp.camp_id, new InviteCodeCreate(InviteCodePurpose.Staff, null, 2));
        _store.InviteCodes.Single(c => c.max_uses == 2).use_count = 2;
        _time.Now = _time.Now.AddDays(2);

        var result = await _sut.GetInviteCodesAsync(Staff, camp.camp_id);

        Assert.All(result.InviteCodes!, c => Assert.False(c.IsActive));
    }
    #endregion
}
