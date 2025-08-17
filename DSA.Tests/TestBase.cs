using Xunit.Abstractions;

namespace DSA.Tests;

/// <summary>
/// Base class for all tests in the DSA project.
/// Provides common functionality and eliminates constructor duplication.
/// </summary>
public abstract class TestBase
{
    /// <summary>
    /// Test output helper for writing test information and debug output.
    /// </summary>
    protected readonly ITestOutputHelper Output;

    /// <summary>
    /// Initializes a new instance of the TestBase class.
    /// </summary>
    /// <param name="output">The test output helper provided by xUnit.</param>
    protected TestBase(ITestOutputHelper output)
    {
        Output = output;
    }

    /// <summary>
    /// Writes a line to the test output.
    /// </summary>
    /// <param name="message">The message to write.</param>
    protected void WriteLine(string message)
    {
        Output.WriteLine(message);
    }

    /// <summary>
    /// Writes a formatted line to the test output.
    /// </summary>
    /// <param name="format">The format string.</param>
    /// <param name="args">The arguments to format.</param>
    protected void WriteLine(string format, params object[] args)
    {
        Output.WriteLine(format, args);
    }
}
