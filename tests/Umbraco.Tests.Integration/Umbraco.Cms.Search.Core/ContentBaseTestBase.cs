using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing.Search;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
public abstract class ContentBaseTestBase : TestBase
{
    protected void VerifyDocumentStructureValues(TestIndexDocument document, Guid key, Guid parentKey, Guid[] pathKeys)
        => Assert.Multiple(() =>
        {
            var idValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.Id)?.Value.Keywords?.SingleOrDefault();
            Assert.That(idValue, Is.EqualTo(key.AsKeyword()));

            var parentIdValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.ParentId)?.Value.Keywords?.SingleOrDefault();
            Assert.That(parentIdValue, Is.EqualTo(parentKey.AsKeyword()));

            var pathIdsValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.PathIds)?.Value.Keywords?.ToArray();
            Assert.That(pathIdsValue, Is.Not.Null);
            Assert.That(pathIdsValue!, Has.Length.EqualTo(pathKeys.Length));
            Assert.That(pathIdsValue, Is.EquivalentTo(pathKeys.Select(ancestorId => ancestorId.AsKeyword())));
        });

    protected void VerifyDocumentSystemValues(TestIndexDocument document, IContentBase content, string[] tags)
    {
        IDateTimeOffsetConverter dateTimeOffsetConverter = GetRequiredService<IDateTimeOffsetConverter>();
        var expectedObjectTypeValue = content.ObjectType().ToString();

        Assert.Multiple(() =>
        {
            var contentTypeIdValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.ContentTypeId)?.Value.Keywords?.SingleOrDefault();
            Assert.That(contentTypeIdValue, Is.EqualTo(content.ContentType.Key.AsKeyword()));

            var nameValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.Name)?.Value.TextsR1?.SingleOrDefault();
            Assert.That(nameValue, Is.EqualTo(content.Name));

            DateTimeOffset? createDateValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.CreateDate)?.Value.DateTimeOffsets?.SingleOrDefault();
            Assert.That(createDateValue, Is.EqualTo(dateTimeOffsetConverter.ToDateTimeOffset(content.CreateDate)));

            DateTimeOffset? updateDateValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.UpdateDate)?.Value.DateTimeOffsets?.SingleOrDefault();
            Assert.That(updateDateValue, Is.EqualTo(dateTimeOffsetConverter.ToDateTimeOffset(content.UpdateDate)));

            var levelValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.Level)?.Value.Integers?.SingleOrDefault();
            Assert.That(levelValue, Is.EqualTo(content.Level));

            var sortOrderValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.SortOrder)?.Value.Integers?.SingleOrDefault();
            Assert.That(sortOrderValue, Is.EqualTo(content.SortOrder));

            var objectTypeValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.ObjectType)?.Value.Keywords?.SingleOrDefault();
            Assert.That(objectTypeValue, Is.EqualTo(expectedObjectTypeValue));

            IEnumerable<string>? tagsValue = document.Fields.FirstOrDefault(f => f.FieldName == Constants.Search.FieldNames.Tags)?.Value.Keywords;
            Assert.That(tagsValue ?? [], Is.EquivalentTo(tags));

            Assert.That(document.Protection, Is.Null);
        });
    }
}
