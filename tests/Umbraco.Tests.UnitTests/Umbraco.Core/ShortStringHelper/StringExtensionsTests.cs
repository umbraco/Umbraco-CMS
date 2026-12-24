// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using NUnit.Framework;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.ShortStringHelper;

[TestFixture]
public class StringExtensionsTests
{
    private readonly IShortStringHelper _mockShortStringHelper = new MockShortStringHelper();

    [TestCase("hello-world.png", "Hello World")]
    [TestCase("hello-world .png", "Hello World")]
    [TestCase("_hello-world __1.png", "Hello World 1")]
    public void To_Friendly_Name(string first, string second) => Assert.That(second, Is.EqualTo(first.ToFriendlyName()));

    [TestCase("hello", "world", false)]
    [TestCase("hello", "hello", true)]
    [TestCase("hellohellohellohellohellohellohello", "hellohellohellohellohellohellohelloo", false)]
    [TestCase(
        "hellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohello",
        "hellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohelloo",
        false)]
    [TestCase(
        "hellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohello",
        "hellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohellohello",
        true)]
    public void String_To_Guid(string first, string second, bool result)
    {
        Debug.Print("First: " + first.ToGuid());
        Debug.Print("Second: " + second.ToGuid());
        Assert.That(first.ToGuid() == second.ToGuid(), Is.EqualTo(result));
    }

    [TestCase("hello.txt", "hello")]
    [TestCase("this.is.a.Txt", "this.is.a")]
    [TestCase("this.is.not.a. Txt", "this.is.not.a. Txt")]
    [TestCase("not a file", "not a file")]
    public void Strip_File_Extension(string input, string result)
    {
        var stripped = input.StripFileExtension();
        Assert.That(result, Is.EqualTo(stripped));
    }

    [TestCase("../wtf.js?x=wtf", ".js")]
    [TestCase(".htaccess", ".htaccess")]
    [TestCase("path/to/file/image.png", ".png")]
    [TestCase("c:\\abc\\def\\ghi.jkl", ".jkl")]
    [TestCase("/root/folder.name/file.ext", ".ext")]
    [TestCase("http://www.domain.com/folder/name/file.txt", ".txt")]
    [TestCase("i/don't\\have\\an/extension", "")]
    [TestCase("https://some.where/path/to/file.ext?query=this&more=that", ".ext")]
    [TestCase("double_query.string/file.ext?query=abc?something.else", ".ext")]
    [TestCase("test.tar.gz", ".gz")]
    [TestCase("wierd.file,but._legal", "._legal")]
    [TestCase("one_char.x", ".x")]
    public void Get_File_Extension(string input, string result)
    {
        var extension = input.GetFileExtension();
        Assert.That(extension, Is.EqualTo(result));
    }

    [TestCase("'+alert(1234)+'", "+alert1234+")]
    [TestCase("'+alert(56+78)+'", "+alert56+78+")]
    [TestCase("{{file}}", "file")]
    [TestCase("'+alert('hello')+'", "+alerthello+")]
    [TestCase("Test", "Test")]
    public void Clean_From_XSS(string input, string result)
    {
        var cleaned = input.CleanForXss();
        Assert.That(result, Is.EqualTo(cleaned));
    }

    [TestCase("Hello this is my string", " string", "Hello this is my")]
    [TestCase("Hello this is my string strung", " string", "Hello this is my string strung")]
    [TestCase("Hello this is my string string", " string", "Hello this is my")]
    [TestCase("Hello this is my string string", "g", "Hello this is my string strin")]
    [TestCase("Hello this is my string string", "ello this is my string string", "H")]
    [TestCase("Hello this is my string string", "Hello this is my string string", "")]
    public void TrimEnd(string input, string forTrimming, string shouldBe)
    {
        var trimmed = input.TrimEnd(forTrimming);
        Assert.That(trimmed, Is.EqualTo(shouldBe));
    }

    [TestCase("Hello this is my string", "hello", " this is my string")]
    [TestCase("Hello this is my string", "Hello this", " is my string")]
    [TestCase("Hello this is my string", "Hello this is my ", "string")]
    [TestCase("Hello this is my string", "Hello this is my string", "")]
    public void TrimStart(string input, string forTrimming, string shouldBe)
    {
        var trimmed = input.TrimStart(forTrimming);
        Assert.That(trimmed, Is.EqualTo(shouldBe));
    }

    [TestCase(
        "Hello this is my string",
        "hello",
        "replaced",
        "replaced this is my string",
        StringComparison.CurrentCultureIgnoreCase)]
    [TestCase(
        "Hello this is hello my string",
        "hello",
        "replaced",
        "replaced this is replaced my string",
        StringComparison.CurrentCultureIgnoreCase)]
    [TestCase(
        "Hello this is my string",
        "nonexistent",
        "replaced",
        "Hello this is my string",
        StringComparison.CurrentCultureIgnoreCase)]
    [TestCase(
        "Hellohello this is my string",
        "hello",
        "replaced",
        "replacedreplaced this is my string",
        StringComparison.CurrentCultureIgnoreCase)]

    // Ensure replacing with the same string doesn't cause infinite loop.
    [TestCase(
        "Hello this is my string",
        "hello",
        "hello",
        "hello this is my string",
        StringComparison.CurrentCultureIgnoreCase)]
    public void ReplaceWithStringComparison(
        string input,
        string oldString,
        string newString,
        string shouldBe,
        StringComparison stringComparison)
    {
        var replaced = input.Replace(oldString, newString, stringComparison);
        Assert.That(replaced, Is.EqualTo(shouldBe));
    }

    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("x", "X")]
    [TestCase("xyzT", "XyzT")]
    [TestCase("XyzT", "XyzT")]
    public void ToFirstUpper(string input, string expected)
    {
        var output = input.ToFirstUpper();
        Assert.That(output, Is.EqualTo(expected));
    }

    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("X", "x")]
    [TestCase("XyZ", "xyZ")]
    [TestCase("xyZ", "xyZ")]
    public void ToFirstLower(string input, string expected)
    {
        var output = input.ToFirstLower();
        Assert.That(output, Is.EqualTo(expected));
    }

    [TestCase("pineapple", new[] { "banana", "apple", "blueberry", "strawberry" }, StringComparison.CurrentCulture, true)]
    [TestCase("PINEAPPLE", new[] { "banana", "apple", "blueberry", "strawberry" }, StringComparison.CurrentCulture, false)]
    [TestCase("pineapple", new[] { "banana", "Apple", "blueberry", "strawberry" }, StringComparison.CurrentCulture, false)]
    [TestCase("pineapple", new[] { "banana", "Apple", "blueberry", "strawberry" }, StringComparison.OrdinalIgnoreCase, true)]
    [TestCase("pineapple", new[] { "banana", "blueberry", "strawberry" }, StringComparison.OrdinalIgnoreCase, false)]
    [TestCase("Strawberry unicorn pie", new[] { "Berry" }, StringComparison.OrdinalIgnoreCase, true)]
    [TestCase("empty pie", new string[0], StringComparison.OrdinalIgnoreCase, false)]
    public void ContainsAny(string haystack, IEnumerable<string> needles, StringComparison comparison, bool expected)
    {
        var output = haystack.ContainsAny(needles, comparison);
        Assert.That(output, Is.EqualTo(expected));
    }

    [TestCase("", true)]
    [TestCase(" ", true)]
    [TestCase("\r\n\r\n", true)]
    [TestCase("\r\n", true)]
    [TestCase(
        @"
        Hello
        ",
        false)]
    [TestCase(null, true)]
    [TestCase("a", false)]
    [TestCase("abc", false)]
    [TestCase("abc   ", false)]
    [TestCase("   abc", false)]
    [TestCase("   abc   ", false)]
    public void IsNullOrWhiteSpace(string value, bool expected)
    {
        // Act
        var result = value.IsNullOrWhiteSpace();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase("hello", "aGVsbG8")]
    [TestCase("tad", "dGFk")]
    [TestCase("AmqGr+Fd!~ééé", "QW1xR3IrRmQhfsOpw6nDqQ")]
    public void UrlTokenEncoding(string value, string expected)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Console.WriteLine("base64: " + Convert.ToBase64String(bytes));
        var encoded = bytes.UrlTokenEncode();
        Assert.That(encoded, Is.EqualTo(expected));

        var backBytes = encoded.UrlTokenDecode();
        var backString = Encoding.UTF8.GetString(backBytes);
        Assert.That(backString, Is.EqualTo(value));
    }

    // FORMAT STRINGS

    // note: here we just ensure that the proper helper gets called properly
    // but the "legacy" tests have moved to the legacy helper tests
    [Test]
    public void ToUrlAlias()
    {
        var output = "JUST-ANYTHING".ToUrlSegment(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("URL-SEGMENT::JUST-ANYTHING"));
    }

    [Test]
    public void FormatUrl()
    {
        var output = "JUST-ANYTHING".ToUrlSegment(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("URL-SEGMENT::JUST-ANYTHING"));
    }

    [Test]
    public void ToUmbracoAlias()
    {
        var output = "JUST-ANYTHING".ToSafeAlias(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("SAFE-ALIAS::JUST-ANYTHING"));
    }

    [Test]
    public void ToSafeAlias()
    {
        var output = "JUST-ANYTHING".ToSafeAlias(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("SAFE-ALIAS::JUST-ANYTHING"));
    }

    [Test]
    public void ToSafeAliasWithCulture()
    {
        var output = "JUST-ANYTHING".ToSafeAlias(_mockShortStringHelper, null);
        Assert.That(output, Is.EqualTo("SAFE-ALIAS-CULTURE::JUST-ANYTHING"));
    }

    [Test]
    public void ToUrlSegment()
    {
        var output = "JUST-ANYTHING".ToUrlSegment(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("URL-SEGMENT::JUST-ANYTHING"));
    }

    [Test]
    public void ToUrlSegmentWithCulture()
    {
        var output = "JUST-ANYTHING".ToUrlSegment(_mockShortStringHelper, null);
        Assert.That(output, Is.EqualTo("URL-SEGMENT-CULTURE::JUST-ANYTHING"));
    }

    [Test]
    public void ToSafeFileName()
    {
        var output = "JUST-ANYTHING".ToSafeFileName(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("SAFE-FILE-NAME::JUST-ANYTHING"));
    }

    [Test]
    public void ToSafeFileNameWithCulture()
    {
        var output = "JUST-ANYTHING".ToSafeFileName(_mockShortStringHelper, null);
        Assert.That(output, Is.EqualTo("SAFE-FILE-NAME-CULTURE::JUST-ANYTHING"));
    }

    [Test]
    public void ConvertCase()
    {
        var output = "JUST-ANYTHING".ToCleanString(_mockShortStringHelper, CleanStringType.Unchanged);
        Assert.That(output, Is.EqualTo("CLEAN-STRING-A::JUST-ANYTHING"));
    }

    [Test]
    public void SplitPascalCasing()
    {
        var output = "JUST-ANYTHING".SplitPascalCasing(_mockShortStringHelper);
        Assert.That(output, Is.EqualTo("SPLIT-PASCAL-CASING::JUST-ANYTHING"));
    }

    [Test] // can't do cases with an IDictionary
    public void ReplaceManyWithCharMap()
    {
        const string input = "télévisiön tzvâr ßup &nbsp; pof";
        const string expected = "television tzvar ssup   pof";
        IDictionary<string, string> replacements = new Dictionary<string, string>
        {
            { "é", "e" },
            { "ö", "o" },
            { "â", "a" },
            { "ß", "ss" },
            { "&nbsp;", " " },
        };
        var output = input.ReplaceMany(replacements);
        Assert.That(output, Is.EqualTo(expected));
    }

    [TestCase("val$id!ate|this|str'ing", "$!'", '-', "val-id-ate|this|str-ing")]
    [TestCase("val$id!ate|this|str'ing", "$!'", '*', "val*id*ate|this|str*ing")]
    [TestCase("val$id!ate|this|str'ing", "95", '*', "val$id!ate|this|str'ing")]
    [TestCase("$value", "$", '-', "-value")]
    [TestCase("value$", "$", '-', "value-")]
    [TestCase("$", "$", '-', "-")]
    [TestCase("a$$b", "$", '-', "a--b")]
    [TestCase("a$!b", "$!", '-', "a--b")]
    [TestCase("$!$", "$!", '-', "---")]
    [TestCase("", "$", '-', "")]
    [TestCase("value$", "", '-', "value$")]
    [TestCase("a$b$c", "$$$", '-', "a-b-c")]
    [TestCase("a$b-c", "$-", '-', "a-b-c")]
    [TestCase("a$b-c", "$", '-', "a-b-c")]
    [TestCase("télévisiön", "éö", '-', "t-l-visi-n")]
    [TestCase("a1b2c3d4e5f6g7h", "1234567", '-', "a-b-c-d-e-f-g-h")]
    [TestCase("ab", "$!'&#%^*()", '-', "ab")]
    [TestCase("a😀b$", "$", '-', "a😀b-")]
    public void ReplaceManyByOneChar(string input, string toReplace, char replacement, string expected)
    {
        var output = input.ReplaceMany(toReplace.ToArray(), replacement);
        Assert.That(output, Is.EqualTo(expected));
    }

    [TestCase("nothing to replace", "$")]
    [TestCase("nothing to replace", "")]
    [TestCase("", "$")]
    public void Can_Replace_Many_By_One_Char_Returning_Original_Instance_When_Nothing_Matches(string input, string toReplace)
    {
        var output = input.ReplaceMany(toReplace.ToArray(), '-');
        Assert.That(output, Is.SameAs(input));
    }

    [Test]
    public void Cannot_Replace_Many_By_One_Char_With_Null_Text()
    {
        ArgumentNullException? exception =
            Assert.Throws<ArgumentNullException>(() => ((string)null!).ReplaceMany(['$'], '-'));
        Assert.That(exception?.ParamName, Is.EqualTo("text"));
    }

    [Test]
    public void Cannot_Replace_Many_By_One_Char_With_Null_Chars()
    {
        ArgumentNullException? exception =
            Assert.Throws<ArgumentNullException>(() => "value$".ReplaceMany(null!, '-'));
        Assert.That(exception?.ParamName, Is.EqualTo("chars"));
    }

    [TestCase("test to test", "test", "release", "release to test")]
    [TestCase("nothing to do", "test", "release", "nothing to do")]
    public void ReplaceFirst(string input, string search, string replacement, string expected)
    {
        var output = input.ReplaceFirst(search, replacement);
        Assert.That(output, Is.EqualTo(expected));
    }

    [Test]
    public void IsFullPath()
    {
        bool isWindows = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        // These are full paths on Windows, but not on Linux
        TryIsFullPath(@"C:\dir\file.ext", isWindows);
        TryIsFullPath(@"C:\dir\", isWindows);
        TryIsFullPath(@"C:\dir", isWindows);
        TryIsFullPath(@"C:\", isWindows);
        TryIsFullPath(@"\\unc\share\dir\file.ext", isWindows);
        TryIsFullPath(@"\\unc\share", isWindows);

        // These are full paths on Linux, but not on Windows
        TryIsFullPath(@"/some/file", !isWindows);
        TryIsFullPath(@"/dir", !isWindows);
        TryIsFullPath(@"/", !isWindows);

        // Not full paths on either Windows or Linux
        TryIsFullPath(@"file.ext", false);
        TryIsFullPath(@"dir\file.ext", false);
        TryIsFullPath(@"\dir\file.ext", false);
        TryIsFullPath(@"C:", false);
        TryIsFullPath(@"C:dir\file.ext", false);
        TryIsFullPath(@"\dir", false); // An "absolute", but not "full" path

        // Invalid on both Windows and Linux
        TryIsFullPath(string.Empty, false, false);
        TryIsFullPath("   ", false, false); // technically, a valid filename on Linux
    }

    [TestCase("test@test.com", true)]
    [TestCase("test@test", true)]
    [TestCase("testtest.com", false)]
    [TestCase("test@test.dk", true)]
    [TestCase("test@test.se", true)]
    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase(" ", false)]
    public void IsEmail(string? email, bool isEmail) => Assert.That(email.IsEmail(), Is.EqualTo(isEmail));

    private static void TryIsFullPath(string path, bool expectedIsFull, bool expectedIsValid = true)
    {
        Assert.That(path.IsFullPath(), Is.EqualTo(expectedIsFull), "IsFullPath('" + path + "')");

        if (expectedIsFull)
        {
            Assert.That(Path.GetFullPath(path), Is.EqualTo(path));
        }
        else if (expectedIsValid)
        {
            Assert.That(Path.GetFullPath(path), Is.Not.EqualTo(path));
        }
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("1,2,3,4,5", "1,2,3,4,5")]
    [TestCase("1,2,x,4,5", "1,2,4,5")]
    [TestCase("-1,1234,5678", "-1,1234,5678")]
    [TestCase("-1,1234,", "-1,1234")]
    [TestCase("-1,,1234", "-1,1234")]
    [TestCase(",", "")]
    [TestCase("1234", "1234")]
    [TestCase(",1234", "1234")]
    [TestCase(" ", "")]
    [TestCase(" 1 , 2 ", "1,2")]
    [TestCase("2147483648,1", "1")]
    [TestCase("x,y", "")]
    public void GetIdsFromPath_ReturnsExpectedResult(string input, string expected)
    {
        var ids = input.GetIdsFromPath();
        Assert.That(string.Join(",", ids.Select(i => i.ToString(CultureInfo.InvariantCulture))), Is.EqualTo(expected));
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("1,2,3,4,5", "5,4,3,2,1")]
    [TestCase("1,2,x,4,5", "5,4,2,1")]
    [TestCase("-1,1234,5678", "5678,1234,-1")]
    [TestCase("-1,1234,", "1234,-1")]
    [TestCase("-1,,1234", "1234,-1")]
    [TestCase(",", "")]
    [TestCase("1234", "1234")]
    [TestCase(",1234", "1234")]
    [TestCase(" ", "")]
    [TestCase(" 1 , 2 ", "2,1")]
    [TestCase("2147483648,1", "1")]
    [TestCase("x,y", "")]
    public void GetIdsFromPathReversed_ReturnsExpectedResult(string input, string expected)
    {
        var ids = input.GetIdsFromPathReversed();
        Assert.That(string.Join(",", ids.Select(i => i.ToString(CultureInfo.InvariantCulture))), Is.EqualTo(expected));
    }

    // Regression test for https://github.com/umbraco/Umbraco-CMS/issues/22610: under cultures whose
    // NumberFormatInfo.NegativeSign is not the ASCII hyphen-minus (e.g. ar-EG under ICU, where
    // NegativeSign is U+061C followed by a hyphen), int.Parse("-1") with no IFormatProvider throws
    // because the parser uses CultureInfo.CurrentCulture. Content paths persist the root marker
    // as ASCII "-1", so the path-id parsers must use invariant culture.
    [Test]
    public void GetIdsFromPath_And_Reversed_Parse_Root_Marker_Under_Culture_With_Non_Ascii_Negative_Sign()
    {
        var savedCulture = CultureInfo.CurrentCulture;
        try
        {
            // Mirrors ar-EG's NegativeSign under ICU (U+061C ARABIC LETTER MARK + ASCII hyphen).
            // Using an explicit clone keeps the test deterministic regardless of which ICU version
            // is installed on the test host.
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NegativeSign = "؜-";
            CultureInfo.CurrentCulture = culture;

            Assert.That("-1,1234,5678".GetIdsFromPath(), Is.EqualTo(new[] { -1, 1234, 5678 }).AsCollection);
            Assert.That("-1,1234,5678".GetIdsFromPathReversed(), Is.EqualTo(new[] { 5678, 1234, -1 }).AsCollection);
        }
        finally
        {
            CultureInfo.CurrentCulture = savedCulture;
        }
    }

    [TestCase("#")]
    [TestCase("")]
    [TestCase("123")]
    [TestCase("abc")]
    [TestCase("-")]
    [TestCase("+")]
    [TestCase("؜-")] // ar-EG's NegativeSign under ICU (U+061C ARABIC LETTER MARK + ASCII hyphen)
    public void GetIdsFromPath_And_Reversed_Parse_Root_Marker_Under_Culture_With_Different_Negative_Sign(string negativeSign)
    {
        var savedCulture = CultureInfo.CurrentCulture;
        try
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NegativeSign = negativeSign;
            CultureInfo.CurrentCulture = culture;

            Assert.That("-1,1234,5678".GetIdsFromPath(), Is.EqualTo(new[] { -1, 1234, 5678 }).AsCollection);
            Assert.That("-1,1234,5678".GetIdsFromPathReversed(), Is.EqualTo(new[] { 5678, 1234, -1 }).AsCollection);
        }
        finally
        {
            CultureInfo.CurrentCulture = savedCulture;
        }
    }

    [TestCase("-1,1234,5678", 1234)]
    [TestCase("-1,100,200,300", 200)]
    [TestCase("-1,1234", -1)]
    [TestCase("100,1234", 100)]
    [TestCase("1234", -1)]
    [TestCase("", -1)]
    public void GetParentIdFromPath_ReturnsExpectedResult(string input, int expected)
    {
        var parentId = input.GetParentIdFromPath();
        Assert.That(parentId, Is.EqualTo(expected));
    }

    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("*", "*")]
    [TestCase("en", "en")]
    [TestCase("EN", "en")]
    [TestCase("en-US", "en-US")]
    [TestCase("en-gb", "en-GB")]
    public void EnsureCultureCode_ReturnsExpectedResult(string? culture, string? expected) => Assert.That(culture.EnsureCultureCode(), Is.EqualTo(expected));

    [Test]
    [Platform(Include = "Win")]
    public void EnsureCultureCode_ThrowsOnUnrecognisedCode() => Assert.Throws<CultureNotFoundException>(() => "xxx-xxx".EnsureCultureCode());
}
