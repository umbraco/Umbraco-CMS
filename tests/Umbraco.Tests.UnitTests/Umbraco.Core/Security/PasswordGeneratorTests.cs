using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Security;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Security;

[TestFixture]
public class PasswordGeneratorTests
{
    [Test]
    public void GeneratePassword_Satisfies_All_Configured_Requirements()
    {
        var configuration = new UserPasswordConfigurationSettings
        {
            RequiredLength = 10,
            RequireDigit = true,
            RequireLowercase = true,
            RequireUppercase = true,
            RequireNonLetterOrDigit = true,
        };
        var generator = new PasswordGenerator(configuration);

        // The generator is random, so repeat enough times to make a missing character class very likely to show up.
        for (var i = 0; i < 2000; i++)
        {
            var password = generator.GeneratePassword();

            Assert.That(password.Any(char.IsDigit), Is.True, $"No digit in '{password}'");
            Assert.That(password.Any(c => c is >= 'a' and <= 'z'), Is.True, $"No lowercase letter in '{password}'");
            Assert.That(password.Any(c => c is >= 'A' and <= 'Z'), Is.True, $"No uppercase letter in '{password}'");
            Assert.That(password.Any(c => !char.IsLetterOrDigit(c)), Is.True, $"No non-alphanumeric character in '{password}'");
        }
    }

    [Test]
    public void GeneratePassword_Only_Uses_Printable_Ascii()
    {
        var configuration = new UserPasswordConfigurationSettings
        {
            RequiredLength = 10,
            RequireDigit = true,
            RequireLowercase = true,
            RequireUppercase = true,
            RequireNonLetterOrDigit = true,
        };
        var generator = new PasswordGenerator(configuration);

        for (var i = 0; i < 2000; i++)
        {
            var password = generator.GeneratePassword();

            Assert.That(password.All(c => c is >= '!' and <= '~'), Is.True, $"Unexpected character in '{password}'");
        }
    }
}
