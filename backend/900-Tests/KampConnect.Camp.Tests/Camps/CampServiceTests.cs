using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Implementation;
using KampConnect.Camp.Tests.Fakes;
using KampConnect.Shared.Messaging.Contracts.Camp;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Camp.Tests.Camps;

using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;

public class CampServiceTests
{
    private readonly FakeStore _store = new();
    private readonly FakePublishEndpoint _publisher = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly CampService _sut;

    private static readonly CampUserContext Staff = new(TenantId: 1, UserId: Guid.NewGuid(), IsStaff: true);

    public CampServiceTests()
    {
        _sut = new CampService(
            new FakeCampRepository(_store),
            _publisher,
            _time,
            NullLogger<CampService>.Instance);
    }

    private static CampCreate ValidCreate() =>
        new("  Zomerkamp 2027  ", null, "De Brand, Ronse", new DateOnly(2027, 7, 1), new DateOnly(2027, 7, 10), 8, 12);

    #region CreateCamp
    [Fact]
    public async Task CreateCamp_CreatesConceptCampWithHistoryAndEvent()
    {
        var result = await _sut.CreateCampAsync(Staff, ValidCreate());

        Assert.True(result.Succeeded);
        Assert.Equal("Zomerkamp 2027", result.Camp!.Name);
        Assert.Equal(CampStatus.Concept, result.Camp.Status);
        Assert.False(result.Camp.IsPublished);

        var camp = Assert.Single(_store.Camps);
        Assert.Equal(Staff.TenantId, camp.tenant_id);

        var history = Assert.Single(_store.StatusHistory);
        Assert.Null(history.from_status);
        Assert.Equal(EntityCampStatus.concept, history.to_status);

        var created = Assert.IsType<CampCreated>(Assert.Single(_publisher.Published));
        Assert.Equal(camp.camp_id, created.CampId);
    }

    [Fact]
    public async Task CreateCamp_EndBeforeStart_ReturnsValidationError()
    {
        var request = ValidCreate() with { EndDate = new DateOnly(2027, 6, 1) };

        var result = await _sut.CreateCampAsync(Staff, request);

        Assert.Equal(CampError.ValidationFailed, result.Error);
        Assert.True(result.ValidationErrors!.ContainsKey("EndDate"));
        Assert.Empty(_store.Camps);
    }

    [Fact]
    public async Task CreateCamp_AgeMinAboveMax_ReturnsValidationError()
    {
        var request = ValidCreate() with { AgeMin = 14, AgeMax = 10 };

        var result = await _sut.CreateCampAsync(Staff, request);

        Assert.Equal(CampError.ValidationFailed, result.Error);
        Assert.True(result.ValidationErrors!.ContainsKey("AgeMin"));
    }
    #endregion

    #region Access
    [Fact]
    public async Task GetCamp_OtherTenant_ReturnsNotFound()
    {
        var camp = _store.AddCamp(tenantId: 2);

        var result = await _sut.GetCampByIdAsync(Staff, camp.camp_id);

        Assert.Equal(CampError.CampNotFound, result.Error);
    }

    [Fact]
    public async Task GetCamp_GuardianWithoutChild_ReturnsNotAuthorized()
    {
        var camp = _store.AddCamp();
        var guardian = new CampUserContext(1, Guid.NewGuid(), IsStaff: false);

        var result = await _sut.GetCampByIdAsync(guardian, camp.camp_id);

        Assert.Equal(CampError.NotAuthorized, result.Error);
    }

    [Fact]
    public async Task GetCamps_Guardian_SeesOnlyCampsOfOwnChildren()
    {
        var guardian = new CampUserContext(1, Guid.NewGuid(), IsStaff: false);
        var myCamp = _store.AddCamp();
        _store.AddParticipant(myCamp, _store.AddGroup(myCamp), guardian.UserId);
        _store.AddCamp();

        var result = await _sut.GetCampsAsync(guardian, status: null, page: 1, pageSize: 25);

        var camp = Assert.Single(result.Camps!.Items);
        Assert.Equal(myCamp.camp_id, camp.CampId);
        Assert.Equal(1, result.Camps.TotalCount);
    }
    #endregion

    #region Publish & Delete
    [Fact]
    public async Task PublishCamp_Twice_ReturnsAlreadyPublished()
    {
        var camp = _store.AddCamp();

        var first = await _sut.PublishCampAsync(Staff, camp.camp_id);
        var second = await _sut.PublishCampAsync(Staff, camp.camp_id);

        Assert.True(first.Succeeded);
        Assert.Equal(_time.Now.UtcDateTime, camp.published_at);
        Assert.Equal(CampError.AlreadyPublished, second.Error);
        Assert.IsType<CampPublished>(Assert.Single(_publisher.Published));
    }

    [Fact]
    public async Task DeleteCamp_Published_ReturnsConflict()
    {
        var camp = _store.AddCamp(isPublished: true);

        var result = await _sut.DeleteCampAsync(Staff, camp.camp_id);

        Assert.Equal(CampError.AlreadyPublished, result.Error);
        Assert.Single(_store.Camps);
    }
    #endregion

    #region Status
    [Fact]
    public async Task UpdateStatus_NextStep_ChangesStatusAndWritesHistory()
    {
        var camp = _store.AddCamp(status: EntityCampStatus.concept);

        var result = await _sut.UpdateStatusAsync(Staff, camp.camp_id, new CampStatusUpdate(CampStatus.Active));

        Assert.True(result.Succeeded);
        Assert.Equal(EntityCampStatus.active, camp.status);
        var history = Assert.Single(_store.StatusHistory);
        Assert.Equal(EntityCampStatus.concept, history.from_status);
        Assert.Empty(_publisher.Published);
    }

    [Fact]
    public async Task UpdateStatus_SkipStep_ReturnsInvalidTransition()
    {
        var camp = _store.AddCamp(status: EntityCampStatus.concept);

        var result = await _sut.UpdateStatusAsync(Staff, camp.camp_id, new CampStatusUpdate(CampStatus.Passed));

        Assert.Equal(CampError.InvalidStatusTransition, result.Error);
        Assert.Equal(EntityCampStatus.concept, camp.status);
    }

    [Fact]
    public async Task UpdateStatus_ToPassed_PublishesCampEnded()
    {
        var camp = _store.AddCamp(status: EntityCampStatus.active);

        var result = await _sut.UpdateStatusAsync(Staff, camp.camp_id, new CampStatusUpdate(CampStatus.Passed));

        Assert.True(result.Succeeded);
        Assert.IsType<CampEnded>(Assert.Single(_publisher.Published));
    }

    [Fact]
    public async Task UpdateStatus_PassedToArchived_IsAllowed()
    {
        var camp = _store.AddCamp(status: EntityCampStatus.passed);

        var result = await _sut.UpdateStatusAsync(Staff, camp.camp_id, new CampStatusUpdate(CampStatus.Archived));

        Assert.True(result.Succeeded);
        Assert.Equal(EntityCampStatus.archived, camp.status);
        Assert.Empty(_publisher.Published);
    }

    [Fact]
    public async Task UpdateStatus_Missing_ReturnsValidationError()
    {
        var camp = _store.AddCamp();

        var result = await _sut.UpdateStatusAsync(Staff, camp.camp_id, new CampStatusUpdate(null));

        Assert.Equal(CampError.ValidationFailed, result.Error);
    }
    #endregion
}
