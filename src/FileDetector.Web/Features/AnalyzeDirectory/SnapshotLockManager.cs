using System.Collections.Concurrent;

namespace FileDetector.Web.Features.AnalyzeDirectory;

public sealed class SnapshotLockManager
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    public async Task<IDisposable> AcquireAsync(string snapshotId, CancellationToken ct)
    {
        var semaphore = _locks.GetOrAdd(snapshotId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(ct);
        return new Releaser(snapshotId, semaphore, _locks);
    }

    private sealed class Releaser(string snapshotId, SemaphoreSlim semaphore, ConcurrentDictionary<string, SemaphoreSlim> locks) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            semaphore.Release();
        }
    }
}
