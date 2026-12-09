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

            Assert.IsTrue(password.Any(char.IsDigit), $"No digit in '{password}'");
            Assert.IsTrue(password.Any(c => c is >= 'a' and <= 'z'), $"No lowercase letter in '{password}'");
            Assert.IsTrue(password.Any(c => c is >= 'A' and <= 'Z'), $"No uppercase letter in '{password}'");
            Assert.IsTrue(password.Any(c => !char.IsLetterOrDigit(c)), $"No non-alphanumeric character in '{password}'");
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

            Assert.IsTrue(password.All(c => c is >= '!' and <= '~'), $"Unexpected character in '{password}'");
        }
    }
}
