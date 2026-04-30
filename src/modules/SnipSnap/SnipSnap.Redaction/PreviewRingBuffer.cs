// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.5 (Side-by-side preview UX) and PRD
// invariant 5 (no on-disk vault of original titles). Originals live ONLY in
// volatile memory; the buffer evicts at capacity (default 10) and Dispose
// drops every reference. NO File.Write* anywhere — verified by grep at
// commit time.
using System;
using System.Collections.Generic;

namespace SnipSnap.Redaction;

/// <summary>
/// One row of the preview ring. Held in volatile memory only.
/// </summary>
public sealed record PreviewEntry(
    string Original,
    RedactionResult Result,
    DateTimeOffset CapturedAt);

/// <summary>
/// Bounded in-memory ring of the most recent <c>capacity</c> originals + their
/// redacted results. Implements PRD Story 2.4 / SS-2.5 / cross-PRD invariant 5
/// — originals NEVER touch disk. <see cref="Dispose"/> clears the buffer (so
/// the GC can collect originals immediately on app close).
/// </summary>
/// <remarks>
/// Thread-safe via a private lock. <see cref="Snapshot"/> returns a defensive
/// copy so the caller can iterate without taking the lock for the duration of
/// the iteration (and so a caller mutating the result can't corrupt internal
/// state).
/// </remarks>
public sealed class PreviewRingBuffer : IDisposable
{
    private readonly object _lock = new();
    private readonly Queue<PreviewEntry> _entries;
    private readonly int _capacity;
    private bool _disposed;

    public PreviewRingBuffer(int capacity = 10)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be positive.");
        }

        _capacity = capacity;
        _entries = new Queue<PreviewEntry>(capacity);
    }

    /// <summary>
    /// Append a new entry. Evicts the oldest entry if the buffer is at capacity.
    /// No-op once the buffer is disposed.
    /// </summary>
    public void Add(string original, RedactionResult result)
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            if (_entries.Count >= _capacity)
            {
                _entries.Dequeue();
            }

            _entries.Enqueue(new PreviewEntry(original, result, DateTimeOffset.UtcNow));
        }
    }

    /// <summary>
    /// Return a defensive copy of the current buffer in oldest-first order.
    /// Mutating the returned list does not affect the buffer.
    /// </summary>
    public IReadOnlyList<PreviewEntry> Snapshot()
    {
        lock (_lock)
        {
            return _entries.ToArray();
        }
    }

    /// <summary>
    /// Clear the buffer and mark the instance disposed. Originals are released
    /// from memory immediately (modulo GC scheduling). Idempotent.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            _entries.Clear();
            _disposed = true;
        }
    }
}
