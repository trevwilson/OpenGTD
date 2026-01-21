using OpenGTD.Features.Actions;
using OpenGTD.Features.Admin;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Auth;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Recurrence;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;

namespace OpenGTD.Web;

/// <summary>
/// Central API endpoint registration for the React frontend.
/// Delegates to feature-specific endpoint files for organization.
/// </summary>
public static class ApiEndpoints
{
    /// <summary>
    /// Maps all API endpoints to the application.
    /// Endpoints are organized by feature using extension methods.
    /// </summary>
    public static void MapApiEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api")
            .RequireAuthorization();

        // Actions
        api.MapActionsEndpoints();

        // Projects
        api.MapProjectsEndpoints();

        // Contexts
        api.MapContextsEndpoints();

        // Inbox
        api.MapInboxEndpoints();

        // Reference
        api.MapReferenceEndpoints();

        // Someday/Maybe
        api.MapSomedayMaybeEndpoints();

        // Recurrence
        api.MapRecurrenceEndpoints();

        // Admin (seed data)
        api.MapAdminEndpoints();

        // Attachments
        api.MapAttachmentEndpoints();

        // Auth (Clerk JWT -> PowerSync token exchange)
        api.MapAuthEndpoints();
    }
}
