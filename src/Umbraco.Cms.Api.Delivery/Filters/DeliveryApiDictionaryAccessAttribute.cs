using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Umbraco.Cms.Core.DeliveryApi;

namespace Umbraco.Cms.Api.Delivery.Filters;

/// <summary>
///     Restricts an endpoint to requests that have access to the Dictionary APIs of the Delivery API.
/// </summary>
public sealed class DeliveryApiDictionaryAccessAttribute : TypeFilterAttribute
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DeliveryApiDictionaryAccessAttribute"/> class.
    /// </summary>
    public DeliveryApiDictionaryAccessAttribute()
        : base(typeof(DeliveryApiDictionaryAccessFilter))
    {
    }

    private sealed class DeliveryApiDictionaryAccessFilter : IActionFilter
    {
        private readonly IApiAccessService _apiAccessService;

        public DeliveryApiDictionaryAccessFilter(IApiAccessService apiAccessService)
            => _apiAccessService = apiAccessService;

        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (_apiAccessService.HasDictionaryAccess())
            {
                return;
            }

            context.Result = new UnauthorizedResult();
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}
