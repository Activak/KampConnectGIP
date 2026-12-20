using KampConnect.Camp.Business.Contracts.ClassTypes;

namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>POST /api/camps/{campId}/staff (zonder GroupId = hele kamp)</summary>
public record StaffAssignmentCreate(Guid StaffUserId, Guid? GroupId, StaffRole? StaffRole);
