using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Management.Extensions;
using Umbraco.Cms.Api.Management.ViewModels.Content;
using Umbraco.Cms.Api.Management.ViewModels.Member;
using Umbraco.Cms.Api.Management.ViewModels.Member.Item;
using Umbraco.Cms.Api.Management.ViewModels.MemberType;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Factories;

/// <inheritdoc/>
internal sealed class MemberPresentationFactory : IMemberPresentationFactory
{
    private readonly IUmbracoMapper _umbracoMapper;
    private readonly IMemberService _memberService;
    private readonly IMemberTypeService _memberTypeService;
    private readonly ITwoFactorLoginService _twoFactorLoginService;
    private readonly IMemberGroupService _memberGroupService;
    private readonly DeliveryApiSettings _deliveryApiSettings;
    private readonly IExternalMemberService _externalMemberService;
    private IEnumerable<Guid>? _clientCredentialsMemberKeys;

    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Api.Management.Factories.MemberPresentationFactory"/> class.
    /// </summary>
    /// <param name="umbracoMapper">The mapper used for mapping objects within Umbraco.</param>
    /// <param name="memberService">Service for managing member entities.</param>
    /// <param name="memberTypeService">Service for managing member types.</param>
    /// <param name="twoFactorLoginService">Service for handling two-factor authentication for members.</param>
    /// <param name="memberGroupService">Service for managing member groups.</param>
    /// <param name="deliveryApiSettings">The configuration options for the Delivery API.</param>
    /// <param name="externalMemberService">Service for managing external-only members.</param>
    public MemberPresentationFactory(
        IUmbracoMapper umbracoMapper,
        IMemberService memberService,
        IMemberTypeService memberTypeService,
        ITwoFactorLoginService twoFactorLoginService,
        IMemberGroupService memberGroupService,
        IOptions<DeliveryApiSettings> deliveryApiSettings,
        IExternalMemberService externalMemberService)
    {
        _umbracoMapper = umbracoMapper;
        _memberService = memberService;
        _memberTypeService = memberTypeService;
        _twoFactorLoginService = twoFactorLoginService;
        _memberGroupService = memberGroupService;
        _deliveryApiSettings = deliveryApiSettings.Value;
        _externalMemberService = externalMemberService;
    }

    /// <inheritdoc/>
    public async Task<MemberResponseModel> CreateResponseModelAsync(IMember member, IUser currentUser)
    {
        MemberResponseModel responseModel = _umbracoMapper.Map<MemberResponseModel>(member)!;

        responseModel.IsTwoFactorEnabled = await _twoFactorLoginService.IsTwoFactorEnabledAsync(member.Key);
        responseModel.Kind = await GetMemberKindAsync(member.Key);
        IEnumerable<string> roles = await _memberService.GetAllRolesByUsernameAsync(member.Username, CancellationToken.None);

        // Get the member groups per role, so we can return the group keys
        responseModel.Groups = await GetGroupKeysAsync(roles);

        responseModel.ClearSensitiveValuesFor(currentUser);

        if (currentUser.HasAccessToSensitiveData() is false)
        {
            await RemoveSensitivePropertyValuesAsync(member, responseModel);
        }

        return responseModel;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<MemberResponseModel>> CreateMultipleAsync(IEnumerable<IMember> members, IUser currentUser)
    {
        var memberResponseModels = new List<MemberResponseModel>();
        foreach (IMember member in members)
        {
            memberResponseModels.Add(await CreateResponseModelAsync(member, currentUser));
        }

        return memberResponseModels;
    }

    /// <inheritdoc/>
    public MemberItemResponseModel CreateItemResponseModel(IMemberEntitySlim entity)
        => CreateItemResponseModel<IMemberEntitySlim>(entity);

    /// <inheritdoc/>
    public MemberItemResponseModel CreateItemResponseModel(IMember entity)
        => CreateItemResponseModel<IMember>(entity);

    /// <inheritdoc/>
    public async Task<MemberResponseModel> CreateExternalMemberResponseModelAsync(ExternalMemberIdentity member, IUser currentUser)
    {
        MemberResponseModel responseModel = await BuildExternalMemberResponseModelAsync(member);

        responseModel.ClearSensitiveValuesFor(currentUser);

        return responseModel;
    }

    private async Task<MemberResponseModel> BuildExternalMemberResponseModelAsync(ExternalMemberIdentity member)
    {
        IEnumerable<string> roles = await _externalMemberService.GetRolesAsync(member.Key, CancellationToken.None);
        IEnumerable<Guid> groupKeys = await GetGroupKeysAsync(roles);

        return new MemberResponseModel
        {
            Id = member.Key,
            Email = member.Email,
            Username = member.UserName,
            IsApproved = member.IsApproved,
            IsLockedOut = member.IsLockedOut,
            IsTwoFactorEnabled = false,
            FailedPasswordAttempts = 0,
            LastLoginDate = member.LastLoginDate.HasValue ? new DateTimeOffset(member.LastLoginDate.Value, TimeSpan.Zero) : null,
            LastLockoutDate = member.LastLockoutDate.HasValue ? new DateTimeOffset(member.LastLockoutDate.Value, TimeSpan.Zero) : null,
            LastPasswordChangeDate = null,
            Kind = MemberKind.ExternalOnly,
            Variants = [
                new MemberVariantResponseModel
                {
                    Name = member.Name ?? string.Empty,
                    CreateDate = new DateTimeOffset(member.CreateDate, TimeSpan.Zero),
                    UpdateDate = new DateTimeOffset(member.UpdateDate, TimeSpan.Zero),
                }
            ],
            Values = Enumerable.Empty<MemberValueResponseModel>(),
            MemberType = new MemberTypeReferenceResponseModel(),
            Groups = groupKeys,
            ProfileData = member.ProfileData,
        };
    }

    /// <inheritdoc/>
    public MemberItemResponseModel CreateExternalMemberItemResponseModel(ExternalMemberIdentity member) =>
        new()
        {
            Id = member.Key,
            MemberType = new MemberTypeReferenceResponseModel(),
            Variants = [new VariantItemResponseModel { Name = member.Name.IsNullOrWhiteSpace() ? member.UserName : member.Name!, Culture = null }],
            Kind = MemberKind.ExternalOnly,
        };

    /// <inheritdoc/>
    public MemberResponseModel CreateFilterItemResponseModel(MemberFilterItem item, IUser currentUser)
    {
        MemberResponseModel responseModel = BuildFilterItemResponseModel(item);

        responseModel.ClearSensitiveValuesFor(currentUser);

        return responseModel;
    }

    private static MemberResponseModel BuildFilterItemResponseModel(MemberFilterItem item) =>
        new()
        {
            Id = item.Key,
            Email = item.Email,
            Username = item.UserName,
            IsApproved = item.IsApproved,
            IsLockedOut = item.IsLockedOut,
            LastLoginDate = item.LastLoginDate.HasValue ? new DateTimeOffset(item.LastLoginDate.Value, TimeSpan.Zero) : null,
            LastLockoutDate = item.LastLockoutDate.HasValue ? new DateTimeOffset(item.LastLockoutDate.Value, TimeSpan.Zero) : null,
            LastPasswordChangeDate = item.LastPasswordChangeDate.HasValue ? new DateTimeOffset(item.LastPasswordChangeDate.Value, TimeSpan.Zero) : null,
            Kind = item.Kind,
            Variants = [new MemberVariantResponseModel { Name = item.Name ?? string.Empty }],
            Values = [],
            MemberType = new MemberTypeReferenceResponseModel
            {
                Id = item.MemberTypeKey ?? Guid.Empty,
                Icon = item.MemberTypeIcon ?? string.Empty,
            },
            Groups = item.Groups,
        };

    private MemberItemResponseModel CreateItemResponseModel<T>(T entity)
        where T : ITreeEntity
        => new()
        {
            Id = entity.Key,
            MemberType = _umbracoMapper.Map<MemberTypeReferenceResponseModel>(entity)!,
            Variants = CreateVariantsItemResponseModels(entity),
            Kind = GetMemberKindAsync(entity.Key).GetAwaiter().GetResult(),
        };

    private static IEnumerable<VariantItemResponseModel> CreateVariantsItemResponseModels(ITreeEntity entity)
        =>
        [
            new VariantItemResponseModel
            {
                Name = entity.Name ?? string.Empty,
                Culture = null,
            }
        ];

    private async Task RemoveSensitivePropertyValuesAsync(IMember member, MemberResponseModel responseModel)
    {
        IMemberType memberType = await _memberTypeService.GetAsync(member.ContentType.Key)
                                 ?? throw new InvalidOperationException($"The member type {member.ContentType.Alias} could not be found");

        var sensitivePropertyAliases = memberType.GetSensitivePropertyTypeAliases().ToArray();

        // remove all properties whose property types are flagged as sensitive
        responseModel.Values = responseModel.Values
            .Where(valueModel => sensitivePropertyAliases.InvariantContains(valueModel.Alias) is false)
            .ToArray();
    }

    private async Task<Guid[]> GetGroupKeysAsync(IEnumerable<string> roles)
    {
        var groupKeys = new List<Guid>();
        foreach (var role in roles)
        {
            IMemberGroup? group = await _memberGroupService.GetByNameAsync(role, CancellationToken.None);
            if (group is not null)
            {
                groupKeys.Add(group.Key);
            }
        }

        return groupKeys.ToArray();
    }

    private async Task<MemberKind> GetMemberKindAsync(Guid key)
    {
        if (_clientCredentialsMemberKeys is null)
        {
            IEnumerable<string> clientCredentialsMemberUserNames = _deliveryApiSettings
                                                                       .MemberAuthorization?
                                                                       .ClientCredentialsFlow?
                                                                       .AssociatedMembers
                                                                       .Select(m => m.UserName).ToArray()
                                                                   ?? [];

            var clientCredentialsMemberKeys = new List<Guid>();
            foreach (var userName in clientCredentialsMemberUserNames)
            {
                IMember? member = await _memberService.GetByUsernameAsync(userName, CancellationToken.None);
                if (member is not null)
                {
                    clientCredentialsMemberKeys.Add(member.Key);
                }
            }

            _clientCredentialsMemberKeys = clientCredentialsMemberKeys;
        }

        return _clientCredentialsMemberKeys.Contains(key) ? MemberKind.Api : MemberKind.Default;
    }
}
