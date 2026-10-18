# SVS Collision Plus

Soft breast collisions for Summer Vacation Scramble (SamabakeScramble). It reduces breast–belly clipping when pregnancy enlarges the abdomen and preserves native breast motion.

Soft breast collisions for Summer Vacation Scramble, focused on breast–belly clipping after pregnancy deformation. Based on [AL Collision Plus](https://github.com/rock-1995/AL_CollisionPlus).

## Download and installation

Download `SVS_CollisionPlus_0.1.4.zip` from [Releases](https://github.com/rock-1995/SVS_CollisionPlus/releases/latest).

1. Close the game completely.
2. Merge the archive's `BepInEx` folder into the game directory.
3. Start the game. The installed file should be `BepInEx/plugins/SVS_CollisionPlus/SVS_CollisionPlus.dll`.

Requires **BepInEx 6 IL2CPP**. This build uses SVS's native MagicaCloth and was developed and verified on SamabakeScramble v1.1.5P1. Use [SVS Pregnancy](https://github.com/rock-1995/SVS.Pregnancy.Plugin.dll) or another deformation plugin to control belly shape. This plugin handles breast contact.

To upgrade, replace the DLL and keep your collision settings. **If you used the 0.1.3 diagnostic build, set `CaptureEvidence` to `false`.** Saved values of `true` survive the upgrade.

To uninstall, delete the plugin DLL.

## Settings

With BepInEx Configuration Manager installed, press **F1** and search for `SVS Collision Plus`. You can also close the game and edit `BepInEx/config/local.svs.collisionplus.cfg`.

| Setting | Purpose | Default |
| --- | --- | --- |
| `Enabled` | Master switch. Disabling it clears displacement added by the plugin. | On |
| `BreastAbdomen` | Soft breast–abdomen contact | On |
| `BreastBody` | Breast contact with other body regions | Off |
| `BreastGround` | Breast contact with the ground and other scene support surfaces | Off |
| `CaptureEvidence` | Full snapshots for offline diagnostics. Adds overhead. | Off |

Start with the defaults. You can adjust these settings if needed.

- `BreastAbdomenStrength` controls correction strength.
- `BreastAbdomenMaxOffsetHeightRatio` limits added displacement.
- `BreastAbdomenCompressionHeightRatio` allows soft compression. Smaller values are stricter.
- `BreastAbdomenMaxSpeedHeightRatio` and `BreastAbdomenResponsePerSecond` control response speed.

## Performance in 0.1.4

The update improves surface search order and body region bounds. It uses the original probes, collision parameters, solver iterations, and smoothing.

Offline tests used nine captured scenes and two ways of initializing the search tree. Mean breast–abdomen solve time fell from **12.81 ms to 1.66 ms**, a reduction of about **87%**. All 432 complete solves and 44,648 nearest-surface queries matched 0.1.3. These timings cover offline breast–abdomen solver work on the same machine.

## Scope and limitations

The plugin reads the body mesh after pregnancy deformation and applies extra displacement only to the breasts. Belly shape and belly or hair springs are handled by the game or other plugins. Extreme body shapes, clothing, and poses can still cause clipping.

Diagnostic logging and the status overlay are disabled by default. Enable `CaptureEvidence` during troubleshooting to save snapshots in a `diagnostics` folder beside the plugin.

See [Development and validation](DEVELOPMENT.md) for building, offline tests, and diagnostic tools. Game assets, third-party runtimes, character meshes, and captured scenes are excluded from the repository.
