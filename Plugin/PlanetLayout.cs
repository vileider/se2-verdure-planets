using System;
using Keen.VRage.Library.Mathematics;

namespace VerdurePlanets;

internal sealed record Body(string Name, Guid Id, Guid Composition, Guid Generator, Guid MapPrefab, Guid Environment,
    Guid Encounters, Vector3D Position, int Seed, int Radius, float Gravity, bool HasAtmosphere);

internal static class PlanetLayout
{
    // Physical centres, base seeds, radii and definition IDs from the stock-engine 9P save.
    // The map prefabs are shared by several bodies in the source world.
    private static readonly Guid VerdureIcon = new("db7cc581-52a7-4225-81ec-6fba82d1d085");
    private static readonly Guid KemikIcon = new("a4e63e64-ae07-4941-9bb7-0c4cf9abb0a5");
    internal static readonly Body[] Bodies =
    {
        new("Xenos", new("9f805aaf-ea48-4119-8023-d2afb8a08746"), new("0acb6f91-b509-403f-970a-a1904fbf7cb5"), new("c6c69f5e-6305-4791-b5c3-68e19d031bf8"), VerdureIcon,
            new("976112a9-2d15-4913-84d2-c918b9bb6e58"), new("22cd77ac-2d49-456f-a6ed-54011d7dd88c"),
            new(-2214943.497441465, 331448.717374116, -13314946.10264102), 51915, 60000, 10.79f, true),
        new("Glacies", new("9ae4a0fa-a470-4248-853e-f3b0e77d405b"), new("7b92f052-e0c0-439a-a072-37db079bc0bc"), new("6113ed52-b8e3-4d22-ac6e-391fad7a8e8c"), VerdureIcon,
            new("b877d3c4-a3a8-4a04-a59c-0460fb704018"), new("a6f6e469-eb8a-4fc8-a6cf-ea30c879675c"),
            new(5654854.027748004, 152470.1689972527, -11665151.193145512), 12905, 40000, 9.81f, true),
        new("Aridus", new("83c585c2-3488-4d3c-9a1c-2185594d511f"), new("12f08458-cf5f-4303-a3b2-4e7cc2407c9e"), new("7dee01ee-d7a2-4594-9f1f-116bec37d788"), KemikIcon,
            new("7a32729b-81d7-4622-acdc-ccd222c6677b"), new("35405d36-553c-4b95-b393-248749e077c9"),
            new(-3918979.6824166244, 95586.15129745702, -7297681.8445997825), 57882, 30000, 11.77f, true),
        new("Frigus", new("48dec20b-2f6e-4ce7-910c-eae264bb6a05"), new("d2606897-0acc-40ae-bc42-1d8c6444e96f"), new("2cf2f273-9316-4b8c-966f-b12cf87c4849"), KemikIcon,
            new("14f7f877-381e-450e-a513-28924ccbc8c0"), new("9ccbf803-a6af-4e4a-a43a-e91620cc9cd6"),
            new(5687223.695905588, 232192.40790096635, -11464683.722534742), 27937, 20000, 2.45f, false),
        new("Umbra", new("a4bc1850-b173-4190-9ead-0be103517afd"), new("c6915703-89af-4234-9fc9-27f7d267e1d8"), new("9f3fbc0f-dcf3-4799-9c95-742cdd5b47e3"), KemikIcon,
            new("5d4ad99e-8daa-4728-a271-0793f4bfae6e"), new("a2db5c55-43bf-456d-975b-5ae770e298de"),
            new(-2248859.618478568, 483744.92612369946, -13086950.623424845), 48621, 20000, 2.45f, false),
    };
}
