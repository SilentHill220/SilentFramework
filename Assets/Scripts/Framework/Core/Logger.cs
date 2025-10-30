using System;
using UnityEngine;

namespace SilentHill.Framework.Core
{
    public interface ILogger
    {
        void Debug(string message);
        void Info(string message);
        void Warn(string message);
        void Error(string message);
        void Exception(Exception ex, string message = null);
    }

    public sealed class UnityLogger : ILogger
    {
        private readonly string _tag;

        public UnityLogger(string tag = "Framework")
        {
            _tag = string.IsNullOrEmpty(tag) ? "Framework" : tag;
        }

        public void Debug(string message)
        {
            UnityEngine.Debug.Log($"[{_tag}] {message}");
        }

        public void Info(string message)
        {
            UnityEngine.Debug.Log($"[{_tag}] {message}");
        }

        public void Warn(string message)
        {
            UnityEngine.Debug.LogWarning($"[{_tag}] {message}");
        }

        public void Error(string message)
        {
            UnityEngine.Debug.LogError($"[{_tag}] {message}");
        }

        public void Exception(Exception ex, string message = null)
        {
            if (string.IsNullOrEmpty(message))
            {
                UnityEngine.Debug.LogException(ex);
            }
            else
            {
                UnityEngine.Debug.LogError($"[{_tag}] {message}");
                UnityEngine.Debug.LogException(ex);
            }
        }
    }
}


