using System;
using System.Collections.Generic;
using Il2CppSystem.Threading.Tasks;
using KingArt.DebugCommands.Services;
using KingArt.GameCore;

namespace DOWDebugMenu
{
    internal static class DebugCommandBridge
    {
        private static IDebugCommandsService _service;
        private static bool _resolveFailureLogged;

        internal static bool TryResolve(out IDebugCommandsService service)
        {
            service = _service;
            if (service != null)
            {
                return true;
            }

            try
            {
                service = ServiceLocator.GetService<IDebugCommandsService>();
                _service = service;
                _resolveFailureLogged = false;
                return service != null;
            }
            catch (Exception ex)
            {
                if (!_resolveFailureLogged)
                {
                    Plugin.Logger?.LogWarning($"Debug command service is not available yet: {ex.Message}");
                    _resolveFailureLogged = true;
                }

                return false;
            }
        }

        internal static List<IDebugCommandInfo> GetCommands()
        {
            var result = new List<IDebugCommandInfo>();
            if (!TryResolve(out var service))
            {
                return result;
            }

            try
            {
                var commands = service.GetDebugCommands();
                var enumerator = commands.GetEnumerator().TryCast<Il2CppSystem.Collections.IEnumerator>();
                if (enumerator == null)
                {
                    var nonGeneric = commands.TryCast<Il2CppSystem.Collections.IEnumerable>();
                    enumerator = nonGeneric?.GetEnumerator();
                }

                if (enumerator == null)
                {
                    Plugin.Logger?.LogWarning("Debug command enumerator could not be cast to a non-generic enumerator.");
                    return result;
                }
                while (enumerator.MoveNext())
                {
                    var command = enumerator.Current?.TryCast<IDebugCommandInfo>();
                    if (command != null)
                    {
                        result.Add(command);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogWarning($"Could not read debug commands: {ex.Message}");
            }

            return result;
        }

        internal static Task<Il2CppSystem.Object> Execute(string name, object[] arguments)
        {
            if (!TryResolve(out var service))
            {
                throw new InvalidOperationException("Debug command service is not available.");
            }

            var values = arguments ?? Array.Empty<object>();
            var il2cppValues = new Il2CppSystem.Object[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                il2cppValues[i] = ToIl2CppObject(values[i]);
            }

            return service.ExecuteCommand(name, il2cppValues);
        }

        private static Il2CppSystem.Object ToIl2CppObject(object value)
        {
            switch (value)
            {
                case null:
                    return null;
                case string text:
                    return text;
                case bool boolean:
                    return boolean;
                case int integer:
                    return integer;
                case uint unsignedInteger:
                    return unsignedInteger;
                case long longInteger:
                    return longInteger;
                case ulong unsignedLongInteger:
                    return unsignedLongInteger;
                case float single:
                    return single;
                case double number:
                    return number;
                case char character:
                    return character;
                default:
                    return value.ToString();
            }
        }
    }
}
