using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

[ApiController]
[Route("api/camps/{campId:guid}/participants")]
[Authorize(Policy = CampPolicies.CampStaff)]
public class ParticipantsController(IParticipantService participantService) : CampControllerBase
{
    #region Participants
    [HttpGet]
    public Task<IActionResult> GetParticipants(Guid campId, [FromQuery] Guid? groupId, CancellationToken ct = default) =>
        Execute(user => participantService.GetParticipantsAsync(user, campId, groupId, ct), r => Ok(r.Participants));

    [HttpPost]
    public Task<IActionResult> AddParticipant(Guid campId, ParticipantCreate request, CancellationToken ct = default) =>
        Execute(user => participantService.AddParticipantAsync(user, campId, request, ct),
            r => Created($"/api/camps/{campId}/participants/{r.Participant!.ParticipantId}", r.Participant));

    // Kind naar een andere groep verplaatsen
    [HttpPatch("{participantId:guid}")]
    public Task<IActionResult> MoveParticipant(Guid campId, Guid participantId, ParticipantMove request, CancellationToken ct = default) =>
        Execute(user => participantService.MoveParticipantAsync(user, campId, participantId, request, ct), r => Ok(r.Participant));

    [HttpDelete("{participantId:guid}")]
    public Task<IActionResult> RemoveParticipant(Guid campId, Guid participantId, CancellationToken ct = default) =>
        Execute(user => participantService.RemoveParticipantAsync(user, campId, participantId, ct), _ => NoContent());
    #endregion
}
