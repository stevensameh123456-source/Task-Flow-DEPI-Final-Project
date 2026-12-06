namespace TaskFlow.Web.Controllers;

public class InvitationsController : AppController
{
    private readonly IInvitationService _invitations;

    public InvitationsController(IInvitationService invitations) => _invitations = invitations;

    /// <summary>The link that is sent to an invited person: /Invitations/Accept?token=...</summary>
    [HttpGet]
    public IActionResult Accept(string? token)
    {
        ViewBag.Token = token ?? string.Empty;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Accept(AcceptInvitationDto dto)
    {
        var workspaceId = await _invitations.AcceptAsync(UserId, UserEmail, dto);
        Success("Welcome! You joined the workspace.");
        return RedirectToAction("Details", "Workspaces", new { id = workspaceId });
    }

    [HttpPost]
    public async Task<IActionResult> Revoke(int workspaceId, int invitationId)
    {
        await _invitations.RevokeAsync(workspaceId, UserId, invitationId);
        Success("The invitation was revoked.");
        return RedirectToAction("Details", "Workspaces", new { id = workspaceId, tab = "invitations" });
    }
}
