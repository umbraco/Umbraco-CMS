namespace Umbraco.Cms.Api.Management.ViewModels.Server;

/// <summary>
/// Represents the permissions the environment applies to every user, returned by the server information endpoint.
/// </summary>
public class EnvironmentPermissionsResponseModel
{
    /// <summary>
    /// Gets or sets the permission verbs the environment denies, for example <c>Umb.DocumentType.Create</c>. Any verb not
    /// listed is permitted.
    /// </summary>
    public IEnumerable<string> Denied { get; set; } = [];
}
