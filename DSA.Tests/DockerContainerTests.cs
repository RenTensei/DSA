using System;
using System.IO;
using System.Threading.Tasks;
using DotNet.Testcontainers;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Configurations;
using Xunit;
using Xunit.Abstractions;

namespace DSA.Tests
{
    public class DockerContainerTests : TestBase, IAsyncLifetime
    {
        public DockerContainerTests(ITestOutputHelper output) : base(output)
        {
        }

        [Fact]
        public async Task CanRunSimpleDotNetCommand()
        {
            // Act - Use a pre-built .NET image with Testcontainers
            var container = new ContainerBuilder()
                .WithImage("mcr.microsoft.com/dotnet/sdk:8.0")
                .WithName($"simple-container-{Guid.NewGuid():N}")
                .WithCleanUp(true)
                .WithCommand("sh", "-c", "dotnet --version && echo 'Command completed'")
                .Build();

            await container.StartAsync();

            try
            {
                // Wait for the container to complete execution
                await container.StopAsync();
                
                var logs = await container.GetLogsAsync();

                // Debug output
                Output.WriteLine($"Container stdout length: {logs.Stdout?.Length ?? 0}");
                Output.WriteLine($"Container stderr length: {logs.Stderr?.Length ?? 0}");
                Output.WriteLine($"Container stdout: '{logs.Stdout}'");
                Output.WriteLine($"Container stderr: '{logs.Stderr}'");
                Output.WriteLine($"Container state: {container.State}");

                // Assert
                Assert.Contains("8.", logs.Stdout); // Should contain .NET 8 version
                Output.WriteLine($"Container output:\n{logs.Stdout}");
            }
            finally
            {
                await container.DisposeAsync();
            }
        }

        [Fact]
        public async Task CanRunEchoCommand()
        {
            // Act - Simple echo command to test basic functionality
            var container = new ContainerBuilder()
                .WithImage("alpine:latest")
                .WithName($"echo-container-{Guid.NewGuid():N}")
                .WithCleanUp(true)
                .WithCommand("echo", "Hello from container!")
                .Build();

            await container.StartAsync();

            try
            {
                var logs = await container.GetLogsAsync();

                // Assert
                Assert.Contains("Hello from container!", logs.Stdout);
                Output.WriteLine($"Echo container output:\n{logs.Stdout}");
            }
            finally
            {
                await container.DisposeAsync();
            }
        }

        [Fact]
        public async Task CanCauseOutOfMemoryExceptionInMemoryLimitedContainer()
        {
            // Arrange - Use the dedicated MemoryKiller project  
            var testProjectDir = Path.GetDirectoryName(typeof(DockerContainerTests).Assembly.Location)!;
            var solutionDir = Directory.GetParent(testProjectDir)!.Parent!.Parent!.Parent!.FullName;
            var memoryKillerPath = Path.Combine(solutionDir, "DSA.Tests", "Tools", "MemoryKiller");
            
            // Verify the MemoryKiller project exists
            Assert.True(Directory.Exists(memoryKillerPath), $"MemoryKiller project not found at: {memoryKillerPath}");
            Assert.True(File.Exists(Path.Combine(memoryKillerPath, "MemoryKiller.csproj")), "MemoryKiller.csproj not found");
            Assert.True(File.Exists(Path.Combine(memoryKillerPath, "Program.cs")), "Program.cs not found");

            // Act - Create a memory-limited container running the MemoryKiller project
            var container = new ContainerBuilder()
                // Build image: full SDK so we can restore/build/run inside the container.
                // If you pre-publish on host, switch to mcr.microsoft.com/dotnet/runtime:8.0 for a lighter run stage.
                .WithImage("mcr.microsoft.com/dotnet/sdk:8.0")

                // Unique name avoids collisions across parallel test runs.
                .WithName($"memory-killer-test-{Guid.NewGuid():N}")

                // Ensure the container is auto-removed after the test (pass or fail).
                .WithCleanUp(true)

                // === GC knobs (deterministic managed OOM) ===
                // Hard-cap the CLR-managed heap at ~100 MiB.
                // Value is hex bytes: 0x06400000 = 104,857,600 bytes = 100 MiB.
                // With this set, the CLR will throw OutOfMemoryException *before* the OS OOM-kills the process.
                .WithEnvironment("DOTNET_GCHeapHardLimit", "0x06400000")

                // Disallow "very large objects" (VLO; multi-GB arrays). Not needed for 8 MiB blocks,
                // but defensive so nobody “cheats” by allocating a single monster array.
                // (Effectively keeps array max lengths conservative.)
                .WithEnvironment("DOTNET_GCAllowVeryLargeObjects", "false")

                // Mount the test asset (source) into the container, so we can restore/build it there.
                // Trade-off: you re-run restore every time; faster but less hermetic than image-based multi-stage builds.
                .WithBindMount(memoryKillerPath, "/src")

                // Make /src the working directory for restore/run.
                .WithWorkingDirectory("/src")

                // Use a shell so we can chain commands and tee output to both stdout and stderr (test runners often capture stderr).
                // `dotnet restore` then `dotnet run -c Release`; both have their output duplicated to stderr.
                .WithCommand("sh", "-lc", "dotnet restore 2>&1 | tee /dev/stderr; dotnet run -c Release 2>&1 | tee /dev/stderr")
                .Build();

            await container.StartAsync();


            /* */
            await container.StopAsync();

            var logs = await container.GetLogsAsync();

            var containerState = container.State;

            var managedOom = logs.Stdout?.Contains("OutOfMemoryException") == true || logs.Stderr?.Contains("OutOfMemoryException") == true;

            Assert.True(managedOom, "Expected OutOfMemoryException logs or the process to be killed by the OOM killer under container memory limit.");


            await container.DisposeAsync();

        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }
    }
}


