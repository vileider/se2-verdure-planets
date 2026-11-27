using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Core.Plugins;
using Keen.VRage.Core.Project;

namespace VerdurePlanets;

public sealed class Plugin : IPlugin, IDisposable
{
    internal const ulong WorkshopId = 3844598738;
    private readonly PluginHost host;
    private readonly Harmony patches = new("verdure.planets.9p");
    private bool installed;
    private static PropertyInfo workshopIds;
    private static FieldInfo workshopFolders;
    private static object currentApp;

    public Plugin(PluginHost host)
    {
        this.host = host;
        if (host.Args.Contains("-y51headless", StringComparer.OrdinalIgnoreCase))
            host.OnBeforeProjectsLoaded += Install;
    }

    private void Install(List<VRageProject> projects)
    {
        if (installed) return;
        var mods = AccessTools.TypeByName("Y51_SE2Online.Dedicated.DedicatedMods");
        var prepare = AccessTools.Method(mods, "PrepareAsync") ?? throw new MissingMethodException("Y51 DedicatedMods.PrepareAsync");
        workshopIds = prepare.GetParameters()[1].ParameterType.GetProperty("WorkshopIds");
        workshopFolders = AccessTools.Field(mods, "Folders") ?? throw new MissingFieldException(mods.FullName, "Folders");
        if (workshopIds?.PropertyType != typeof(ulong[]) || workshopIds.GetSetMethod(true) == null)
            throw new MissingMemberException("Y51 DedicatedConfig.WorkshopIds");
        try
        {
            patches.Patch(prepare, prefix: new HarmonyMethod(typeof(Plugin), nameof(IncludeWorkshopMod)));
            patches.Patch(AccessTools.Method(mods, "AsMod"),
                prefix: new HarmonyMethod(typeof(Plugin), nameof(PrepareWorkshopProject)),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(CheckRequiredMod)));
            patches.Patch(AccessTools.Method(typeof(IEntitySpawnerFunctions), nameof(IEntitySpawnerFunctions.SpawnBundleAsyncWithPruningRetry)),
                prefix: new HarmonyMethod(typeof(WorldPlanets), nameof(WorldPlanets.BeforeSpawn)));
            patches.Patch(AccessTools.Method(AccessTools.TypeByName("Y51_SE2Online.Dedicated.DedicatedRuntime"), "RestoreNewestAutosave"),
                prefix: new HarmonyMethod(typeof(WorldPlanets), nameof(WorldPlanets.GuardRecoveryDuringPlacement)));
            patches.Patch(AccessTools.Method(AccessTools.TypeByName("Y51_SE2Online.Dedicated.NativeSessionSettings"), "Finish"),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(VerifyLoadedWorld)));
            installed = true;
            Console.WriteLine("[Verdure 9P] Planet installer enabled.");
        }
        catch
        {
            patches.UnpatchAll(patches.Id);
            throw;
        }
    }

    private static void IncludeWorkshopMod(object __0, object __1)
    {
        currentApp = __0;
        WorldPlanets.BeginLoad();
        var ids = (ulong[])workshopIds.GetValue(__1) ?? Array.Empty<ulong>();
        if (!ids.Contains(WorkshopId)) workshopIds.SetValue(__1, ids.Append(WorkshopId).ToArray());
    }

    private static void CheckRequiredMod(ulong id, object __result)
    {
        if (id == WorkshopId && __result == null)
            throw new InvalidOperationException("[Verdure 9P] Steam could not load New Planet; world load cancelled.");
    }

    private static void PrepareWorkshopProject(ulong id)
    {
        if (id != WorkshopId || !OperatingSystem.IsLinux()) return;
        var folders = (IReadOnlyDictionary<ulong,string>)workshopFolders.GetValue(null);
        if (folders.TryGetValue(id, out string folder)) PrepareLinuxContent(folder);
    }

    private static void VerifyLoadedWorld()
    {
        if (!WorldPlanets.MatchedWorld) return;
        var server = AccessTools.Property(currentApp.GetType(), "Server").GetValue(currentApp);
        WorldPlanets.Verify((Session)AccessTools.Property(server.GetType(), "Session").GetValue(server));
    }

    private static void PrepareLinuxContent(string folder)
    {
        string lower = Path.Combine(folder, "content"), upper = Path.Combine(folder, "Content");
        if (File.Exists(Path.Combine(upper, "definitionsets.vrb"))) return;
        if (!File.Exists(Path.Combine(lower, "definitionsets.vrb")))
            throw new FileNotFoundException("[Verdure 9P] Workshop package has no readable definitionsets.vrb.", lower);
        if (Directory.Exists(upper))
        {
            // Directory.Delete without recursion only removes the empty directory made by the locator.
            if (new DirectoryInfo(upper).LinkTarget != null || Directory.EnumerateFileSystemEntries(upper).Any())
                throw new IOException($"[Verdure 9P] Existing {upper} needs inspection.");
            Directory.Delete(upper);
        }
        Directory.CreateSymbolicLink(upper, "content");
    }

    public void Dispose()
    {
        host.OnBeforeProjectsLoaded -= Install;
        if (installed) patches.UnpatchAll(patches.Id);
    }
}
