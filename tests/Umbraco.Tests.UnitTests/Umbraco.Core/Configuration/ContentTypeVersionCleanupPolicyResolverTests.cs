using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Configuration;

[TestFixture]
public class ContentTypeVersionCleanupPolicyResolverTests
{
    private const string GlobalSection = "Umbraco:CMS:Content:ContentVersionCleanupPolicy";
    private const string ArticleSection = $"{GlobalSection}:ContentTypes:article";

    private static readonly string[] _rules = typeof(ContentVersionRetentionRules).GetProperties()
        .Where(x => x.GetMethod!.IsStatic is false)
        .Select(x => x.Name)
        .ToArray();

    [Test]
    public void Resolve_UnlockedRule_UsesTheSavedValueThenTheContentTypeDefaultThenTheGlobalValue([ValueSource(nameof(_rules))] string rule)
    {
        (var global, var configured, var saved) = GetValues(rule);
        (string, string?)[] settings = [($"{GlobalSection}:{rule}", global), ($"{ArticleSection}:{rule}", configured)];

        Assert.Multiple(() =>
        {
            Assert.That(ResolveRule(saved, rule, settings), Is.EqualTo(saved));
            Assert.That(ResolveRule(null, rule, settings), Is.EqualTo(configured));
            Assert.That(ResolveRule(null, rule, settings[0]), Is.EqualTo(global));
        });
    }

    [Test]
    public void Resolve_LockedRule_IgnoresTheSavedValue([ValueSource(nameof(_rules))] string rule)
    {
        (var global, var configured, var saved) = GetValues(rule);

        Assert.Multiple(() =>
        {
            Assert.That(
                ResolveRule(saved, rule, ($"{GlobalSection}:{rule}", global), ($"{ArticleSection}:{rule}", configured), ($"{ArticleSection}:{rule}Locked", "true")),
                Is.EqualTo(configured));
            Assert.That(
                ResolveRule(saved, rule, ($"{GlobalSection}:{rule}", global), ($"{ArticleSection}:{rule}Locked", "true")),
                Is.EqualTo(global),
                "A locked rule without a value uses the global one.");
        });
    }

    [Test]
    public void Resolve_LockedRuleThatIsNotSetAnywhere_IsOff()
    {
        var saved = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepWithinMonthly = CalendarDuration.FromDays(99) } };

        ContentTypeVersionCleanupPolicy policy = Resolve(saved, settings => settings.KeepWithinMonthlyLocked = true);

        Assert.That(policy.Rules.KeepWithinMonthly, Is.EqualTo(CalendarDuration.FromDays(0)));
    }

    [Test]
    public void Resolve_LockRemovedInCode_UsesTheSavedValueAgain()
    {
        var saved = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepLast = 50 } };
        (string, string?)[] settings = [($"{ArticleSection}:KeepLast", "10"), ($"{ArticleSection}:KeepLastLocked", "true")];

        Assert.Multiple(() =>
        {
            Assert.That(Resolve(saved, null, settings).Rules.KeepLast, Is.EqualTo(10));
            Assert.That(Resolve(saved, x => x.KeepLast = 20, settings).Rules.KeepLast, Is.EqualTo(20), "Code can change a rule that configuration locks.");
            Assert.That(Resolve(saved, x => x.KeepLastLocked = false, settings).Rules.KeepLast, Is.EqualTo(50));
        });
    }

    [Test]
    public void Resolve_ConfiguredWithNullCoalescingAssignment_IsADefaultForTheSavedValue()
    {
        var saved = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepLast = 5 } };

        Assert.Multiple(() =>
        {
            Assert.That(Resolve(saved, x => x.KeepLast ??= 20).Rules.KeepLast, Is.EqualTo(5));
            Assert.That(Resolve(null, x => x.KeepLast ??= 20).Rules.KeepLast, Is.EqualTo(20));
        });
    }

    [TestCase(null, false, ExpectedResult = false)]
    [TestCase(null, true, ExpectedResult = true)]
    [TestCase(false, true, ExpectedResult = false)]
    [TestCase(true, false, ExpectedResult = true)]
    public bool Resolve_PreventCleanup_ConfiguredValueReplacesTheSavedOne(bool? configured, bool saved)
        => Resolve(new HistoryCleanup { PreventCleanup = saved }, x => x.PreventCleanup = configured).PreventCleanup;

    [Test]
    public void Resolve_LockAll_UsesTheGlobalRulesWhateverIsSaved()
    {
        (string, string?)[] global = [($"{GlobalSection}:KeepLast", "5"), ($"{GlobalSection}:KeepWithinMonthly", "P1Y")];
        HistoryCleanup saved = SavedPolicyWithEverySetting();

        ContentTypeVersionCleanupPolicy policy = Resolve(saved, settings => settings.LockAll(), global);

        Assert.Multiple(() =>
        {
            Assert.That(policy.PreventCleanup, Is.False);
            Assert.That(policy.Rules, Is.EqualTo(AllOff() with
            {
                KeepLast = 5,
                KeepWithin = CalendarDuration.FromDays(7),
                KeepWithinDaily = CalendarDuration.FromDays(90),
                KeepWithinMonthly = new CalendarDuration(years: 1),
            }));
        });
    }

    [Test]
    public void Resolve_LockAllWithPreventCleanup_KeepsPreventingCleanup()
        => Assert.That(
            Resolve(null, settings =>
            {
                settings.PreventCleanup = true;
                settings.LockAll();
            }).PreventCleanup,
            Is.True);

    [Test]
    public void Resolve_KeepNoneAndLockAll_LeaveOnlyTheRulesThatAreSet([Values] bool lockFirst)
    {
        ContentTypeVersionCleanupPolicy policy = Resolve(
            SavedPolicyWithEverySetting(),
            settings =>
            {
                if (lockFirst)
                {
                    settings.LockAll();
                }

                settings.KeepNone();
                settings.KeepLast = 10;

                if (lockFirst is false)
                {
                    settings.LockAll();
                }
            });

        Assert.That(policy.Rules, Is.EqualTo(AllOff() with { KeepLast = 10 }));
    }

    [Test]
    public void KeepNone_LeavesTheLocksAndPreventCleanup()
    {
        var settings = new ContentTypeVersionCleanupPolicySettings { KeepLastLocked = true };

        settings.KeepNone();

        Assert.Multiple(() =>
        {
            Assert.That(settings.PreventCleanup, Is.Null);
            Assert.That(settings.KeepLastLocked, Is.True);
            Assert.That(settings.KeepDailyLocked, Is.False);
        });
    }

    [Test]
    public void LockAll_LocksEveryRule()
    {
        var settings = new ContentTypeVersionCleanupPolicySettings();

        settings.LockAll();

        Assert.That(
            _rules.Where(rule => typeof(ContentTypeVersionCleanupPolicySettings).GetProperty($"{rule}Locked")!.GetValue(settings) is false),
            Is.Empty);
    }

    [Test]
    public void Resolve_WithoutContentType_ReturnsTheGlobalPolicy()
    {
        ContentTypeVersionCleanupPolicy policy = CreateSut(null, ($"{GlobalSection}:KeepLast", "5")).Resolve(null);

        Assert.Multiple(() =>
        {
            Assert.That(policy.PreventCleanup, Is.False);
            Assert.That(policy.Rules.KeepLast, Is.EqualTo(5));
        });
    }

    [Test]
    public void Resolve_InvalidSavedRule_PreventsCleanupAndReturnsTheErrors()
    {
        var weeks = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepWithin = new CalendarDuration(weeks: 2) } };
        var negative = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepDaily = -5 } };

        Assert.Multiple(() =>
        {
            AssertInvalid(Resolve(weeks), nameof(ContentVersionRetentionRules.KeepWithin));
            AssertInvalid(Resolve(negative), nameof(ContentVersionRetentionRules.KeepDaily));
        });
    }

    [Test]
    public void Resolve_InvalidRuleSetInCode_PreventsCleanupAndReturnsTheErrors()
        => AssertInvalid(Resolve(null, settings => settings.KeepLast = -2), nameof(ContentVersionRetentionRules.KeepLast));

    [Test]
    public void Resolve_InvalidSavedRuleThatIsLocked_IsIgnored()
    {
        var saved = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepLast = -5 } };

        ContentTypeVersionCleanupPolicy policy = Resolve(saved, settings => settings.KeepLastLocked = true);

        Assert.That(policy.ValidationErrors, Is.Empty);
    }

    [Test]
    public void Resolve_InvalidGlobalSettings_Throws()
        => Assert.Throws<OptionsValidationException>(() => Resolve(null, null, ($"{GlobalSection}:KeepLast", "-2")));

    private static void AssertInvalid(ContentTypeVersionCleanupPolicy policy, string rule)
    {
        Assert.That(policy.PreventCleanup, Is.True);
        Assert.That(policy.ValidationErrors.Single(), Does.Contain(rule));
    }

    private static (string Global, string Configured, string Saved) GetValues(string rule)
        => typeof(ContentVersionRetentionRules).GetProperty(rule)!.PropertyType == typeof(int?) ? ("11", "22", "33") : ("P11D", "P22D", "P33D");

    private static string? ResolveRule(string? saved, string rule, params (string Key, string? Value)[] settings)
    {
        object? value = saved is null ? null : saved[0] == 'P' ? CalendarDuration.Parse(saved) : int.Parse(saved);
        var rules = new ContentVersionRetentionRules();
        typeof(ContentVersionRetentionRules).GetProperty(rule)!.SetValue(rules, value);

        ContentTypeVersionCleanupPolicy policy = Resolve(new HistoryCleanup { Rules = rules }, null, settings);

        return typeof(ContentVersionRetentionRules).GetProperty(rule)!.GetValue(policy.Rules)?.ToString();
    }

    private static ContentTypeVersionCleanupPolicy Resolve(
        HistoryCleanup? saved,
        Action<ContentTypeVersionCleanupPolicySettings>? configure = null,
        params (string Key, string? Value)[] settings)
        => CreateSut(configure, settings).Resolve(Mock.Of<IContentType>(x => x.Alias == "article" && x.HistoryCleanup == saved));

    private static IContentTypeVersionCleanupPolicyResolver CreateSut(
        Action<ContentTypeVersionCleanupPolicySettings>? configure,
        params (string Key, string? Value)[] settings)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(x => x.Key, x => x.Value))
            .Build();

        var services = new ServiceCollection();
        services.AddOptions<ContentSettings>().Bind(configuration.GetSection("Umbraco:CMS:Content")).ValidateDataAnnotations();
        services.AddSingleton<IValidateOptions<ContentTypeVersionCleanupPolicySettings>>(new DataAnnotationValidateOptions<ContentTypeVersionCleanupPolicySettings>(null));
        services.AddTransient<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>, ContentTypeVersionCleanupPolicySettingsFactory>();
        services.AddTransient<IContentTypeVersionCleanupPolicyResolver, ContentTypeVersionCleanupPolicyResolver>();
        if (configure is not null)
        {
            services.Configure("article", configure);
        }

        return services.BuildServiceProvider().GetRequiredService<IContentTypeVersionCleanupPolicyResolver>();
    }

    private static ContentVersionRetentionRules AllOff()
    {
        var settings = new ContentTypeVersionCleanupPolicySettings();
        settings.KeepNone();
        return settings.GetRetentionRules();
    }

    private static HistoryCleanup SavedPolicyWithEverySetting() => new()
    {
        PreventCleanup = true,
        Rules = new ContentVersionRetentionRules
        {
            KeepLast = 99,
            KeepHourly = 99,
            KeepDaily = 99,
            KeepWeekly = 99,
            KeepMonthly = 99,
            KeepYearly = 99,
            KeepWithin = CalendarDuration.FromDays(99),
            KeepWithinHourly = CalendarDuration.FromDays(99),
            KeepWithinDaily = CalendarDuration.FromDays(99),
            KeepWithinWeekly = CalendarDuration.FromDays(99),
            KeepWithinMonthly = CalendarDuration.FromDays(99),
            KeepWithinYearly = CalendarDuration.FromDays(99),
        },
    };
}
