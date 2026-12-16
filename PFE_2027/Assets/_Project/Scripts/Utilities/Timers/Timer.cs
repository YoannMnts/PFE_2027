using System;
using System.Threading;
using UnityEngine;

namespace PFE.Utilities.Timers
{
    public class Timer
    {
        public event Action<float> OnTick;
        public event Action OnFinish;
        public bool IsFinish => elapsed >= duration;
        
        private readonly float duration;
        private readonly float interval;

        private readonly AwaitableCompletionSource resumeSignal = new();

        private CancellationTokenSource cts;
        private float elapsed;
        private bool isPaused;

        public Timer(float duration, float interval = .1f)
        {
            this.duration = duration;
            elapsed = duration;
            this.interval = interval;
        }

        public async void Run()
        {
            try
            {
                cts?.Cancel();
                cts?.Dispose();
                cts = new CancellationTokenSource();
                elapsed = 0f;
                isPaused = false;
                
                while (elapsed < duration)
                {
                    if (isPaused)
                    {
                        resumeSignal.Reset();
                        await resumeSignal.Awaitable;
                        continue;
                    }

                    await Awaitable.WaitForSecondsAsync(interval, cts.Token);
                    elapsed += interval;
                    OnTick?.Invoke(elapsed);
                }
                
                OnFinish?.Invoke();
            }
            catch (OperationCanceledException)
            {
                // Expected when Stop() cancels a run in progress - not an error.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void Stop()
        {
            
            cts?.Cancel();
            resumeSignal.TrySetCanceled();
        }

        public void Pause() => isPaused = true;

        public void Resume()
        {
            isPaused = false;
            resumeSignal.TrySetResult();
        }
    }
}
