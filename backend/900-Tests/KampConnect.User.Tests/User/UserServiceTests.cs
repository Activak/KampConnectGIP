using KampConnect.User.Business.Contracts.ClassTypes.Results;
using KampConnect.User.Business.Contracts.Requests;
using KampConnect.User.Business.Logic.Implementation;
using KampConnect.User.Data.Entity.Family;
using KampConnect.User.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.User.Tests.User;

public class UserServiceTests
{
    private readonly FakeStore _store = new();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(new FakeUserRepository(_store), NullLogger<UserService>.Instance);
    }

    private static UserCreate Request(string? phone) => new("Lotte", "Peeters", "1985-09-30", "nl", phone);

    [Theory]
    [InlineData("+32 470 12 34 56", "+32470123456")]
    [InlineData("0032470123456", "+32470123456")]
    [InlineData("+32-470.12.34.56", "+32470123456")]
    public async Task Create_NormalizesPhoneNumber(string input, string expected)
    {
        var result = await _sut.CreateUserAsync(Guid.NewGuid(), Request(input));

        Assert.True(result.Succeeded);
        Assert.Equal(expected, result.User!.PhoneNumber);
        Assert.Equal(expected, _store.Users.Single().phone_number);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithoutPhoneNumber_StoresNull(string? input)
    {
        var result = await _sut.CreateUserAsync(Guid.NewGuid(), Request(input));

        Assert.True(result.Succeeded);
        Assert.Null(result.User!.PhoneNumber);
    }

    [Theory]
    [InlineData("0470123456")]      // geen landcode
    [InlineData("+32 12")]          // te kort
    [InlineData("+0123456789")]     // landcode begint met 0
    [InlineData("+3247012345678901")] // te lang
    [InlineData("bel me")]
    public async Task Create_InvalidPhoneNumber_Fails(string input)
    {
        var result = await _sut.CreateUserAsync(Guid.NewGuid(), Request(input));

        Assert.False(result.Succeeded);
        Assert.Equal(UserError.InvalidPhoneNumber, result.Error);
        Assert.Empty(_store.Users);
    }

    [Fact]
    public async Task Get_ReturnsPhoneNumber()
    {
        var user = _store.AddUser();
        user.phone_number = "+32470123456";

        var result = await _sut.GetUserAsync(user.auth_user_id!.Value);

        Assert.Equal("+32470123456", result.User!.PhoneNumber);
    }

    [Fact]
    public async Task FamilyMembers_ChildHasNoPhoneNumber_AdultDoes()
    {
        var familyService = new FamilyService(
            new FakeFamilyRepository(_store),
            new FakeFamilyInviteRepository(_store),
            new FakeUserRepository(_store),
            TimeProvider.System,
            NullLogger<FamilyService>.Instance);

        var family = _store.AddFamily();
        var parent = _store.AddUser();
        parent.phone_number = "+32470123456";
        var child = _store.AddUser(firstName: "Kind");
        child.phone_number = "+32470999999";
        _store.AddMember(family, parent, FamilyRoleType.guardian, FamilyMemberStatus.active);
        _store.AddMember(family, child, FamilyRoleType.child, FamilyMemberStatus.active);

        var result = await familyService.GetFamilyMembersAsync(family.family_id, parent.auth_user_id!.Value, FamilyMemberStatus.active);

        Assert.Equal("+32470123456", result.Members!.Single(m => m.UserId == parent.user_id).PhoneNumber);
        Assert.Null(result.Members!.Single(m => m.UserId == child.user_id).PhoneNumber);
    }
}
