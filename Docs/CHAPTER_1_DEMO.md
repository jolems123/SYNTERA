# Chapter 1 realistic demo

Goal: one polished chapter (the strike, the bridge rescue, Kato's depot) with human characters, better light, voices and music. The other 11 chapters stay as placeholders until this one is approved.

## What the code does now

- Any human model with the right name replaces its capsule, at its real size, with its feet on the ground.
- One menu command prepares downloaded models: **SYNTERA > Set Up Human Characters**.
- Sky, haze, ambient light and soft shadows are set in `SynteraAtmosphere.cs`. This has not been looked at in Unity yet.
- Music files named `calm` and `crisis` in `Assets/Syntera/Resources/Music/` replace the generated tones.

## Add the people (about seven downloads)

1. Create the folders `Syntera-Unity/Assets/Syntera/Art/Characters` and `.../Art/Animations`.
2. From Mixamo, download three characters as **FBX for Unity, T-pose**, and rename them:

   | File | Who |
   |---|---|
   | `Player.fbx` | the player |
   | `Kato_Mercer.fbx` | Loopline co-founder |
   | `Noah_Bennett.fbx` | moto-taxi rider |

   Optional: `NPC_Default.fbx` is used for everyone else.
3. Download four animations as **FBX for Unity, With Skin**: `Idle.fbx`, `Walk.fbx`, `Run.fbx`, `Talk.fbx`. Tick **In Place** for Walk and Run.
4. Add one row per file to `Docs/ASSET_LICENCES.csv`. The first column is the file name. The setup command refuses files that are not listed.
5. In Unity, run **SYNTERA > Set Up Human Characters**, then press Play.

## Asset options

Prices were seen in search results in December 2026. Check the live page, and the licence, before buying.

| Need | Option | Price seen | Notes |
|---|---|---|---|
| People | Mixamo | Free | Reported as royalty-free in games; raw files must not be redistributed. Read Adobe's FAQ. |
| People, better quality | MetaHuman | Free below a revenue limit | Reported as allowed in Unity since June 2025. Heavy for a normal PC; has limits on use with AI. |
| People, custom faces | Character Creator 5 | $299 | Exports to Unity. |
| City | City Pack - Modular and Tileable | $34.95 | Listed for the Built-in pipeline this project uses. Not African in style. |
| City | African Themed Pack | $35 | Pipeline support not confirmed. |

This project uses Unity's **Built-in** render pipeline. Packs marked URP-only or HDRP-only will show up pink.

## Rules

- This repository is **public**. Downloaded art, voices and music are ignored by git on purpose. Back them up separately.
- Characters based on real people need that person's written permission.

## Check on the PC

- [ ] `tools/verify-unity-local.ps1 -BuildWindows` passes, including the new reachability tests
- [ ] CH05: after the ride you are standing beside the e-moto and can walk
- [ ] CH10: you can walk up the ramp onto the Loopline roof
- [ ] CH01: feet touch the ground, faces and shadows look right, and it runs smoothly (F9)
