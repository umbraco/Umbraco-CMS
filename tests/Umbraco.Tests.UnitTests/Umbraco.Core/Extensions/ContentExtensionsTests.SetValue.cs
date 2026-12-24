// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.IO.MediaPathSchemes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Extensions;

public partial class ContentExtensionsTests
{
    [TestCase("IMAGE.JPG", "image.jpg")]
    [TestCase("Icon-Info.png", "icon-info.png")]
    [SetCulture("tr-TR")] // tr-TR lower-cases "I" to a dotless "ı"
    public void Can_Lowercase_Uploaded_File_Name_With_Invariant_Culture(string filename, string expected)
    {
        string? storedPath = null;
        var fileSystem = new Mock<IFileSystem>();
        fileSystem
            .Setup(x => x.AddFile(It.IsAny<string>(), It.IsAny<Stream>()))
            .Callback<string, Stream>((path, _) => storedPath = path);
        fileSystem
            .Setup(x => x.GetUrl(It.IsAny<string>()))
            .Returns<string>(path => "/media/" + path);

        // A file name cleaner that keeps the casing, so the lower-casing in SetValue is what is under test.
        var shortStringHelper = new Mock<IShortStringHelper>();
        shortStringHelper
            .Setup(x => x.CleanStringForSafeFileName(It.IsAny<string>()))
            .Returns<string>(s => s);

        var mediaFileManager = new MediaFileManager(
            fileSystem.Object,
            new CombinedGuidsMediaPathScheme(),
            NullLogger<MediaFileManager>.Instance,
            shortStringHelper.Object,
            Mock.Of<IServiceProvider>(),
            new Lazy<ICoreScopeProvider>(() => Mock.Of<ICoreScopeProvider>()));

        IMediaType mediaType = MediaTypeBuilder.CreateImageMediaType();
        IMedia media = new MediaBuilder().WithMediaType(mediaType).Build();

        using var stream = new MemoryStream();
        media.SetValue(
            mediaFileManager,
            new MediaUrlGeneratorCollection(() => Enumerable.Empty<IMediaUrlGenerator>()),
            shortStringHelper.Object,
            Mock.Of<IContentTypeBaseServiceProvider>(),
            Constants.Conventions.Media.File,
            filename,
            stream);

        Assert.IsNotNull(storedPath);
        Assert.AreEqual(expected, Path.GetFileName(storedPath));
    }
}
