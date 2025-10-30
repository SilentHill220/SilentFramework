using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SilentHill.Framework.Core;
using SilentHill.Framework.Update;

namespace SilentHill.Framework.Time
{
    public interface ITimerService
    {
        long ScheduleOnce(float delaySeconds, Action callback);
        long ScheduleRepeating(float intervalSeconds, Action callback, float initialDelaySeconds = 0f);
        bool Cancel(long handleId);
        Task Delay(float seconds, CancellationToken cancellationToken = default);
    }

    internal sealed class TimerService : ITimerService, IUpdateTick
    {
        private struct Timer
        {
            public long id;
            public float remaining;
            public float interval;
            public bool repeating;
            public Action callback;
        }

        private long _nextId = 1;
        private readonly List<Timer> _timers = new List<Timer>(64);
        private readonly Dictionary<long, int> _idToIndex = new Dictionary<long, int>(64);

        public TimerService(TickSystem tickSystem)
        {
            tickSystem.Register(this);
        }

        public long ScheduleOnce(float delaySeconds, Action callback)
        {
            return AddTimer(delaySeconds, 0f, callback, false);
        }

        public long ScheduleRepeating(float intervalSeconds, Action callback, float initialDelaySeconds = 0f)
        {
            float first = initialDelaySeconds > 0f ? initialDelaySeconds : intervalSeconds;
            return AddTimer(first, intervalSeconds, callback, true);
        }

        public bool Cancel(long handleId)
        {
            if (_idToIndex.TryGetValue(handleId, out int idx))
            {
                RemoveAt(idx);
                return true;
            }
            return false;
        }

        public async Task Delay(float seconds, CancellationToken cancellationToken = default)
        {
            var tcs = new TaskCompletionSource<bool>();
            long handle = 0;
            handle = ScheduleOnce(seconds, () =>
            {
                tcs.TrySetResult(true);
            });
            using (cancellationToken.Register(() =>
            {
                if (Cancel(handle)) tcs.TrySetCanceled(cancellationToken);
            }))
            {
                await tcs.Task;
            }
        }

        public void OnUpdate(float deltaTime)
        {
            for (int i = 0; i < _timers.Count; i++)
            {
                var t = _timers[i];
                t.remaining -= deltaTime;
                if (t.remaining <= 0f)
                {
                    try { t.callback?.Invoke(); }
                    catch (Exception ex)
                    {
                        if (ServiceLocator.TryResolve<ILogger>(out var logger))
                        {
                            logger.Exception(ex, "Timer callback exception");
                        }
                    }

                    if (t.repeating)
                    {
                        t.remaining += t.interval <= 0f ? 0.0001f : t.interval;
                        _timers[i] = t;
                    }
                    else
                    {
                        RemoveAt(i);
                        i--;
                    }
                }
                else
                {
                    _timers[i] = t;
                }
            }
        }

        private long AddTimer(float delay, float interval, Action callback, bool repeating)
        {
            var id = _nextId++;
            var timer = new Timer
            {
                id = id,
                remaining = delay < 0f ? 0f : delay,
                interval = interval,
                repeating = repeating,
                callback = callback
            };
            _idToIndex[id] = _timers.Count;
            _timers.Add(timer);
            return id;
        }

        private void RemoveAt(int index)
        {
            var last = _timers.Count - 1;
            var removed = _timers[index];
            _idToIndex.Remove(removed.id);
            if (index != last)
            {
                var tail = _timers[last];
                _timers[index] = tail;
                _idToIndex[tail.id] = index;
            }
            _timers.RemoveAt(last);
        }
    }
}


