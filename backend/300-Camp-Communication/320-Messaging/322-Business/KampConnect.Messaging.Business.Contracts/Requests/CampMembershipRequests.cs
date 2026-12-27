namespace KampConnect.Messaging.Business.Contracts.Requests;

public record StaffAssign(Guid StaffAssignmentId, int TenantId, Guid CampId, Guid? GroupId, Guid StaffUserId);

public record StaffRevoke(Guid StaffAssignmentId, int TenantId, Guid CampId, Guid? GroupId, Guid StaffUserId);

public record ParticipantAdd(Guid ParticipantId, int TenantId, Guid CampId, Guid? GroupId, Guid ChildUserId);

/// <param name="MovedAt">Wanneer Camp het event verstuurde: bepaalt welke verplaatsing de laatste is.</param>
public record ParticipantMove(Guid ParticipantId, int TenantId, Guid CampId, Guid ToGroupId, Guid ChildUserId, DateTime MovedAt);

public record ParticipantRemove(Guid ParticipantId, int TenantId, Guid CampId, Guid? GroupId, Guid ChildUserId);

public record GuardianApprove(Guid ParticipantId, int TenantId, Guid CampId, Guid GuardianUserId);
