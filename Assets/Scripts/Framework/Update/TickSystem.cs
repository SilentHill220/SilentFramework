using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilentHill.Framework.Update
{
    public interface IUpdateTick
    {
        void OnUpdate(float deltaTime);
    }

    public interface IFixedUpdateTick
    {
        void OnFixedUpdate(float fixedDeltaTime);
    }

    public interface ILateUpdateTick
    {
        void OnLateUpdate(float deltaTime);
    }

    /// <summary>
    /// Centralized ticking MonoBehaviour living under a persistent Kernel object.
    /// </summary>
    public sealed class TickSystem : MonoBehaviour
    {
        private readonly List<IUpdateTick> _updateTicks = new List<IUpdateTick>(32);
        private readonly List<IFixedUpdateTick> _fixedUpdateTicks = new List<IFixedUpdateTick>(16);
        private readonly List<ILateUpdateTick> _lateUpdateTicks = new List<ILateUpdateTick>(16);

        public event Action<float> UpdateEvent;
        public event Action<float> LateUpdateEvent;
        public event Action<float> FixedUpdateEvent;

        public void Register(object tickable)
        {
            if (tickable is IUpdateTick u && !_updateTicks.Contains(u)) _updateTicks.Add(u);
            if (tickable is IFixedUpdateTick f && !_fixedUpdateTicks.Contains(f)) _fixedUpdateTicks.Add(f);
            if (tickable is ILateUpdateTick l && !_lateUpdateTicks.Contains(l)) _lateUpdateTicks.Add(l);
        }

        public void Unregister(object tickable)
        {
            if (tickable is IUpdateTick u) _updateTicks.Remove(u);
            if (tickable is IFixedUpdateTick f) _fixedUpdateTicks.Remove(f);
            if (tickable is ILateUpdateTick l) _lateUpdateTicks.Remove(l);
        }

        private void Update()
        {
            float dt = UnityEngine.Time.deltaTime;
            for (int i = 0; i < _updateTicks.Count; i++)
            {
                _updateTicks[i].OnUpdate(dt);
            }
            UpdateEvent?.Invoke(dt);
        }

        private void LateUpdate()
        {
            float dt = UnityEngine.Time.deltaTime;
            for (int i = 0; i < _lateUpdateTicks.Count; i++)
            {
                _lateUpdateTicks[i].OnLateUpdate(dt);
            }
            LateUpdateEvent?.Invoke(dt);
        }

        private void FixedUpdate()
        {
            float fdt = UnityEngine.Time.fixedDeltaTime;
            for (int i = 0; i < _fixedUpdateTicks.Count; i++)
            {
                _fixedUpdateTicks[i].OnFixedUpdate(fdt);
            }
            FixedUpdateEvent?.Invoke(fdt);
        }
    }
}


