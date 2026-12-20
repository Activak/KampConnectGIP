using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Data.Entity.Groups;

namespace KampConnect.Camp.Business.Logic.Mapping;

internal static class GroupMapper
{
    public static GroupDto ToDto(this Group group)
    {
        return new GroupDto(GroupId: group.group_id,
                            CampId: group.camp_id,
                            Name: group.name,
                            AgeMin: group.age_min,
                            AgeMax: group.age_max);
    }
}
