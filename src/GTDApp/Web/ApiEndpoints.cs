using GTDApp.Features.Actions;
using GTDApp.Features.Admin;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;

namespace GTDApp.Web;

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
        var api = app.MapGroup("/api");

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

        // Admin (seed data)
        api.MapAdminEndpoints();

        // Attachments
        api.MapAttachmentEndpoints();
    }
}
