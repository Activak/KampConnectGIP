using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Implementation;
using CampInviteCode = KampConnect.Camp.Data.Entity.Invitations.CampInviteCode;
using KampConnect.Camp.Tests.Fakes;
using KampConnect.Shared.Messaging.Contracts.Camp;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Camp.Tests.JoinRequests;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;
using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;
using EntityPurpose = KampConnect.Camp.Data.Entity.Invitations.InviteCodePurpose;

public class JoinRequestServiceTests
{
    private readonly FakeStore _store = new();
    private readonly FakePublishEndpoint _publisher = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly JoinRequestService _sut;

    private static readonly CampUserContext Staff = new(TenantId: 1, UserId: Guid.NewGuid(), IsStaff: true);
    private static readonly Guid GuardianId = Guid.NewGuid();
    private static readonly Guid ChildId = Guid.NewGuid();

    private static readonly JoinRequestCreate Request = new(ChildId, " Lotte ", "Peeters", new DateOnly(2017, 5, 3));

    public JoinRequestServiceTests()
    {
        _sut = new JoinRequestService(
            new FakeCampRepository(_store),
            new FakeCampInviteCodeRepository(_store),
            new FakeCampJoinRequestRepository(_store),
            new FakeGroupRepository(_store),
            new FakeParticipantRepository(_store),
            new FakeUserSnapshotRepository(_store),
            _publisher,
            _time,
            NullLogger<JoinRequestService>.Instance);
    }

    private (Camp Camp, CampInviteCode Code) PublishedCampWithCode(int? maxUses = null, EntityPurpose purpose = EntityPurpose.guardian)
    {
        var camp = _store.AddCamp(isPublished: true);
        var code = new CampInviteCode
        {
            invite_code_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            purpose = purpose,
            code = "K7RM4QXP",
            created_by_user_id = Staff.UserId,
            created_at = _time.Now.UtcDateTime,
            expires_at = _time.Now.UtcDateTime.AddDays(30),
            max_uses = maxUses,
            use_count = 0
        };
        _store.InviteCodes.Add(code);
        return (camp, code);
    }

    #region Preview and request
    [Fact]
    public async Task GetInvitePreview_LowercaseWithDash_FindsCamp()
    {
        var (camp, _) = PublishedCampWithCode();

        var result = await _sut.GetInvitePreviewAsync("k7rm-4qxp");

        Assert.True(result.Succeeded);
        Assert.Equal(camp.camp_id, result.Preview!.CampId);
    }

    [Fact]
    public async Task GetInvitePreview_UnpublishedCamp_ReturnsInvalidCode()
    {
        var (camp, _) = PublishedCampWithCode();
        camp.is_published = false;

        var result = await _sut.GetInvitePreviewAsync("K7RM4QXP");

        Assert.Equal(CampError.InvalidInviteCode, result.Error);
    }

    [Fact]
    public async Task GetInvitePreview_StaffCode_ReturnsInvalidCode()
    {
        PublishedCampWithCode(purpose: EntityPurpose.staff);

        var result = await _sut.GetInvitePreviewAsync("K7RM4QXP");

        Assert.Equal(CampError.InvalidInviteCode, result.Error);
    }

    [Fact]
    public async Task RequestJoin_CreatesPendingRequestAndUsesCode()
    {
        var (camp, code) = PublishedCampWithCode();

        var result = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        Assert.True(result.Succeeded);
        Assert.Equal(JoinRequestStatus.Pending, result.JoinRequest!.Status);
        Assert.Equal("Lotte Peeters", result.JoinRequest.ChildDisplayName);
        Assert.Equal(camp.camp_id, result.JoinRequest.CampId);
        Assert.Equal(1, code.use_count);
        Assert.Empty(_store.Participants);
    }

    [Fact]
    public async Task RequestJoin_SameChildTwice_ReturnsAlreadyRequested()
    {
        PublishedCampWithCode();
        await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        var result = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        Assert.Equal(CampError.AlreadyRequested, result.Error);
    }

    [Fact]
    public async Task RequestJoin_CodeUsedUp_ReturnsInvalidCode()
    {
        var (_, code) = PublishedCampWithCode(maxUses: 1);
        await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        var result = await _sut.RequestJoinAsync(Guid.NewGuid(), "K7RM4QXP", Request with { ChildUserId = Guid.NewGuid() });

        // Op = niet meer actief: zelfde fout als een onbekende code
        Assert.Equal(CampError.InvalidInviteCode, result.Error);
        Assert.Equal(1, code.use_count);
    }
    #endregion

    #region Approve and reject
    [Fact]
    public async Task Approve_CreatesParticipantScopeNameAndEvents()
    {
        var (camp, _) = PublishedCampWithCode();
        var group = _store.AddGroup(camp);
        var requested = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        var result = await _sut.ApproveJoinRequestAsync(Staff, camp.camp_id, requested.JoinRequest!.JoinRequestId, new JoinRequestApprove(group.group_id));

        Assert.True(result.Succeeded);
        Assert.Equal(JoinRequestStatus.Approved, result.JoinRequest!.Status);

        var participant = Assert.Single(_store.Participants);
        Assert.Equal(ChildId, participant.child_user_id);
        Assert.Equal(group.group_id, participant.group_id);
        Assert.Equal(GuardianId, Assert.Single(_store.GuardianScopes).guardian_user_id);
        Assert.Equal("Lotte Peeters", _store.DisplayNames[ChildId]);

        Assert.Contains(_publisher.Published, e => e is ParticipantAdded);
        var approved = Assert.IsType<GuardianApproved>(_publisher.Published.Last());
        Assert.Equal(GuardianId, approved.GuardianUserId);
        Assert.Equal(camp.tenant_id, approved.TenantId);
    }

    [Fact]
    public async Task Approve_SecondGuardianSameChild_OnlyAddsScope()
    {
        var (camp, _) = PublishedCampWithCode();
        var group = _store.AddGroup(camp);
        var first = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);
        await _sut.ApproveJoinRequestAsync(Staff, camp.camp_id, first.JoinRequest!.JoinRequestId, new JoinRequestApprove(group.group_id));
        _publisher.Published.Clear();

        var otherGuardian = Guid.NewGuid();
        var second = await _sut.RequestJoinAsync(otherGuardian, "K7RM4QXP", Request);
        var result = await _sut.ApproveJoinRequestAsync(Staff, camp.camp_id, second.JoinRequest!.JoinRequestId, new JoinRequestApprove(group.group_id));

        Assert.True(result.Succeeded);
        Assert.Single(_store.Participants);
        Assert.Equal(2, _store.GuardianScopes.Count);
        Assert.DoesNotContain(_publisher.Published, e => e is ParticipantAdded);
        Assert.IsType<GuardianApproved>(Assert.Single(_publisher.Published));
    }

    [Fact]
    public async Task Approve_Twice_ReturnsAlreadyDecided()
    {
        var (camp, _) = PublishedCampWithCode();
        var group = _store.AddGroup(camp);
        var requested = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);
        var id = requested.JoinRequest!.JoinRequestId;
        await _sut.ApproveJoinRequestAsync(Staff, camp.camp_id, id, new JoinRequestApprove(group.group_id));

        var result = await _sut.ApproveJoinRequestAsync(Staff, camp.camp_id, id, new JoinRequestApprove(group.group_id));

        Assert.Equal(CampError.JoinRequestAlreadyDecided, result.Error);
    }

    [Fact]
    public async Task Approve_GroupOfOtherCamp_ReturnsGroupNotFound()
    {
        var (camp, _) = PublishedCampWithCode();
        var otherGroup = _store.AddGroup(_store.AddCamp());
        var requested = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        var result = await _sut.ApproveJoinRequestAsync(Staff, camp.camp_id, requested.JoinRequest!.JoinRequestId, new JoinRequestApprove(otherGroup.group_id));

        Assert.Equal(CampError.GroupNotFound, result.Error);
        Assert.Empty(_store.Participants);
    }

    [Fact]
    public async Task Reject_NoParticipantNoEvent()
    {
        var (camp, _) = PublishedCampWithCode();
        var requested = await _sut.RequestJoinAsync(GuardianId, "K7RM4QXP", Request);

        var result = await _sut.RejectJoinRequestAsync(Staff, camp.camp_id, requested.JoinRequest!.JoinRequestId);

        Assert.Equal(JoinRequestStatus.Rejected, result.JoinRequest!.Status);
        Assert.Empty(_store.Participants);
        Assert.Empty(_publisher.Published);
    }

    [Fact]
    public async Task GetPendingJoinRequests_OtherTenant_ReturnsNotFound()
    {
        var camp = _store.AddCamp(tenantId: 2, status: EntityCampStatus.active, isPublished: true);

        var result = await _sut.GetPendingJoinRequestsAsync(Staff, camp.camp_id);

        Assert.Equal(CampError.CampNotFound, result.Error);
    }
    #endregion
}
