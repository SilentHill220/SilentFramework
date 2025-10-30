using System;
using System.Collections.Generic;

namespace SilentHill.Framework.Core
{
    /// <summary>
    /// Simple type-based service locator for runtime services.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _typeToInstance = new Dictionary<Type, object>();

        public static void Register<TService>(TService instance, bool overwrite = false) where TService : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            var key = typeof(TService);
            if (_typeToInstance.ContainsKey(key))
            {
                if (!overwrite)
                {
                    throw new InvalidOperationException($"Service already registered: {key.FullName}");
                }
                _typeToInstance[key] = instance;
                return;
            }
            _typeToInstance.Add(key, instance);
        }

        public static bool TryResolve<TService>(out TService service) where TService : class
        {
            if (_typeToInstance.TryGetValue(typeof(TService), out var obj))
            {
                service = obj as TService;
                return service != null;
            }
            service = null;
            return false;
        }

        public static TService Resolve<TService>() where TService : class
        {
            if (!TryResolve<TService>(out var service))
            {
                throw new KeyNotFoundException($"Service not found: {typeof(TService).FullName}");
            }
            return service;
        }

        public static bool IsRegistered<TService>() where TService : class
        {
            return _typeToInstance.ContainsKey(typeof(TService));
        }

        public static void Clear()
        {
            _typeToInstance.Clear();
        }
    }
}


