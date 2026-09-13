using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace NitroControl.Core.Tuning;

public class StressTestService : IDisposable
{
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _stressTask;

    public bool IsRunning => _stressTask != null && !_stressTask.IsCompleted;

    public event EventHandler<StressTestStateChangedEventArgs>? StateChanged;

    public void Start()
    {
        if (IsRunning) return;

        _cancellationTokenSource = new CancellationTokenSource();
        var token = _cancellationTokenSource.Token;

        _stressTask = Task.Run(() => RunCpuStressTest(token), token);
        StateChanged?.Invoke(this, new StressTestStateChangedEventArgs(true));
    }

    public void Stop()
    {
        if (!IsRunning || _cancellationTokenSource == null) return;

        _cancellationTokenSource.Cancel();
        
        try
        {
            _stressTask?.Wait(1000);
        }
        catch (AggregateException) { }
        
        _cancellationTokenSource.Dispose();
        _cancellationTokenSource = null;
        _stressTask = null;

        StateChanged?.Invoke(this, new StressTestStateChangedEventArgs(false));
    }

    private void RunCpuStressTest(CancellationToken token)
    {
        // Maximize CPU utilization by running an infinite math loop on all available cores
        int coreCount = Environment.ProcessorCount;
        Task[] tasks = new Task[coreCount];

        for (int i = 0; i < coreCount; i++)
        {
            tasks[i] = Task.Run(() =>
            {
                // Prevent optimization from removing the loop
                double result = 0;
                while (!token.IsCancellationRequested)
                {
                    // Heavy floating point math
                    for (int j = 0; j < 10000; j++)
                    {
                        result += Math.Sqrt(j) * Math.Sin(j) * Math.Cos(j);
                    }
                }
                
                // Prevent compiler from dropping the result variable
                if (result == 0.12345)
                {
                    Debug.WriteLine("Never reached");
                }
            }, token);
        }

        try
        {
            Task.WaitAll(tasks, token);
        }
        catch (OperationCanceledException)
        {
            // Expected
        }
    }

    public void Dispose()
    {
        Stop();
    }
}

public class StressTestStateChangedEventArgs : EventArgs
{
    public bool IsRunning { get; }
    
    public StressTestStateChangedEventArgs(bool isRunning)
    {
        IsRunning = isRunning;
    }
}
