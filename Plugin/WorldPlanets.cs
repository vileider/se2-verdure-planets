using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Keen.Game2.Simulation.GameSystems.Colonization;
using Keen.Game2.Simulation.GameSystems.Discoveries.Discoverables;
using Keen.Game2.Simulation.GameSystems.Encounters.PlanetEncounters;
using Keen.Game2.Simulation.GameSystems.RangedAffectGenerators.Atmosphere;
using Keen.Game2.Simulation.GameSystems.RangedAffectGenerators.Gravity;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.Core.Game.GameSystems.Gravity;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Definitions;
using Keen.VRage.DCS.ObjectBuilders;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Voxels.Components;

namespace VerdurePlanets;

internal static class WorldPlanets
{
    internal static bool MatchedWorld { get; private set; }
    private static bool placing;
    internal static void BeginLoad() { MatchedWorld = false; placing = false; }

    // Y51 ordinarily restores an autosave on a load error. A plugin placement error must
    // leave the user's last save available for loading with the plugin disabled.
    internal static void GuardRecoveryDuringPlacement(Exception error)
    {
        if (placing) throw new InvalidOperationException("[Verdure 9P] Placement failed; preserving the current save.", error);
    }

    internal static void Verify(Session session)
    {
        var planets = session.GetEntitiesOfType<VoxelPlanetComponent>().Select(entity => entity.Get<VoxelPlanetComponent>()).ToArray();
        foreach (var body in PlanetLayout.Bodies)
        {
            var matches = planets.Where(p => p.Id == body.Id).ToArray();
            if (matches.Length != 1 || matches[0].Radius != body.Radius || matches[0].Generator.Guid != body.Generator)
                throw new InvalidOperationException($"[Verdure 9P] Native world failed verification for {body.Name}.");
        }
        Console.WriteLine($"[Verdure 9P] Verified Glacies, Aridus, Xenos, Umbra and Frigus. Total bodies: {planets.Length}.");
        placing = false;
    }
    private static readonly Guid VerdureSector = new("a9c387b1-0b0f-4ebe-95c3-671bc11810b0");
    private static readonly Guid KemikSector = new("648f4400-9c04-40b9-a41e-eca6410783f3");
    private static readonly FieldInfo Offloaded = AccessTools.Field(typeof(VoxelStorageComponentBaseObjectBuilder), "Offloaded")
        ?? throw new MissingFieldException(typeof(VoxelStorageComponentBaseObjectBuilder).FullName, "Offloaded");

    internal static void BeforeSpawn(EntityBundle bundle)
    {
        var sectors = bundle.Builders.SelectMany(b => b.OBsOfType<SectorComponentObjectBuilder>())
            .Select(s => s.Id).ToHashSet();
        // This engine entry point also handles small bundles for ships and encounters.
        if (!sectors.Contains(VerdureSector) || !sectors.Contains(KemikSector)) return;
        MatchedWorld = true;

        var planets = bundle.Builders.SelectMany(builder => builder.OBsOfType<VoxelPlanetComponentObjectBuilder>()
            .Select(planet => (builder, planet))).ToArray();
        var additions = new List<EntityObjectBuilder>();
        foreach (var body in PlanetLayout.Bodies)
        {
            var same = planets.Where(p => p.planet.Id == body.Id).ToArray();
            if (same.Length == 1 && same[0].builder.Definition.Guid == body.Composition) continue;
            placing = true;
            if (same.Length != 0)
                throw new InvalidOperationException($"[Verdure 9P] Conflicting world objects for {body.Name} ({body.Id}).");
            foreach (var (existing, planet) in planets)
            {
                var position = existing.OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform.Position;
                if ((position - body.Position).Length() < body.Radius + (double)planet.Radius)
                    throw new InvalidOperationException($"[Verdure 9P] Another planet occupies the location of {body.Name}.");
            }
            additions.Add(Build(body));
        }
        // Resolve all five sets of definitions before changing the world bundle.
        foreach (var builder in additions) bundle.Add(builder, null, true);
        Console.WriteLine($"[Verdure 9P] Prepared {additions.Count} new bodies, {PlanetLayout.Bodies.Length - additions.Count} already present.");
    }

    private static T Require<T>(Guid id) where T : Definition
    {
        if (Singleton<DefinitionManager>.Instance.TryGetDefinition(id, out T definition)) return definition;
        throw new InvalidOperationException($"[Verdure 9P] Missing {typeof(T).Name} {id}. Check Workshop item {Plugin.WorkshopId}.");
    }

    private static EntityObjectBuilder Build(Body body)
    {
        var composition = Require<EntityCompositeDefinition>(body.Composition);
        var defaults = Singleton<DefinitionManager>.Instance.GetPostProcessor<DefaultPrefabsPostProcessor>();
        var builder = defaults.GetDefaultOBFor(composition);
        builder.OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform =
            new WorldTransform(body.Position, Quaternion.Identity);
        var planet = builder.OB<VoxelPlanetComponent, VoxelPlanetComponentObjectBuilder>();
        planet.Id = body.Id;
        planet.BaseSeed = body.Seed;
        planet.Radius = body.Radius;
        planet.VoxelSize = 1f;
        // Request fresh procedural terrain instead of referring to blobs from another save.
        Offloaded.SetValue(planet, null);
        var gravity = builder.OB<GravityGeneratorComponent, GravityGeneratorObjectBuilder>();
        gravity.AffectDistance = 1.35f * body.Radius;
        gravity.AccelerationDistance = 1.05f * body.Radius;
        gravity.GravitationalAcceleration = body.Gravity;
        gravity.FallOffPower = -1;
        gravity.GravityShape = GravityShapeType.Spherical;
        if (body.HasAtmosphere)
        {
            var air = builder.OB<AtmosphereGeneratorComponent, AtmosphereGeneratorObjectBuilder>();
            air.AffectDistance = 100f * body.Radius;
            air.ConstantAffectDistance = body.Radius;
        }
        builder.OB<DiscoverablePlanetComponent, DiscoverablePlanetComponentObjectBuilder>().MapVisualPrefab =
            Require<PrefabDefinition>(body.MapPrefab);
        var snapshots = builder.OB<PlanetEnvironmentSnapshotsComponent, PlanetEnvironmentSnapshotsComponentObjectBuilder>();
        snapshots.Snapshots ??= new();
        snapshots.Snapshots[typeof(PlanetEnvironmentDataDefinition)] = Require<PlanetEnvironmentDataDefinition>(body.Environment);
        snapshots.Snapshots[typeof(EncounterPlanetEnvironmentModuleDefinition)] =
            Require<EncounterPlanetEnvironmentModuleDefinition>(body.Encounters);
        return builder;
    }
}
