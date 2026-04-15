using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewValley.GameData.Crops;
using StardewValley.Objects;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Selph.StardewMods.MachineTerrainFramework;

using SObject = StardewValley.Object;

public class SpaceCorePatcher {
  public static void ApplyPatches(Harmony harmony) {
    var cropHarvestPrefixType = AccessTools.TypeByName("SpaceCore.VanillaAssetExpansion.CropHarvestOverridePatch");

    if (cropHarvestPrefixType is not null) {
      harmony.Patch(
          original: AccessTools.Method(cropHarvestPrefixType, "Prefix"),
          transpiler: new HarmonyMethod(typeof(SpaceCorePatcher),
            nameof(SpaceCorePrefixTranspiler)));
    } else {
      ModEntry.StaticMonitor.Log("Cannot find SpaceCore's harvest prefix type to patch.", LogLevel.Warn);
    }
  }

  public static IEnumerable<CodeInstruction> SpaceCorePrefixTranspiler(IEnumerable<CodeInstruction> instructions) {
    CodeMatcher matcher = new(instructions);
    // Find the harvest count var
    matcher
      .End()
      .MatchStartBackwards(
        new CodeMatch(OpCodes.Ldfld, AccessTools.DeclaredField(typeof(CropData), nameof(CropData.ExtraHarvestChance))),
        new CodeMatch(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Math), nameof(Math.Min), new[] { typeof(double), typeof(double) })))
      .MatchStartBackwards(
        new CodeMatch(OpCodes.Ldloc_S),
        new CodeMatch(OpCodes.Ldc_I4_1),
        new CodeMatch(OpCodes.Add),
        new CodeMatch(OpCodes.Stloc_S))
      .ThrowIfNotMatch($"Could not find 1st entry point for {nameof(SpaceCorePrefixTranspiler)}");
    var harvestCountVar = matcher.Operand;
    matcher
      .Start()
      .MatchStartForward(
        new CodeMatch(OpCodes.Newobj, AccessTools.Constructor(typeof(ColoredObject), new[] { typeof(string), typeof(int), typeof(Color) })))
      .MatchStartForward(
        new CodeMatch(OpCodes.Stloc_S))
      .ThrowIfNotMatch($"Could not find 2nd entry point for {nameof(SpaceCorePrefixTranspiler)}");
    var harvestItemVar = matcher.Operand;

    // Insert RunCropHarvestedEvents after first produce creation
    matcher.Advance(1)
      .InsertAndAdvance(
        new CodeInstruction(OpCodes.Ldarg_0),
        new CodeInstruction(OpCodes.Ldloca_S, harvestItemVar),
        new CodeInstruction(OpCodes.Ldloca_S, harvestCountVar),
        new CodeInstruction(OpCodes.Ldc_I4_0),
        new CodeInstruction(OpCodes.Ldarg_S, 4),
        new CodeInstruction(OpCodes.Ldarg_S, 5),
        new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HarmonyPatcher), nameof(HarmonyPatcher.RunCropHarvestedEvents)))
    );
    // Insert RunCropHarvestedEvents after second produce creation
    matcher
      .MatchStartForward(
        new CodeMatch(OpCodes.Newobj, AccessTools.Constructor(typeof(ColoredObject), new[] { typeof(string), typeof(int), typeof(Color) })))
      .MatchStartForward(
        new CodeMatch(OpCodes.Stloc_S))
      .ThrowIfNotMatch($"Could not find 3rd entry point for {nameof(SpaceCorePrefixTranspiler)}");
    matcher.Advance(1)
      .InsertAndAdvance(
        new CodeInstruction(OpCodes.Ldarg_0),
        new CodeInstruction(OpCodes.Ldloca_S, harvestItemVar),
        new CodeInstruction(OpCodes.Ldloca_S, harvestCountVar),
        new CodeInstruction(OpCodes.Ldc_I4_1),
        new CodeInstruction(OpCodes.Ldarg_S, 4),
        new CodeInstruction(OpCodes.Ldarg_S, 5),
        new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HarmonyPatcher), nameof(HarmonyPatcher.RunCropHarvestedEvents)))
    );

    //matcher.Start()
    //  .MatchStartForward(
    //      new CodeMatch(OpCodes.Ldc_I4_1),
    //      new CodeMatch(OpCodes.Stloc_0)
    //      )
    //  .ThrowIfNotMatch($"Could not find 1st success entry point for {nameof(Crop_harvest_Transpiler)}")
    //  .InsertAndAdvance(
    //    new CodeInstruction(OpCodes.Ldarg_0),
    //    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HarmonyPatcher), nameof(HarmonyPatcher.NotifyCropExtensionHandler)))
    //    )
    //  .Advance(3)
    //  .MatchStartForward(
    //      new CodeMatch(OpCodes.Ldc_I4_1),
    //      new CodeMatch(OpCodes.Stloc_0)
    //      )
    //  .ThrowIfNotMatch($"Could not find 2nd success entry point for {nameof(Crop_harvest_Transpiler)}")
    //  .InsertAndAdvance(
    //    new CodeInstruction(OpCodes.Ldarg_0),
    //    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HarmonyPatcher), nameof(HarmonyPatcher.NotifyCropExtensionHandler)))
    //    );
    matcher.Start()
      .MatchStartForward(
          new CodeMatch(static inst => inst.opcode == OpCodes.Ldfld && inst.operand is FieldInfo fieldInfo && fieldInfo.Name == "success")
          )
      .MatchStartForward(
          new CodeMatch(OpCodes.Brfalse)
          )
      .ThrowIfNotMatch($"Could not find 1st success entry point for {nameof(SpaceCorePrefixTranspiler)}")
      .Advance(1)
      .InsertAndAdvance(
        new CodeInstruction(OpCodes.Ldarg_0),
        new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HarmonyPatcher), nameof(HarmonyPatcher.NotifyCropExtensionHandler)))
        );
    //foreach (var i in matcher.InstructionEnumeration()) {
    //  ModEntry.StaticMonitor.Log($"{i.opcode} {i.operand}", LogLevel.Alert);
    //}
    return matcher.InstructionEnumeration();
  }
}
