// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NPoco;
using NUnit.Framework;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseModelDefinitions;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Persistence;

[TestFixture]
public class DefinitionFactoryTests
{
    [Test]
    public void Index_Columns_Use_The_Declared_Column_Names()
    {
        TableDefinition table = DefinitionFactory.GetTableDefinition(typeof(IndexedDto), Mock.Of<ISqlSyntaxProvider>());

        IndexDefinition index = table.Indexes.Single();
        Assert.Multiple(() =>
        {
            Assert.That(index.Columns.Select(x => x.Name), Is.EqualTo(new[] { "parentId", "sortOrder" }));
            Assert.That(index.IncludeColumns.Select(x => x.Name), Is.EqualTo(new[] { "uniqueId", "text" }));
        });
    }

    [TestCase(typeof(EnumWithColumnTypeDto))]
    [TestCase(typeof(NullableEnumWithColumnTypeDto))]
    public void Enum_Column_With_ColumnType_Attribute_Uses_The_Declared_Column_Type(Type dtoType)
    {
        TableDefinition table = DefinitionFactory.GetTableDefinition(dtoType, Mock.Of<ISqlSyntaxProvider>());

        Assert.That(table.Columns.Single().PropertyType, Is.EqualTo(typeof(string)));
    }

    [TableName("umbTestIndexed")]
    private sealed class IndexedDto
    {
        [Column("id")]
        [PrimaryKeyColumn]
        public int Id { get; set; }

        [Column("parentId")]
        [Index(IndexTypes.NonClustered, Name = "IX_umbTestIndexed_parentId", ForColumns = "PARENTID,sortOrder", IncludeColumns = "uniqueID,Text")]
        public int ParentId { get; set; }

        [Column("sortOrder")]
        public int SortOrder { get; set; }

        [Column("uniqueId")]
        public Guid UniqueId { get; set; }

        [Column("text")]
        public string? Text { get; set; }
    }

    private enum TestStatus
    {
        Draft,
        Published,
    }

    [TableName("umbTestEnumColumnType")]
    private sealed class EnumWithColumnTypeDto
    {
        [Column("status")]
        [ColumnType(typeof(string))]
        public TestStatus Status { get; set; }
    }

    [TableName("umbTestNullableEnumColumnType")]
    private sealed class NullableEnumWithColumnTypeDto
    {
        [Column("status")]
        [ColumnType(typeof(string))]
        public TestStatus? Status { get; set; }
    }
}
