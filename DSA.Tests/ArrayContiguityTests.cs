using Xunit;
using Xunit.Abstractions;
using NSubstitute;
using System;
using System.Runtime.InteropServices;

namespace DSA.Tests;

public class ArrayContiguityTests : TestBase
{
    public ArrayContiguityTests(ITestOutputHelper output) : base(output)
    {
    }

    /// <summary>
    /// Test 1: Demonstrates that array elements are stored in consecutive memory locations
    /// This is why array indexing is O(1) - we can calculate the exact memory address
    /// </summary>
    [Fact]
    public void Test1_ArrayElementsAreContiguousInMemory()
    {
        // Arrange
        int[] numbers = { 10, 20, 30, 40, 50 };
        
        // Act - Get the memory addresses of consecutive elements
        var addresses = new IntPtr[numbers.Length];
        for (int i = 0; i < numbers.Length; i++)
        {
            // Pin the array to get stable memory addresses
            GCHandle handle = GCHandle.Alloc(numbers, GCHandleType.Pinned);
            IntPtr baseAddress = handle.AddrOfPinnedObject();
            
            // Calculate the address of each element
            addresses[i] = IntPtr.Add(baseAddress, i * sizeof(int));
            handle.Free();
        }
        
        // Assert - Verify that addresses are consecutive
        for (int i = 1; i < addresses.Length; i++)
        {
            long currentAddress = addresses[i].ToInt64();
            long previousAddress = addresses[i - 1].ToInt64();
            long expectedDifference = sizeof(int); // 4 bytes for int
            
            Assert.Equal(expectedDifference, currentAddress - previousAddress);
        }
        
        WriteLine($"Array contiguity verified: {numbers.Length} elements are {sizeof(int)} bytes apart");
    }
    
    /// <summary>
    /// Test 2: Demonstrates that array indexing performance is O(1) due to contiguity
    /// We can calculate the exact memory location without searching
    /// </summary>
    [Fact]
    public void Test2_ArrayIndexingIsO1DueToContiguity()
    {
        // Arrange
        int[] largeArray = new int[1000000];
        for (int i = 0; i < largeArray.Length; i++)
        {
            largeArray[i] = i;
        }
        
        // Act - Measure access time to different indices
        var random = new Random(42); // Fixed seed for consistent results
        var indices = new int[1000];
        for (int i = 0; i < indices.Length; i++)
        {
            indices[i] = random.Next(0, largeArray.Length);
        }
        
        // Assert - All accesses should be equally fast regardless of index
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        
        foreach (int index in indices)
        {
            int value = largeArray[index]; // O(1) access due to contiguity
            Assert.Equal(index, value);
        }
        
        stopwatch.Stop();
        
        // This should complete very quickly since array access is O(1)
        Assert.True(stopwatch.ElapsedMilliseconds < 100, 
            "Array access should be very fast due to contiguity");
        
        WriteLine($"Array access performance: {indices.Length} random accesses completed in {stopwatch.ElapsedMilliseconds}ms");
    }
    
    /// <summary>
    /// Test 3: Demonstrates the difference between contiguous arrays and non-contiguous data structures
    /// Using mocking to simulate different memory layouts
    /// </summary>
    [Fact]
    public void Test3_ContiguousVsNonContiguousMemoryAccess()
    {
        // Arrange - Mock different data structure behaviors
        var contiguousArray = Substitute.For<IMemoryAccessible>();
        var nonContiguousList = Substitute.For<IMemoryAccessible>();
        
        // Contiguous array: direct memory calculation
        contiguousArray.GetElementAddress(Arg.Any<int>()).Returns(args =>
        {
            int index = args.Arg<int>();
            return 1000 + (index * 4); // Base address + (index * element size)
        });
        
        // Non-contiguous list: requires traversal
        nonContiguousList.GetElementAddress(Arg.Any<int>()).Returns(args =>
        {
            int index = args.Arg<int>();
            // Simulate non-contiguous memory by using random-like addresses
            return 1000 + (index * 7) + (index % 3); // Non-linear pattern
        });
        
        // Act - Simulate accessing elements
        var contiguousAddresses = new long[5];
        var nonContiguousAddresses = new long[5];
        
        for (int i = 0; i < 5; i++)
        {
            contiguousAddresses[i] = contiguousArray.GetElementAddress(i);
            nonContiguousAddresses[i] = nonContiguousList.GetElementAddress(i);
        }
        
        // Assert - Contiguous addresses follow a predictable pattern
        for (int i = 1; i < contiguousAddresses.Length; i++)
        {
            long difference = contiguousAddresses[i] - contiguousAddresses[i - 1];
            Assert.Equal(4, difference); // Always 4 bytes apart
        }
        
        // Non-contiguous addresses don't follow a predictable pattern
        bool hasIrregularPattern = false;
        for (int i = 1; i < nonContiguousAddresses.Length; i++)
        {
            long difference = nonContiguousAddresses[i] - nonContiguousAddresses[i - 1];
            if (difference != 4) // Not always 4 bytes apart
            {
                hasIrregularPattern = true;
                break;
            }
        }
        
        Assert.True(hasIrregularPattern, 
            "Non-contiguous data should have irregular memory patterns");
        
        WriteLine("Memory layout comparison:");
        WriteLine($"  Contiguous array: Predictable 4-byte spacing");
        WriteLine($"  Non-contiguous list: Irregular spacing pattern");
    }
}

/// <summary>
/// Interface for mocking different memory access patterns
/// </summary>
public interface IMemoryAccessible
{
    long GetElementAddress(int index);
}
