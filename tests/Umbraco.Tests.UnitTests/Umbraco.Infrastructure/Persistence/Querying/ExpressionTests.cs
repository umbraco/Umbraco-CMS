// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Querying;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Cms.Tests.UnitTests.TestHelpers;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Persistence.Querying;

[TestFixture]
public class ExpressionTests : BaseUsingSqlSyntax
{
    [Test]
    public void Equals_Claus_With_Two_Entity_Values()
    {
        var dataType = new DataType(
                new VoidEditor(Mock.Of<IDataValueEditorFactory>()),
                new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory()))
        { Id = 12345 };
        Expression<Func<PropertyType, bool>> predicate = p => p.DataTypeId == dataType.Id;
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<PropertyType>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("([cmsPropertyType].[dataTypeId] = @0)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo(12345));
    }

    [Test]
    public void Can_Query_With_Content_Type_Alias()
    {
        // Arrange
        Expression<Func<IMedia, bool>> predicate = content => content.ContentType.Alias == "Test";
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("([cmsContentType].[alias] = @0)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo("Test"));
    }

    [Test]
    public void Can_Query_With_Content_Type_Aliases_IEnumerable()
    {
        // Arrange - Contains is IEnumerable.Contains extension method
        var aliases = new List<string> { "Test1", "Test2" };
        Expression<Func<IMedia, bool>> predicate = content => aliases.Contains(content.ContentType.Alias);
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("[cmsContentType].[alias] IN (@1,@2)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[1], Is.EqualTo("Test1"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[2], Is.EqualTo("Test2"));
    }

    [Test]
    public void Can_Query_With_Content_Type_Aliases_List()
    {
        // Arrange - Contains is List.Contains instance method
        var aliases = new List<string> { "Test1", "Test2" };
        Expression<Func<IMedia, bool>> predicate = content => aliases.Contains(content.ContentType.Alias);
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("[cmsContentType].[alias] IN (@1,@2)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[1], Is.EqualTo("Test1"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[2], Is.EqualTo("Test2"));
    }

    [Test]
    public void CachedExpression_Can_Verify_Path_StartsWith_Predicate_In_Same_Result()
    {
        // Arrange

        // use a single cached expression for multiple expressions and ensure the correct output
        // is done for both of them.
        var cachedExpression = new CachedExpression();

        Expression<Func<IContent, bool>> predicate1 = content => content.Path.StartsWith("-1");
        cachedExpression.Wrap(predicate1);
        var modelToSqlExpressionHelper1 = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result1 = modelToSqlExpressionHelper1.Visit(cachedExpression);
        Assert.That(result1, Is.EqualTo("upper([umbracoNode].[path]) LIKE upper(@0) ESCAPE '\\'"));
        Assert.That(modelToSqlExpressionHelper1.GetSqlParameters()[0], Is.EqualTo("-1%"));

        Expression<Func<IContent, bool>> predicate2 = content => content.Path.StartsWith("-1,123,97");
        cachedExpression.Wrap(predicate2);
        var modelToSqlExpressionHelper2 = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result2 = modelToSqlExpressionHelper2.Visit(cachedExpression);
        Assert.That(result2, Is.EqualTo("upper([umbracoNode].[path]) LIKE upper(@0) ESCAPE '\\'"));
        Assert.That(modelToSqlExpressionHelper2.GetSqlParameters()[0], Is.EqualTo("-1,123,97%"));
    }

    [Test]
    public void Can_Verify_Path_StartsWith_Predicate_In_Same_Result()
    {
        // Arrange
        Expression<Func<IContent, bool>> predicate = content => content.Path.StartsWith("-1");
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Assert.That(result, Is.EqualTo("upper([umbracoNode].[path]) LIKE upper(@0) ESCAPE '\\'"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo("-1%"));
    }

    [Test]
    public void Can_Verify_ParentId_StartsWith_Predicate_In_Same_Result()
    {
        // Arrange
        Expression<Func<IContent, bool>> predicate = content => content.ParentId == -1;
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IContent>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("([umbracoNode].[parentId] = @0)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo(-1));
    }

    [Test]
    public void Equals_Operator_For_Value_Gets_Escaped()
    {
        Expression<Func<IUser, bool>> predicate = user => user.Username == "hello@world.com";
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IUser>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("([umbracoUser].[userLogin] = @0)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo("hello@world.com"));
    }

    [Test]
    public void Equals_Method_For_Value_Gets_Escaped()
    {
        Expression<Func<IUser, bool>> predicate = user => user.Username.Equals("hello@world.com");
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IUser>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("upper([umbracoUser].[userLogin]) = upper(@0)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo("hello@world.com"));
    }

    [Test]
    public void Sql_Replace_Mapped()
    {
        Expression<Func<IUser, bool>> predicate = user => user.Username.Replace("@world", "@test") == "hello@test.com";
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IUser>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("(replace([umbracoUser].[userLogin], @1, @2) = @0)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[0], Is.EqualTo("hello@test.com"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[1], Is.EqualTo("@world"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[2], Is.EqualTo("@test"));
    }

    [Test]
    public void Sql_In()
    {
        // This unit test reveals a breaking change for .NET 10 and NPoco.
        // When a List<string> is used with Contains in an expression, we call bool List<string>.Contains(string), which NPoco translates to SQL IN.
        // However, if we use string[] with Contains, we call the extension method bool ReadOnlySpan.Contains<string>(string) which
        // blows up in ExpressionVisitorBase as the method name of "op_Implicit" is unrecognized.
        // As such we need to ensure we use a List<string and not string[] here (and anywhere we call Contains).

        //var userNames = new[] { "hello@world.com", "blah@blah.com" };
        var userNames = new List<string> { "hello@world.com", "blah@blah.com" };

        Expression<Func<IUser, bool>> predicate = user => userNames.Contains(user.Username);
        var modelToSqlExpressionHelper = new ModelToSqlExpressionVisitor<IUser>(SqlContext.SqlSyntax, Mappers);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Debug.Print("Model to Sql ExpressionHelper: \n" + result);

        Assert.That(result, Is.EqualTo("[umbracoUser].[userLogin] IN (@1,@2)"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[1], Is.EqualTo("hello@world.com"));
        Assert.That(modelToSqlExpressionHelper.GetSqlParameters()[2], Is.EqualTo("blah@blah.com"));
    }

    private string GetSomeValue(string s) => "xx" + s + "xx";

    private class Foo
    {
        public string Value { get; set; }
    }

    [TestCase("StartsWith", "a\\%b\\_c\\\\d\\[e%")]
    [TestCase("EndsWith", "%a\\%b\\_c\\\\d\\[e")]
    [TestCase("Contains", "%a\\%b\\_c\\\\d\\[e%")]
    public void Literal_String_Comparisons_Escape_Wildcard_Characters(string method, string expectedPattern)
    {
        const string value = "a%b_c\\d[e";
        Expression<Func<UserDto, object>> predicate = method switch
        {
            "StartsWith" => user => user.Login.StartsWith(value),
            "EndsWith" => user => user.Login.EndsWith(value),
            _ => user => user.Login.Contains(value),
        };
        var visitor = new PocoToSqlExpressionVisitor<UserDto>(SqlContext, null);

        var result = visitor.Visit(predicate);

        Assert.That(result, Is.EqualTo("upper([umbracoUser].[userLogin]) LIKE upper(@0) ESCAPE '\\'"));
        Assert.That(visitor.GetSqlParameters()[0], Is.EqualTo(expectedPattern));
    }

    [Test]
    public void StartsWith()
    {
        Expression<Func<UserDto, object>> predicate = user => user.Login.StartsWith("aaaaa");
        var modelToSqlExpressionHelper = new PocoToSqlExpressionVisitor<UserDto>(SqlContext, null);
        var result = modelToSqlExpressionHelper.Visit(predicate);

        Console.WriteLine(result);
        Assert.That(result, Is.EqualTo("upper([umbracoUser].[userLogin]) LIKE upper(@0) ESCAPE '\\'"));

        predicate = user => user.Login.StartsWith(GetSomeValue("aaaaa"));
        modelToSqlExpressionHelper = new PocoToSqlExpressionVisitor<UserDto>(SqlContext, null);
        result = modelToSqlExpressionHelper.Visit(predicate);

        Console.WriteLine(result);
        Assert.That(result, Is.EqualTo("upper([umbracoUser].[userLogin]) LIKE upper(@0) ESCAPE '\\'"));

        predicate = user => user.Login.StartsWith(GetSomeValue("aaaaa"));
        modelToSqlExpressionHelper = new PocoToSqlExpressionVisitor<UserDto>(SqlContext, null);
        result = modelToSqlExpressionHelper.Visit(predicate);

        Console.WriteLine(result);
        Assert.That(result, Is.EqualTo("upper([umbracoUser].[userLogin]) LIKE upper(@0) ESCAPE '\\'"));

        var foo = new Foo { Value = "aaaaa" };
        predicate = user => user.Login.StartsWith(foo.Value);
        modelToSqlExpressionHelper = new PocoToSqlExpressionVisitor<UserDto>(SqlContext, null);
        result = modelToSqlExpressionHelper.Visit(predicate);

        Console.WriteLine(result);
        Assert.That(result, Is.EqualTo("upper([umbracoUser].[userLogin]) LIKE upper(@0) ESCAPE '\\'"));

        // below does not work, we want to output
        // LIKE concat([group].[name], ',%')
        // and how would we get the comma there? we'd have to parse .StartsWith(group.Name + ',')
        // which is going to be quite complicated => no

        // how can we do user.Login.StartsWith(other.Value) ?? to use in WHERE or JOIN.ON clauses ??
        //// Expression<Func<UserDto, UserGroupDto, object>> predicate2 = (user, group) => user.Login.StartsWith(group.Name);
        //// var modelToSqlExpressionHelper2 = new PocoToSqlExpressionVisitor<UserDto, UserGroupDto>(SqlContext, null, null);
        //// var result2 = modelToSqlExpressionHelper2.Visit(predicate2); // fails, for now

        //// Console.WriteLine(result2);

        Expression<Func<UserDto, UserGroupDto, object>> predicate3 = (user, group) =>
            SqlExtensionsStatics.SqlText<bool>(user.Login, group.Name, (n1, n2) => $"({n1} LIKE concat({n2}, ',%'))");
        var modelToSqlExpressionHelper3 = new PocoToSqlExpressionVisitor<UserDto, UserGroupDto>(SqlContext, null, null);
        var result3 = modelToSqlExpressionHelper3.Visit(predicate3);

        Console.WriteLine(result3);
    }
}
