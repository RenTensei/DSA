using Xunit;
using Xunit.Abstractions;
using System;
using System.Runtime.InteropServices;

namespace DSA.Tests;

public class AddressResolutionTests : TestBase
{
    public AddressResolutionTests(ITestOutputHelper output) : base(output)
    {
    }

    /// <summary>
    /// Test 1: Demonstrates address resolution capabilities with different GCHandle types
    /// Shows why Pinned handles are needed for address resolution
    /// </summary>
    [Fact]
    public void Test1_AddressResolutionCapabilities()
    {
        // Arrange
        int[] numbers = { 100, 200, 300, 400, 500 };
        
        // Act & Assert - Test Pinned handle (allows address resolution)
        GCHandle pinnedHandle = GCHandle.Alloc(numbers, GCHandleType.Pinned);
        try
        {
            // Pinned handles allow address resolution
            IntPtr pinnedAddress = pinnedHandle.AddrOfPinnedObject();
            Assert.NotEqual(IntPtr.Zero, pinnedAddress);
            
            // We can calculate offsets from the base address
            IntPtr firstElementAddress = IntPtr.Add(pinnedAddress, 0 * sizeof(int));
            IntPtr secondElementAddress = IntPtr.Add(pinnedAddress, 1 * sizeof(int));
            
            // Verify we can read values from these addresses
            int firstValue = Marshal.ReadInt32(firstElementAddress);
            int secondValue = Marshal.ReadInt32(secondElementAddress);
            
            Assert.Equal(100, firstValue);
            Assert.Equal(200, secondValue);
            
            WriteLine($"Pinned handle - Base address: {pinnedAddress:X}");
            WriteLine($"First element address: {firstElementAddress:X}, Value: {firstValue}");
            WriteLine($"Second element address: {secondElementAddress:X}, Value: {secondValue}");
        }
        finally
        {
            pinnedHandle.Free();
        }
        
        // Act & Assert - Test Normal handle (opaque, no address resolution)
        GCHandle normalHandle = GCHandle.Alloc(numbers, GCHandleType.Normal);
        try
        {
            // Normal handles are opaque - they prevent GC but don't allow address resolution
            // This would throw an exception if we tried to get the address
            Assert.Throws<InvalidOperationException>(() =>
            {
                IntPtr normalAddress = normalHandle.AddrOfPinnedObject();
            });
            
            WriteLine("Normal handle - Address resolution not allowed (opaque)");
        }
        finally
        {
            normalHandle.Free();
        }
        
        // Act & Assert - Test Weak handle (no address resolution, allows GC)
        GCHandle weakHandle = GCHandle.Alloc(numbers, GCHandleType.Weak);
        try
        {
            // Weak handles don't prevent GC and don't allow address resolution
            Assert.Throws<InvalidOperationException>(() =>
            {
                IntPtr weakAddress = weakHandle.AddrOfPinnedObject();
            });
            
            WriteLine("Weak handle - Address resolution not allowed, object can be GC'd");
        }
        finally
        {
            weakHandle.Free();
        }
    }
    
    /// <summary>
    /// Test 2: Demonstrates memory layout visualization through address resolution
    /// Shows how we can "see" the actual memory structure
    /// </summary>
    [Fact]
    public void Test2_MemoryLayoutVisualization()
    {
        // Arrange - Create objects with known values
        byte[] bytes = { 0xAA, 0xBB, 0xCC, 0xDD };
        int[] ints = { 0x11223344, 0x55667788 };
        string text = "Hello";
        
        // Act - Get addresses and visualize memory layout
        WriteLine("=== Memory Layout Visualization ===");
        
        // Visualize byte array layout
        GCHandle bytesHandle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            IntPtr bytesBase = bytesHandle.AddrOfPinnedObject();
            WriteLine($"Byte array base: {bytesBase:X}");
            
            for (int i = 0; i < bytes.Length; i++)
            {
                IntPtr elementAddr = IntPtr.Add(bytesBase, i);
                byte value = Marshal.ReadByte(elementAddr);
                WriteLine($"  Address {elementAddr:X}: {value:X2} ({value})");
            }
        }
        finally
        {
            bytesHandle.Free();
        }
        
        // Visualize int array layout
        GCHandle intsHandle = GCHandle.Alloc(ints, GCHandleType.Pinned);
        try
        {
            IntPtr intsBase = intsHandle.AddrOfPinnedObject();
            WriteLine($"Int array base: {intsBase:X}");
            
            for (int i = 0; i < ints.Length; i++)
            {
                IntPtr elementAddr = IntPtr.Add(intsBase, i * sizeof(int));
                int value = Marshal.ReadInt32(elementAddr);
                WriteLine($"  Address {elementAddr:X}: {value:X8} ({value})");
            }
        }
        finally
        {
            intsHandle.Free();
        }
        
        // Note: String address resolution is more complex due to string interning
        // and the fact that strings are reference types, not value types
        WriteLine($"String '{text}' is a reference type - address resolution shows object header, not content");
    }
    
    /// <summary>
    /// Test 3: Demonstrates pointer arithmetic and memory offset calculations
    /// Shows how we can navigate through memory using address resolution
    /// </summary>
    [Fact]
    public void Test3_PointerArithmeticAndMemoryNavigation()
    {
        // Arrange - Create a mixed data structure
        byte[] mixedData = new byte[16];
        for (int i = 0; i < mixedData.Length; i++)
        {
            mixedData[i] = (byte)(i + 1); // 1, 2, 3, ..., 16
        }
        
        // Act - Use pointer arithmetic to navigate through memory
        GCHandle handle = GCHandle.Alloc(mixedData, GCHandleType.Pinned);
        try
        {
            IntPtr baseAddress = handle.AddrOfPinnedObject();
            WriteLine($"Base address: {baseAddress:X}");
            
            // Navigate through memory using pointer arithmetic
            for (int offset = 0; offset < mixedData.Length; offset += 4)
            {
                IntPtr currentAddress = IntPtr.Add(baseAddress, offset);
                byte value = Marshal.ReadByte(currentAddress);
                
                WriteLine($"Offset {offset}: Address {currentAddress:X}, Value: {value}");
                
                // Verify we can read the expected value
                Assert.Equal(offset + 1, value);
            }
            
            // Test reading different data types from the same memory
            IntPtr intAddress = baseAddress;
            int intValue = Marshal.ReadInt32(intAddress);
            WriteLine($"Reading as int from {intAddress:X}: {intValue:X8} ({intValue})");
            
            // The int value should be: 0x04030201 (little-endian)
            // 1 + (2 << 8) + (3 << 16) + (4 << 24)
            int expectedInt = 1 + (2 << 8) + (3 << 16) + (4 << 24);
            Assert.Equal(expectedInt, intValue);
            
        }
        finally
        {
            handle.Free();
        }
    }
}
