using Microsoft.AspNetCore.Authentication;

namespace Umbraco.Cms.Api.Management.Security;

/// <summary>
/// Represents a configuration scheme for an external login provider used in the Umbraco back office.
/// </summary>
[Obsolete("Use BackOfficeExternalLoginProviderScheme instead. Scheduled for removal in Umbraco 21.")]
public class BackOfficeExternaLoginProviderScheme : BackOfficeExternalLoginProviderScheme
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BackOfficeExternaLoginProviderScheme"/> class with the specified external login provider and optional authentication scheme.
    /// </summary>
    /// <param name="externalLoginProvider">The <see cref="BackOfficeExternalLoginProvider"/> instance representing the external login provider.</param>
    /// <param name="authenticationScheme">An optional <see cref="AuthenticationScheme"/> to use for authentication; can be <c>null</c>.</param>
    public BackOfficeExternaLoginProviderScheme(
        BackOfficeExternalLoginProvider externalLoginProvider,
        AuthenticationScheme? authenticationScheme)
        : base(externalLoginProvider, authenticationScheme)
    {
    }
}
