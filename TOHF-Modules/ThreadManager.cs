// 参考: https://github.com/SuperNewRoles/SuperNewRoles/blob/master/SuperNewRoles/main.cs#L72-L85
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;

namespace TownOfHost.Modules;

public static class ThreadManager
{
    private sealed class ThreadEntry
    {
        public CancellationTokenSource Cancellation { get; } = new();
        public Task Task { get; set; }
    }

    private static readonly Dictionary<string, ThreadEntry> Threads = new();
    private static readonly object SyncRoot = new();
    private static readonly LogHandler logger = Logger.Handler(nameof(ThreadManager));

    /// <summary>
    /// 指定した名前の処理をバックグラウンドで実行します。
    /// 同名の処理が実行中の場合は、既存のTaskを返します。
    /// </summary>
    public static Task RunThread(string threadName, Action<CancellationToken> action)
    {
        if (string.IsNullOrWhiteSpace(threadName))
            throw new ArgumentException("Thread name cannot be null or whitespace.", nameof(threadName));

        if (action == null)
            throw new ArgumentNullException(nameof(action));

        ThreadEntry entry;

        lock (SyncRoot)
        {
            if (Threads.TryGetValue(threadName, out var current))
            {
                if (!current.Task.IsCompleted)
                    return current.Task;

                Threads.Remove(threadName);
                current.Cancellation.Dispose();
            }

            entry = new ThreadEntry();
            Threads.Add(threadName, entry);

            entry.Task = Task.Run(() =>
            {
                try
                {
                    entry.Cancellation.Token.ThrowIfCancellationRequested();
                    IL2CPP.il2cpp_thread_attach(IL2CPP.il2cpp_domain_get());
                    action(entry.Cancellation.Token);
                }
                catch (OperationCanceledException) when (entry.Cancellation.IsCancellationRequested)
                {
                    // StopThreadによるキャンセルは正常な終了として扱います。
                    throw;
                }
                catch (Exception ex)
                {
                    logger.Exception(ex);
                    throw;
                }
            });

            _ = entry.Task.ContinueWith(
                _ => CleanupThread(threadName, entry),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        return entry.Task;
    }

    /// <summary>
    /// キャンセル通知を受け取らない処理向けのオーバーロードです。
    /// キャンセル可能にする場合はCancellationToken版を使用してください。
    /// </summary>
    public static Task RunThread(string threadName, Action action)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        return RunThread(threadName, _ => action());
    }

    /// <summary>
    /// 指定した処理にキャンセルを要求します。
    /// 実行中の処理を強制終了するものではありません。
    /// </summary>
    public static bool StopThread(string threadName)
    {
        ThreadEntry entry;

        lock (SyncRoot)
        {
            if (!Threads.TryGetValue(threadName, out entry) || entry.Task.IsCompleted)
                return false;
        }

        // CancelのコールバックがThreadManagerを呼び出してもデッドロックしないよう、
        // SyncRootの外でキャンセル通知を発行します。
        try
        {
            entry.Cancellation.Cancel();
            return true;
        }
        catch (ObjectDisposedException)
        {
            // 完了処理と競合してCancellationTokenSourceが破棄済みの場合。
            return false;
        }
    }

    public static Task GetThread(string threadName)
    {
        lock (SyncRoot)
        {
            return Threads[threadName].Task;
        }
    }

    public static Task TryGetThread(string threadName)
    {
        lock (SyncRoot)
        {
            return Threads.TryGetValue(threadName, out var entry)
                ? entry.Task
                : null;
        }
    }

    private static void CleanupThread(string threadName, ThreadEntry entry)
    {
        lock (SyncRoot)
        {
            // 同じ名前で開始された別のTaskを誤って削除しないよう、Entryの同一性を確認します。
            if (Threads.TryGetValue(threadName, out var current) && ReferenceEquals(current, entry))
                Threads.Remove(threadName);
        }

        entry.Cancellation.Dispose();
    }
}
