using System;
using System.Collections.Generic;

Console.WriteLine("🚀 Starting memory consumption test...");

// Snapshot of managed heap usage (approx). 'false' => do NOT force a GC before measuring.
Console.WriteLine($"Initial memory: {GC.GetTotalMemory(false) / (1024 * 1024):N0} MB");

var arrays = new List<byte[]>(); // Retention root: keeps allocations alive => GC cannot reclaim them.
var iteration = 0;
var totalAllocated = 0L;

var info = GC.GetGCMemoryInfo();
Console.WriteLine($"GC budget (TotalAvailableMemoryBytes): {info.TotalAvailableMemoryBytes:N0}");
Console.WriteLine($"Committed managed bytes (TotalCommittedBytes): {info.TotalCommittedBytes:N0}");
Console.WriteLine($"Heap size at last GC (HeapSizeBytes): {info.HeapSizeBytes:N0}");
Console.WriteLine($"HighMemoryLoadThresholdBytes: {info.HighMemoryLoadThresholdBytes:N0}");

try
{
    while (true)
    {
        iteration++;

        // LOH allocation: 8 MiB >= 85 KB threshold -> lands on the Large Object Heap (Gen2, not compacted by default).
        var arraySize = 8 * 1024 * 1024; // 8MB

        // Managed allocation on the GC heap (LOH path).
        var newArray = new byte[arraySize];


        // Touch a small prefix -> forces OS to back some pages physically; also demonstrates it's a "real" buffer.
        // Arrays are logically zero-initialized; OS zero pages mean CLR doesn't have to write zeros explicitly.
        for (int i = 0; i < Math.Min(arraySize, 1000); i++)
        {
            newArray[i] = (byte)(iteration % 256);
        }

        arrays.Add(newArray);        // Retain reference -> prevents GC from freeing 'newArray'.
        totalAllocated += arraySize; // Logical tally (not exact process RSS).

        // Another managed-heap snapshot; still approximate.
        var currentMemory = GC.GetTotalMemory(false);
        Console.WriteLine($"📈 Iteration {iteration}: Allocated {totalAllocated / (1024 * 1024):N0} MB total, Current: {currentMemory / (1024 * 1024):N0} MB");

        if (iteration % 5 == 0)
        {
            // Induced full, blocking GC across all generations (STW).
            // Because we keep references, there's little to reclaim; this mainly demonstrates pause behavior.
            Console.WriteLine("🔄 Forcing garbage collection...");

            var before = GC.GetTotalMemory(false);
            GC.Collect(); // Full blocking collection; LOH is collected but not compacted by default.
            var after = GC.GetTotalMemory(false);

            // Managed OOM: occurs when the CLR cannot fulfill the next allocation within the configured GC heap budget.
            // If you also run under a container memory cap, the OS might kill the process instead (no managed exception).
            Console.WriteLine($"   Memory: {before / (1024 * 1024):N0} MB -> {after / (1024 * 1024):N0} MB");
        }
    }
}
catch (OutOfMemoryException oom)
{
    Console.WriteLine($"💥 SUCCESS! OutOfMemoryException: {oom.Message}");
    Console.WriteLine($"   Final iteration: {iteration}");
    Console.WriteLine($"   Total allocated: {totalAllocated / (1024 * 1024):N0} MB");
    Console.WriteLine($"   Final memory: {GC.GetTotalMemory(false) / (1024 * 1024):N0} MB");
    Environment.Exit(0); // Exit successfully since OOM is expected
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Unexpected exception: {ex.GetType().Name}: {ex.Message}");
    Environment.Exit(1);
}
