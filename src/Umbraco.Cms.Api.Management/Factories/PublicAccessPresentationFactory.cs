using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Member.Item;
using Umbraco.Cms.Api.Management.ViewModels.MemberGroup.Item;
using Umbraco.Cms.Api.Management.ViewModels.PublicAccess;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
/// Default implementation of <see cref="IPublicAccessPresentationFactory"/> that converts
/// <see cref="PublicAccessEntry"/> domain models to presentation response models and vice versa.
/// </summary>
public class PublicAccessPresentationFactory : IPublicAccessPresentationFactory
{
    private readonly IEntityService _entityService;
    private readonly IMemberService _memberService;
    private readonly IUmbracoMapper _mapper;
    private readonly IMemberPresentationFactory _memberPresentationFactory;
    private readonly IMemberGroupService _memberGroupService;

    /// <summary>
    /// Initializes a new instance of the <see cref="PublicAccessPresentationFactory"/> class.
    /// </summary>
    /// <param name="entityService">The entity service for resolving entity keys.</param>
    /// <param name="memberService">The member service for looking up members by username.</param>
    /// <param name="mapper">The Umbraco mapper for mapping entities to response models.</param>
    /// <param name="memberPresentationFactory">The member presentation factory for creating member item response models.</param>
    /// <param name="memberGroupService">The member group service for resolving member groups by name.</param>
    public PublicAccessPresentationFactory(
        IEntityService entityService,
        IMemberService memberService,
        IUmbracoMapper mapper,
        IMemberPresentationFactory memberPresentationFactory,
        IMemberGroupService memberGroupService)
    {
        _entityService = entityService;
        _memberService = memberService;
        _mapper = mapper;
        _memberPresentationFactory = memberPresentationFactory;
        _memberGroupService = memberGroupService;
    }

    /// <inheritdoc/>
    public async Task<Attempt<PublicAccessResponseModel?, PublicAccessOperationStatus>> CreatePublicAccessResponseModelAsync(PublicAccessEntry entry, Guid contentKey, CancellationToken cancellationToken)
    {
        Attempt<Guid> protectedNodeKeyAttempt = _entityService.GetKey(entry.ProtectedNodeId, UmbracoObjectTypes.Document);

        if (protectedNodeKeyAttempt.Success is false)
        {
            return Attempt.FailWithStatus<PublicAccessResponseModel?, PublicAccessOperationStatus>(PublicAccessOperationStatus.ContentNotFound, null);
        }

        Attempt<Guid> loginNodeKeyAttempt = _entityService.GetKey(entry.LoginNodeId, UmbracoObjectTypes.Document);
        Attempt<Guid> noAccessNodeKeyAttempt = _entityService.GetKey(entry.NoAccessNodeId, UmbracoObjectTypes.Document);

        if (loginNodeKeyAttempt.Success is false)
        {
            return Attempt.FailWithStatus<PublicAccessResponseModel?, PublicAccessOperationStatus>(PublicAccessOperationStatus.LoginNodeNotFound, null);
        }

        if (noAccessNodeKeyAttempt.Success is false)
        {
            return Attempt.FailWithStatus<PublicAccessResponseModel?, PublicAccessOperationStatus>(PublicAccessOperationStatus.ErrorNodeNotFound, null);
        }

        // unwrap the current public access setup for the client
        // - this API method is the single point of entry for both "modes" of public access (single user and role based)
        var usernames = entry.Rules
            .Where(rule => rule.RuleType == Constants.Conventions.PublicAccess.MemberUsernameRuleType)
            .Select(rule => rule.RuleValue)
            .WhereNotNull()
            .ToArray();

        Dictionary<string, IMember> membersByUsername = (await _memberService.GetByUsernamesAsync(usernames, cancellationToken))
            .DistinctBy(member => member.Username, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(member => member.Username, StringComparer.OrdinalIgnoreCase);

        var members = new List<MemberItemResponseModel>();
        foreach (var username in usernames)
        {
            if (membersByUsername.TryGetValue(username, out IMember? member))
            {
                members.Add(await _memberPresentationFactory.CreateItemResponseModelAsync(member));
            }
        }

        // Resolve groups via IMemberGroupService so custom implementations (e.g. backed by an external
        // user store) are honoured here, rather than going directly to IMemberRoleManager/IEntityService.
        var roleNames = entry.Rules
            .Where(rule => rule.RuleType == Constants.Conventions.PublicAccess.MemberRoleRuleType)
            .Select(rule => rule.RuleValue)
            .WhereNotNull()
            .ToArray();

        Dictionary<string, IMemberGroup> groupsByName = (await _memberGroupService.GetByNamesAsync(roleNames, cancellationToken))
            .Where(group => group.Name is not null)
            .ToDictionary(group => group.Name!, StringComparer.OrdinalIgnoreCase);

        var memberGroups = new List<MemberGroupItemResponseModel>();
        foreach (var roleName in roleNames)
        {
            if (groupsByName.TryGetValue(roleName, out IMemberGroup? group))
            {
                memberGroups.Add(_mapper.Map<MemberGroupItemResponseModel>(group)!);
            }
        }

        var responseModel = new PublicAccessResponseModel
        {
            Members = members.ToArray(),
            Groups = memberGroups.ToArray(),
            LoginDocument = new ReferenceByIdModel(loginNodeKeyAttempt.Result),
            ErrorDocument = new ReferenceByIdModel(noAccessNodeKeyAttempt.Result),
            IsProtectedByAncestor = protectedNodeKeyAttempt.Result != contentKey,
        };

        return Attempt.SucceedWithStatus<PublicAccessResponseModel?, PublicAccessOperationStatus>(PublicAccessOperationStatus.Success, responseModel);
    }

    /// <inheritdoc/>
    public PublicAccessEntrySlim CreatePublicAccessEntrySlim(PublicAccessRequestModel requestModel, Guid contentKey) =>
        new()
        {
            ContentId = contentKey,
            MemberGroupNames = requestModel.MemberGroupNames,
            MemberUserNames = requestModel.MemberUserNames,
            ErrorPageId = requestModel.ErrorDocument.Id,
            LoginPageId = requestModel.LoginDocument.Id,
        };
}
