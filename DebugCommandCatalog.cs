using System;
using System.Collections.Generic;
using System.Linq;
using KingArt.DebugCommands.Services;

namespace DOWDebugMenu
{
    internal sealed class DebugCommandArgument
    {
        internal string Name { get; init; }
        internal string Description { get; init; }
        internal string Type { get; init; }
    }

    internal sealed class DebugCommandEntry
    {
        internal string Name { get; init; }
        internal string Description { get; init; }
        internal IReadOnlyList<DebugCommandArgument> Arguments { get; init; }

        internal string Category
        {
            get { return DebugCommandCatalog.GetCategory(Name); }
        }
    }

    internal static class DebugCommandCatalog
    {
        private static readonly string[] CategoryOrder =
        {
            "Entities",
            "Gameplay & UI",
            "Scenarios & Replays",
            "Multiplayer",
            "Rendering & Textures",
            "Performance",
            "Automation & Tests",
            "Diagnostics",
            "System"
        };

        private static List<DebugCommandEntry> _entries;

        internal static IReadOnlyList<DebugCommandEntry> Entries
        {
            get
            {
                if (_entries == null)
                {
                    Refresh();
                }

                return _entries;
            }
        }

        internal static void Refresh()
        {
            var entries = new List<DebugCommandEntry>();
            foreach (var command in DebugCommandBridge.GetCommands())
            {
                var arguments = new List<DebugCommandArgument>();
                var commandArguments = command.Arguments;
                if (commandArguments != null)
                {
                    for (var i = 0; i < commandArguments.Length; i++)
                    {
                        var argument = commandArguments[i];
                        if (argument == null)
                        {
                            continue;
                        }

                        arguments.Add(new DebugCommandArgument
                        {
                            Name = argument.Name ?? $"arg{i}",
                            Description = argument.Description ?? string.Empty,
                            Type = argument.Type ?? "String"
                        });
                    }
                }

                entries.Add(new DebugCommandEntry
                {
                    Name = command.Name ?? string.Empty,
                    Description = command.Description ?? string.Empty,
                    Arguments = arguments
                });
            }

            _entries = entries
                .OrderBy(entry => CategoryIndex(entry.Category))
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static int CategoryIndex(string category)
        {
            for (var i = 0; i < CategoryOrder.Length; i++)
            {
                if (string.Equals(CategoryOrder[i], category, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return CategoryOrder.Length;
        }

        internal static string GetCategory(string commandName)
        {
            var name = commandName ?? string.Empty;
            if (StartsWith(name, "Entities."))
            {
                return "Entities";
            }

            if (StartsWith(name, "KAOS.") || string.Equals(name, "Invite.Party", StringComparison.OrdinalIgnoreCase))
            {
                return "Multiplayer";
            }

            if (StartsWith(name, "Perf.")
                || StartsWith(name, "Superluminal.")
                || IsAnyOf(name, "DumpFrameTime", "RequestDumpForTick", "SetTargetFrameRate", "SetBenchmarkTargetSuffix", "ForceGCCollect", "UnloadUnusedAssets"))
            {
                return "Performance";
            }

            if (StartsWith(name, "Shader.")
                || StartsWith(name, "Textures_")
                || Contains(name, "Texture")
                || Contains(name, "MipMap"))
            {
                return "Rendering & Textures";
            }

            if (Contains(name, "Automation")
                || Contains(name, "Automated")
                || StartsWith(name, "Test_")
                || StartsWith(name, "test"))
            {
                return "Automation & Tests";
            }

            if (StartsWith(name, "Start_Scenario")
                || StartsWith(name, "LoadServerReplay")
                || StartsWith(name, "SaveLocalServerReplay")
                || IsAnyOf(name, "Start_Dev_Sandbox", "Get_Relevant_Scenarios", "DumpScenarioConfig", "WaitForMainMenu"))
            {
                return "Scenarios & Replays";
            }

            if (StartsWith(name, "UI.")
                || IsAnyOf(name, "ToggleWindIndicator", "SetSimpleHealthbars", "ForceReaction", "Set_Do_All_Unit_Ability_Combinations"))
            {
                return "Gameplay & UI";
            }

            if (IsAnyOf(name, "Shutdown", "enable_debug_restart", "disable_debug_restart")
                || StartsWith(name, "exit_application"))
            {
                return "System";
            }

            return "Diagnostics";
        }

        private static bool StartsWith(string value, string prefix)
        {
            return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Contains(string value, string part)
        {
            return value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsAnyOf(string value, params string[] candidates)
        {
            return candidates.Any(candidate => string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase));
        }

        internal static IEnumerable<string> Categories()
        {
            return CategoryOrder
                .Where(category => Entries.Any(entry => string.Equals(entry.Category, category, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
