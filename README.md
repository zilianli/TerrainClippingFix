# Terrain Clipping Fix · 地形穿模修复

[Paradox Mods](https://mods.paradoxplaza.com/mods/175619/Windows) · [GitHub Releases](https://github.com/zilianli/TerrainClippingFix/releases/latest)

<img src="media/cover.png" width="350" alt="A construction mouse points to a tunnel where a sheet of grass gives way to clear asphalt">

**Cities: Skylines II · v1.0.0 · Windows / Direct3D 11**  
[简体中文](README.zh-CN.md) · [Release notes](CHANGELOG.md)

Move the camera down a tunnel approach and a sheet of grass can cover the lanes while the land outside the retaining walls disappears. Terrain Clipping Fix keeps the road in view without rebuilding it or changing the terrain in your save.

## In the game

| Fix off | Fix on |
| --- | --- |
| ![Grass cuts across the sunken road](media/01-plain-off.png) | ![Lane markings continue into the tunnel](media/02-plain-on.png) |
| ![Grass blocks the mountain approach](media/03-hill-off.png) | ![The approach is visible again, with a gap beside the right wall](media/04-hill-on.png) |

The first pair shows the road and both verges restored. In the hillside pair the road is visible again, but a narrow gap remains between the right wall and the slope. These are in-game captures from similar viewpoints. The cover is an illustration.

## Install and compare

1. Enable the mod in your Paradox Mods playset **or** extract the release ZIP and copy the TerrainClippingFix folder into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods` with the game closed. Use one installation only.
2. Open an existing city. The fix is on by default. No extra mod or road upgrade is required.
3. Pause near a tunnel. Toggle **Options → Terrain Clipping Fix → Fix terrain clipping** and return to the same view. To uninstall, disable the subscription or close the game and remove the local mod folder.

## Check that the fix is working

1. Restart the game after enabling the mod in your active playset. For manual installation, download [TerrainClippingFix-1.0.0.zip](https://github.com/zilianli/TerrainClippingFix/releases/download/v1.0.0/TerrainClippingFix-1.0.0.zip) and leave the subscription disabled.
2. Look for **Fix is active** in Options. If you see **Waiting for a city**, load a map first.
3. Lower the camera near a retaining wall. With the fix off, move back and forth until grass covers the lanes. Hold the camera still and turn the fix back on. Check the markings beneath the streetlight and the ground outside both walls. No clipping adjustments are needed.
4. If the fix is **Paused**, try a separate playset with this mod alone and restart. On **Error**, the game falls back to its original rendering. Check `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\TerrainClippingFix.log`.

## Scope and compatibility

Tested on **1.7.0f1** using Direct3D 11. Requires Shader Model 5 and GPU instancing. Other game builds are unverified. The mod leaves the simulation, road geometry and saved heightmap alone. It cannot repair gaps caused by the geometry of a road or an asset.

The shader counts clipping-volume faces behind the terrain using the stencil buffer. This avoids a camera-dependent inversion when the view starts inside a closed volume. It reuses the game's road data and final depth pass. If a layout check fails or another component owns the clipping callback, check the mod status in Options and `TerrainClippingFix.log` in the game data folder.

No obvious frame-rate change was observed in the test city. The session was not a controlled benchmark. For bug reports, include the game version, graphics API, relevant log lines and matching screenshots with the fix off and on.

## Build

Use a .NET SDK with netstandard2.1 support. Set Managed to your own game's Cities2_Data/Managed directory. The project embeds the supplied Windows shader bundle.

```powershell
dotnet build src/TerrainClippingFix.csproj -c Release -p:Managed="D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed"
```

To rebuild the bundle, use Unity 2022.3.71f1 with Windows build support. Place RoadClipZFail.shader in Assets and BuildBundle.cs in Assets/Editor. Run BuildBundle.Run with -bundleOut pointing to an output directory, then copy the generated terrainclippingfix asset bundle to src/Shader/terrainclippingfix.bundle before building the DLL.


