// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Linq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Models;

[TestFixture]
public class ContentScheduleTests
{
    private static readonly DateTime ScheduleDate = new(2026, 10, 26, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Release_Date_Less_Than_Expire_Date()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        Assert.That(schedule.Add(now, now), Is.False);
    }

    [Test]
    public void Cannot_Add_Duplicate_Dates_Invariant()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        schedule.Add(now, null);
        Assert.Throws<ArgumentException>(() => schedule.Add(null, now));
    }

    [Test]
    public void Cannot_Add_Duplicate_Dates_Variant()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        schedule.Add(now, null);
        schedule.Add("en-US", now, null);
        Assert.Throws<ArgumentException>(() => schedule.Add("en-US", null, now));
        Assert.Throws<ArgumentException>(() => schedule.Add(null, now));
    }

    [Test]
    public void Can_Remove_Invariant()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        schedule.Add(now, null);
        var invariantSched = schedule.GetSchedule(Constants.System.InvariantCulture);
        schedule.Remove(invariantSched.First());
        Assert.That(schedule.FullSchedule.Count(), Is.EqualTo(0));
    }

    [Test]
    public void Can_Remove_Variant()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        schedule.Add(now, null);
        schedule.Add("en-US", now, null);
        var invariantSched = schedule.GetSchedule(Constants.System.InvariantCulture);
        schedule.Remove(invariantSched.First());
        Assert.That(schedule.GetSchedule(string.Empty).Count(), Is.EqualTo(0));
        Assert.That(schedule.FullSchedule.Count(), Is.EqualTo(1));
        var variantSched = schedule.GetSchedule("en-US");
        schedule.Remove(variantSched.First());
        Assert.That(schedule.GetSchedule("en-US").Count(), Is.EqualTo(0));
        Assert.That(schedule.FullSchedule.Count(), Is.EqualTo(0));
    }

    [Test]
    public void Can_Clear_Start_Invariant()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        schedule.Add(now, now.AddDays(1));

        schedule.Clear(ContentScheduleAction.Release);

        Assert.That(schedule.GetSchedule(ContentScheduleAction.Release).Count(), Is.EqualTo(0));
        Assert.That(schedule.GetSchedule(ContentScheduleAction.Expire).Count(), Is.EqualTo(1));
        Assert.That(schedule.FullSchedule.Count(), Is.EqualTo(1));
    }

    [Test]
    public void Can_Clear_End_Variant()
    {
        var now = DateTime.UtcNow;
        var schedule = new ContentScheduleCollection();
        schedule.Add(now, now.AddDays(1));
        schedule.Add("en-US", now, now.AddDays(1));

        schedule.Clear(ContentScheduleAction.Expire);

        Assert.That(schedule.GetSchedule(ContentScheduleAction.Expire).Count(), Is.EqualTo(0));
        Assert.That(schedule.GetSchedule(ContentScheduleAction.Release).Count(), Is.EqualTo(1));
        Assert.That(schedule.GetSchedule("en-US", ContentScheduleAction.Expire).Count(), Is.EqualTo(1));
        Assert.That(schedule.GetSchedule("en-US", ContentScheduleAction.Release).Count(), Is.EqualTo(1));
        Assert.That(schedule.FullSchedule.Count(), Is.EqualTo(3));

        schedule.Clear("en-US", ContentScheduleAction.Expire);

        Assert.That(schedule.GetSchedule(ContentScheduleAction.Expire).Count(), Is.EqualTo(0));
        Assert.That(schedule.GetSchedule(ContentScheduleAction.Release).Count(), Is.EqualTo(1));
        Assert.That(schedule.GetSchedule("en-US", ContentScheduleAction.Expire).Count(), Is.EqualTo(0));
        Assert.That(schedule.GetSchedule("en-US", ContentScheduleAction.Release).Count(), Is.EqualTo(1));
        Assert.That(schedule.FullSchedule.Count(), Is.EqualTo(2));
    }

    [Test]
    public void Equality_Ignores_Id()
    {
        var schedule = new ContentSchedule(Guid.NewGuid(), "en-US", ScheduleDate, ContentScheduleAction.Release, true);
        var other = new ContentSchedule(Guid.NewGuid(), "en-US", ScheduleDate, ContentScheduleAction.Release, true);

        Assert.That(schedule.Equals(other), Is.True);
    }

    [Test]
    public void Equality_Ignores_Culture_Casing()
    {
        var schedule = new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, true);
        var other = new ContentSchedule("EN-us", ScheduleDate, ContentScheduleAction.Release, true);

        Assert.That(schedule.Equals(other), Is.True);
    }

    [TestCase("en-US", "da-DK", false)]
    [TestCase("en-US", "", false)]
    [TestCase("", "", true)]
    public void Equality_Includes_Culture(string first, string second, bool expected)
    {
        var schedule = new ContentSchedule(first, ScheduleDate, ContentScheduleAction.Release, true);
        var other = new ContentSchedule(second, ScheduleDate, ContentScheduleAction.Release, true);

        Assert.That(schedule.Equals(other), Is.EqualTo(expected));
    }

    [Test]
    public void Equality_Includes_Date()
    {
        var schedule = new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, true);
        var other = new ContentSchedule("en-US", ScheduleDate.AddTicks(1), ContentScheduleAction.Release, true);

        Assert.That(schedule.Equals(other), Is.False);
    }

    [TestCase(ContentScheduleAction.Release, ContentScheduleAction.Release, true)]
    [TestCase(ContentScheduleAction.Expire, ContentScheduleAction.Expire, true)]
    [TestCase(ContentScheduleAction.Release, ContentScheduleAction.Expire, false)]
    public void Equality_Includes_Action(ContentScheduleAction first, ContentScheduleAction second, bool expected)
    {
        var schedule = new ContentSchedule("en-US", ScheduleDate, first, true);
        var other = new ContentSchedule("en-US", ScheduleDate, second, true);

        Assert.That(schedule.Equals(other), Is.EqualTo(expected));
    }

    [TestCase(true, true, true)]
    [TestCase(false, false, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    public void Equality_Includes_Invariant_For_Variant_Inclusion(bool first, bool second, bool expected)
    {
        var schedule = new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, first);
        var other = new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, second);

        Assert.That(schedule.Equals(other), Is.EqualTo(expected));
    }

    [Test]
    public void Object_Equality_Matches_Typed_Equality()
    {
        var schedule = new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, true);

        Assert.Multiple(() =>
        {
            Assert.That(schedule.Equals((object)new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, true)), Is.True);
            Assert.That(schedule.Equals((object)new ContentSchedule("en-US", ScheduleDate, ContentScheduleAction.Release, false)), Is.False);
            Assert.That(schedule.Equals((object?)null), Is.False);
            Assert.That(schedule.Equals("en-US"), Is.False);
        });
    }

    [Test]
    public void Deep_Clone_Is_Equal()
    {
        var schedule = new ContentSchedule(Guid.NewGuid(), "en-US", ScheduleDate, ContentScheduleAction.Release, false);

        var clone = (ContentSchedule)schedule.DeepClone();

        Assert.Multiple(() =>
        {
            Assert.That(clone, Is.Not.SameAs(schedule));
            Assert.That(clone.Id, Is.EqualTo(schedule.Id));
            Assert.That(schedule.Equals(clone), Is.True);
        });
    }
}
