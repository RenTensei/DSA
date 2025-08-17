using Xunit;
using Xunit.Abstractions;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace DSA.Tests;

/// <summary>
/// Test class for deliberately causing memory chaos to understand .NET memory management.
/// WARNING: These tests are designed to fail with OutOfMemoryException!
/// </summary>
public class MemoryChaosTests : TestBase
{
    public MemoryChaosTests(ITestOutputHelper output) : base(output)
    {
    }

    /// <summary>
    /// Test 1: Massive array allocation until OutOfMemoryException
    /// This test will deliberately consume memory until the system runs out
    /// </summary>
    [Fact]
    [Trait("Category", "Chaos")]
    [Trait("Description", "Deliberately causes OutOfMemoryException through massive allocations")]
    public void Test1_MassiveArrayAllocationUntilOOM()
    {
        // Arrange - Prepare our memory consumption strategy
        var allocatedArrays = new List<byte[]>();
        var allocationSizes = new[] { 100 * 1024 * 1024, 500 * 1024 * 1024, 1024 * 1024 * 1024 }; // 100MB, 500MB, 1GB
        var currentSizeIndex = 0;
        var totalAllocatedBytes = 0L;
        var iteration = 0;
        
        WriteLine("🚀 Starting massive array allocation test...");
        WriteLine("📊 Initial memory state:");
        WriteLine($"   Total Memory: {GC.GetTotalMemory(false) / (1024 * 1024):N0} MB");
        WriteLine($"   GC Generation 0: {GC.CollectionCount(0)}");
        WriteLine($"   GC Generation 1: {GC.CollectionCount(1)}");
        WriteLine($"   GC Generation 2: {GC.CollectionCount(2)}");
        
        try
        {
            // Act - Keep allocating arrays until we run out of memory
            while (true)
            {
                iteration++;
                
                // Cycle through different allocation sizes to create fragmentation
                var arraySize = allocationSizes[currentSizeIndex % allocationSizes.Length];
                currentSizeIndex++;
                
                // Allocate the array
                var newArray = new byte[arraySize];
                
                // Fill it with some data to make it "real" (prevents optimization)
                for (int i = 0; i < Math.Min(arraySize, 10000); i++)
                {
                    newArray[i] = (byte)(i % 256);
                }
                
                // Store reference to prevent immediate GC
                allocatedArrays.Add(newArray);
                totalAllocatedBytes += arraySize;
                
                // Report progress every iteration (since we're allocating much larger arrays now)
                var currentMemory = GC.GetTotalMemory(false);
                WriteLine($"📈 Iteration {iteration}: Allocated {totalAllocatedBytes / (1024 * 1024):N0} MB total, Current memory: {currentMemory / (1024 * 1024):N0} MB");
                WriteLine($"   GC Collections - Gen0: {GC.CollectionCount(0)}, Gen1: {GC.CollectionCount(1)}, Gen2: {GC.CollectionCount(2)}");
                
                // Force a GC every few iterations to see what happens
                if (iteration % 5 == 0)
                {
                    WriteLine("🔄 Forcing garbage collection...");
                    var beforeMemory = GC.GetTotalMemory(false);
                    GC.Collect();
                    var afterMemory = GC.GetTotalMemory(false);
                    WriteLine($"   Memory before GC: {beforeMemory / (1024 * 1024):N0} MB, after: {afterMemory / (1024 * 1024):N0} MB");
                }
                
                // Small delay to allow GC to work and make the test more realistic
                if (iteration % 10 == 0)
                {
                    System.Threading.Thread.Sleep(100);
                }
            }
        }
        catch (OutOfMemoryException oom)
        {
            // This is what we want! Let's analyze what happened
            WriteLine("💥 SUCCESS! OutOfMemoryException thrown as expected!");
            WriteLine($"   Exception message: {oom.Message}");
            WriteLine($"   Final iteration: {iteration}");
            WriteLine($"   Total allocated: {totalAllocatedBytes / (1024 * 1024):N0} MB");
            WriteLine($"   Final memory state: {GC.GetTotalMemory(false) / (1024 * 1024):N0} MB");
            WriteLine($"   Final GC counts - Gen0: {GC.CollectionCount(0)}, Gen1: {GC.CollectionCount(1)}, Gen2: {GC.CollectionCount(2)}");
            
            // This test is supposed to fail with OOM, so we pass it
            Assert.True(true, "OutOfMemoryException thrown successfully - this is the expected behavior!");
        }
        catch (Exception ex)
        {
            // Unexpected exception
            WriteLine($"❌ Unexpected exception: {ex.GetType().Name}: {ex.Message}");
            throw;
        }
        finally
        {
            // Cleanup - release our references to allow GC to reclaim memory
            WriteLine("🧹 Cleaning up allocated arrays...");
            allocatedArrays.Clear();
            allocatedArrays = null;
            
            // Force a final GC to see cleanup
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            
            WriteLine($"🏁 Final cleanup complete. Memory: {GC.GetTotalMemory(false) / (1024 * 1024):N0} MB");
        }
    }
    
    /// <summary>
    /// Test 2: LOH (Large Object Heap) abuse test
    /// Allocates arrays just above the 85KB LOH threshold
    /// </summary>
    [Fact]
    [Trait("Category", "Chaos")]
    [Trait("Description", "Tests LOH behavior with arrays just above 85KB threshold")]
    public void Test2_LOHAbuseTest()
    {
        // LOH threshold is ~85KB, so let's allocate arrays just above that
        var lohThreshold = 85 * 1024; // 85KB
        var arraySize = lohThreshold + 1024; // Just above LOH threshold
        
        WriteLine($"🎯 LOH Abuse Test - Allocating arrays of size: {arraySize / 1024:N0} KB (above {lohThreshold / 1024:N0} KB threshold)");
        
        var arrays = new List<byte[]>();
        var iteration = 0;
        
        try
        {
            while (iteration < 1000) // Safety limit
            {
                iteration++;
                var newArray = new byte[arraySize];
                
                // Fill with data to make it "real"
                for (int i = 0; i < 1000; i++)
                {
                    newArray[i] = (byte)(iteration % 256);
                }
                
                arrays.Add(newArray);
                
                if (iteration % 100 == 0)
                {
                    var memory = GC.GetTotalMemory(false);
                    WriteLine($"📊 Iteration {iteration}: Memory usage: {memory / (1024 * 1024):N0} MB");
                }
            }
        }
        catch (OutOfMemoryException)
        {
            WriteLine($"💥 LOH test hit OOM at iteration {iteration}");
            Assert.True(true, "LOH test OOM as expected");
        }
        finally
        {
            arrays.Clear();
            GC.Collect();
        }
    }
}
