using Xunit;
using Xunit.Abstractions;
using DSA;

namespace DSA.Tests;

public class UnitTest1 : TestBase
{
    public UnitTest1(ITestOutputHelper output) : base(output)
    {
    }

    [Fact]
    public void Test1()
    {
        // Arrange
        var testObject = new Class1();
        
        // Act & Assert
        Assert.NotNull(testObject);
        
        WriteLine("Basic project test passed - Class1 instance created successfully");
    }
}