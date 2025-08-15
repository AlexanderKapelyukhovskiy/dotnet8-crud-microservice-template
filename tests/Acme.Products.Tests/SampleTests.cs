using Xunit;
using FluentAssertions;

namespace Acme.Products.Tests;

public class SampleTests
{
    [Fact]
    public void Math_adds()
    {
        (1 + 1).Should().Be(2);
    }
}
