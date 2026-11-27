# Verdure Planets for Space Engineers 2

Server plugin for Y51 SE2 Online 0.18.5 and Space Engineers 2 4.0.0.3169. Adds Xenos, Glacies, Aridus, Umbra and Frigus to an existing Almagest world at their positions in Welcome To Verdure 9P. The existing world's seeds and the Workshop definitions generate fresh terrain. The plugin reads the selected world's planet IDs on each load and adds only the missing bodies.

The server requests the New Planet Workshop dependency (3844598738). Keep it available on subsequent loads so the engine can resolve the saved planetary definitions. The plugin also handles the lowercase `content` directory in that Workshop package on Linux.

## Test installation

Use a copy of the existing world with the AMP launcher that supports this repository. Add `https://github.com/vileider/se2-verdure-planets` in **Dodatki** on the test instance. Start the game through AMP. For an original four-body November save, expect `Prepared 5 new bodies, 0 already present` followed by a verification message with nine total bodies. Save, confirm the final save on shutdown, then start it again. Expect `Prepared 0 new bodies, 5 already present`, nine bodies and the same player bases and contract progress.

The plugin has been compiled and its hooks bound against the specified assemblies. Verification of placement, saving and restart in the November test instance is pending.

## Build

Use the .NET 10 SDK, the dedicated server's game assemblies and the matching Harmony DLL.

```sh
dotnet build VerdurePlanets.csproj -c Release -p:SE2Bin=/path/to/Game2 -p:HarmonyPath=/path/to/0Harmony.dll
```

The server binary is distributed in `dist/0.1.0/VerdurePlanets.dll`. Game assets for the additional bodies come from [New Planet on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3844598738). The object layout comes from [Welcome To Verdure 9P](https://steamcommunity.com/sharedfiles/filedetails/?id=3844603950).
