# Building HipRules.dll

All `.cs` files in this folder, compiled together as a C# library.

References from `Nuclear Option/NuclearOption_Data/Managed`: `mscorlib`, `netstandard`, `System`, `System.Core`, `Assembly-CSharp`, `UnityEngine`, `UnityEngine.CoreModule`, `UnityEngine.PhysicsModule`, `UnityEngine.AudioModule`, `UnityEngine.ParticleSystemModule`, `UnityEngine.UI`, `UnityEngine.UIModule`, `UnityEngine.TextRenderingModule`, `Unity.TextMeshPro`, `Mirage`.

References from `BepInEx/core`: `BepInEx`, `0Harmony`.

What it does is listed at the top of `HipRules.cs`.

Junkyard Classics and SAH-8 Tur use the same HipRules.dll. With both mods installed the game loads it once.
