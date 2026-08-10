using NUnit.Framework;
using Shouldly;
using TodoListService.Domain.Enums;

namespace TodoListService.Domain.UnitTests.Enums;

[TestFixture]
public class PriorityLevelTests
{
    [Test]
    public void PriorityLevel_HasExpectedValues()
    {
        ((int)PriorityLevel.None).ShouldBe(0);
        ((int)PriorityLevel.Low).ShouldBe(1);
        ((int)PriorityLevel.Medium).ShouldBe(2);
        ((int)PriorityLevel.High).ShouldBe(3);
    }
}
