using System;
using System.Collections.Generic;
using Il2CppTask = Il2CppSystem.Threading.Tasks.Task<Il2CppSystem.Object>;

namespace DOWDebugMenu
{
    internal sealed class DebugCommandExecution
    {
        internal string Name { get; }
        internal Il2CppTask Task { get; }

        internal DebugCommandExecution(string name, Il2CppTask task)
        {
            Name = name;
            Task = task;
        }

        internal bool IsCompleted => Task == null || Task.IsCompleted;
        internal bool IsFaulted => Task != null && Task.IsFaulted;

        internal string ResultText
        {
            get
            {
                if (Task == null)
                {
                    return "No task.";
                }

                if (!Task.IsCompleted)
                {
                    return "Running...";
                }

                if (Task.IsFaulted)
                {
                    return Task.Exception?.ToString() ?? "Command failed.";
                }

                try
                {
                    return Task.Result?.ToString() ?? "null";
                }
                catch (Exception ex)
                {
                    return ex.Message;
                }
            }
        }
    }

    internal static class DebugCommandRunner
    {
        internal static DebugCommandExecution Start(DebugCommandEntry entry, IReadOnlyList<string> values)
        {
            var arguments = new object[entry.Arguments.Count];
            for (var i = 0; i < entry.Arguments.Count; i++)
            {
                var raw = values != null && i < values.Count ? values[i] : null;
                arguments[i] = ParseArgument(entry.Arguments[i].Type, raw);
            }

            return new DebugCommandExecution(entry.Name, DebugCommandBridge.Execute(entry.Name, arguments));
        }

        private static object ParseArgument(string type, string raw)
        {
            var value = raw ?? string.Empty;
            switch (type)
            {
                case "System.Boolean":
                    return bool.TryParse(value, out var boolean) && boolean;
                case "System.Int32":
                    return int.TryParse(value, out var integer) ? integer : 0;
                case "System.Int64":
                    return long.TryParse(value, out var longInteger) ? longInteger : 0L;
                case "System.Single":
                    return float.TryParse(value, out var single) ? single : 0f;
                case "System.Double":
                    return double.TryParse(value, out var number) ? number : 0d;
                default:
                    return value;
            }
        }
    }
}
