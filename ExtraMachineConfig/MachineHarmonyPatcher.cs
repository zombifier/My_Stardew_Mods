using System;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Extensions;
using StardewValley.Monsters;
using StardewValley.Triggers;
using StardewValley.GameData.Objects;
using StardewValley.Tools;
using StardewValley.Delegates;
using StardewValley.Internal;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.Inventories;
using StardewValley.GameData.Machines;
using StardewValley.GameData;
using StardewValley.Projectiles;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace Selph.StardewMods.ExtraMachineConfig;

using SObject = StardewValley.Object;

sealed class MachineHarmonyPatcher {

  // Keys for the CustomData map
  internal static Regex RequirementIdKeyRegex =
    new Regex(@$"{ModEntry.UniqueId}\.RequirementId\.(\d+)");
  internal static Regex RequirementTagsKeyRegex =
    new Regex(@$"{ModEntry.UniqueId}\.RequirementTags\.(\d+)");
  internal static string RequirementCountKeyPrefix = $"{ModEntry.UniqueId}.RequirementCount";
  internal static string RequirementAddPriceMultiplierKeyPrefix = $"{ModEntry.UniqueId}.RequirementAddPriceMultiplier";
  internal static string RequirementInvalidMsgKey = $"{ModEntry.UniqueId}.RequirementInvalidMsg";
  internal static string RequirementNoDuplicateKeyPrefix = $"{ModEntry.UniqueId}.RequirementNoDuplicate";
  internal static string InheritPreserveIdKey = $"{ModEntry.UniqueId}.InheritPreserveId";
  internal static string CopyColorKey = $"{ModEntry.UniqueId}.CopyColor";
  internal static string RequiredCountMaxKey = $"{ModEntry.UniqueId}.RequiredCountMax";
  internal static string RequiredCountDivisibleByKey = $"{ModEntry.UniqueId}.RequiredCountDivisibleBy";
  internal static string ExtraOutputIdsKey = $"{ModEntry.UniqueId}.ExtraOutputIds";
  internal static string OverrideInputItemIdKey = $"{ModEntry.UniqueId}.OverrideInputItemId";
  internal static string UnflavoredDisplayNameOverrideKey = $"{ModEntry.UniqueId}.UnflavoredDisplayNameOverride";
  internal static string AutomaticProduceCountKey = $"{ModEntry.UniqueId}.AutomaticProduceCount";
  internal static string InputEdibilityMultiplierKey = $"{ModEntry.UniqueId}.InputEdibilityMultiplier";
  internal static string CopyColorFromKey = $"{ModEntry.UniqueId}.CopyColorFrom";

  // Keys for machine CustomFields
  internal static string TriggerActionToRunWhenReady = $"{ModEntry.UniqueId}.TriggerActionToRunWhenReady";
  internal static string IsCustomCask = $"{ModEntry.UniqueId}.IsCustomCask";
  internal static string CaskWorksAnywhere = $"{ModEntry.UniqueId}.CaskWorksAnywhere";
  internal static string AllowMoreThanOneQualityIncrement = $"{ModEntry.UniqueId}.AllowMoreThanOneQualityIncrement";
  internal static string CaskStarLocationX = $"{ModEntry.UniqueId}.CaskStarLocationX";
  internal static string CaskStarLocationY = $"{ModEntry.UniqueId}.CaskStarLocationY";
  internal static string ReturnInput = $"{ModEntry.UniqueId}.ReturnInput";
  internal static string ReturnActualInput = $"{ModEntry.UniqueId}.ReturnActualInput";
  internal static string IsCustomSlimeIncubator = $"{ModEntry.UniqueId}.IsCustomSlimeIncubator";
  internal static string DrawLayerTexture = $"{ModEntry.UniqueId}.DrawLayerTexture";
  internal static string DrawLayerTextureIndex = $"{ModEntry.UniqueId}.DrawLayerTextureIndex";
  internal static string HatchedPrismaticJellyChance = $"{ModEntry.UniqueId}.HatchedPrismaticJellyChance";

  // ModData keys
  internal static string ExtraContextTagsKey = $"{ModEntry.UniqueId}.ExtraContextTags";
  internal static string ExtraPreserveIdKeyPrefix = $"{ModEntry.UniqueId}.ExtraPreserveId";
  internal static string ExtraColorKeyPrefix = $"{ModEntry.UniqueId}.ExtraColor";
  internal static string IsHatchedSlime = $"{ModEntry.UniqueId}.IsHatchedSlime";
  internal static string HarvestActionRun = $"{ModEntry.UniqueId}.HarvestActionRun";
  // on machines
  internal static string AutomaticProduceCountRemainingKey = $"{ModEntry.UniqueId}.AutomaticProduceCountRemaining";
  //internal static string TriggerActionToRunWhenReady = $"{ModEntry.UniqueId}.TriggerActionToRunWhenReady";

  // ModData value regexes
  internal static Regex DropInIdRegex = new Regex(@"DROP_IN_ID_(\d+)");
  internal static Regex DropInPreserveRegex = new Regex(@"DROP_IN_PRESERVE_(\d+)");
  internal static Regex InputExtraIdRegex = new Regex(@"INPUT_EXTRA_ID_(\d+)");

  // Display name macros
  internal static string ExtraPreservedDisplayNamePrefix = "%EXTRA_PRESERVED_DISPLAY_NAME";

  // CustomFields keys
  internal static string SlingshotDamage = $"{ModEntry.UniqueId}.SlingshotDamage";
  internal static string SlingshotExplosiveRadius = $"{ModEntry.UniqueId}.SlingshotExplosiveRadius";
  internal static string SlingshotExplosiveDamage = $"{ModEntry.UniqueId}.SlingshotExplosiveDamage";
  internal static string SlimeColorToHatch = $"{ModEntry.UniqueId}.SlimeColorToHatch";
  public static string DyeColorOverride = $"{ModEntry.UniqueId}.DyeColorOverride";

  // The ID of the holder item to get around the `Object` only limitation.
  internal static string HolderId = $"{ModEntry.UniqueId}.Holder";
  internal static string HolderQualifiedId = $"(O){HolderId}";

  internal static bool enableGetOutputItemSideEffect = false;
  internal static bool enableOutputMachineSideEffect = false;

  public static void ApplyPatches(Harmony harmony) {
    // Machine logic patches
    harmony.Patch(
        original: AccessTools.Method(
          typeof(MachineDataUtility),
          nameof(MachineDataUtility.GetOutputData),
          new Type[] { typeof(List<MachineItemOutput>), typeof(bool), typeof(Item),
          typeof(Farmer), typeof(GameLocation) }),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.MachineDataUtility_GetOutputData_prefix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(MachineDataUtility),
          nameof(MachineDataUtility.GetOutputItem)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.MachineDataUtility_GetOutputItem_prefix)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.MachineDataUtility_GetOutputItem_postfix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(SObject),
          nameof(SObject.PlaceInMachine)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_PlaceInMachine_Prefix)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_PlaceInMachine_Postfix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(MachineDataUtility),
          nameof(MachineDataUtility.CanApplyOutput)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.MachineDataUtility_CanApplyOutput_Postfix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(SObject),
          nameof(SObject.OutputMachine)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_OutputMachine_Prefix)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_OutputMachine_Postfix)));

    // other patches
    harmony.Patch(
        original: AccessTools.Method(typeof(Item),
          "_PopulateContextTags"),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Item_GetContextTags_postfix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(Farmer),
          nameof(Farmer.OnItemReceived)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Farmer_OnItemReceived_postfix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(Chest),
          nameof(Chest.addItem)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Chest_addItem_postfix)));

    harmony.Patch(
        original: AccessTools.Method(typeof(SObject), "loadDisplayName"),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_loadDisplayName_postfix)));

    // Slingshot patches
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Slingshot), nameof(Slingshot.canThisBeAttached), new Type[] { typeof(SObject), typeof(int) }),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Slingshot_canThisBeAttached_postfix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Slingshot), nameof(Slingshot.GetAmmoDamage)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Slingshot_GetAmmoDamage_postfix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Slingshot), nameof(Slingshot.GetAmmoCollisionBehavior)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Slingshot_GetAmmoCollisionBehavior_postfix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Slingshot), nameof(Slingshot.GetAmmoCollisionSound)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Slingshot_GetAmmoCollisionSound_postfix)));

    // Holder item patches (the draw patches are in SmokedItemHarmonyPatcher)
    harmony.Patch(
        original: AccessTools.DeclaredPropertyGetter(typeof(SObject),
          nameof(SObject.DisplayName)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_DisplayName_prefix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(SObject),
          nameof(SObject.getDescription)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_getDescription_prefix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Farmer),
          nameof(Farmer.GetItemReceiveBehavior)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Farmer_GetItemReceiveBehavior_postfix)));

    // Backport some fixes from 1.6.16
#if SDV1615
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ItemQueryResolver),
          nameof(ItemQueryResolver.ApplyItemFields),
          new Type[] { typeof(ISalable), typeof(int), typeof(int), typeof(int), typeof(string), typeof(string), typeof(string), typeof(int), typeof(bool), typeof(List<QuantityModifier>), typeof(QuantityModifier.QuantityModifierMode), typeof(List<QuantityModifier>), typeof(QuantityModifier.QuantityModifierMode), typeof(Dictionary<string, string>), typeof(ItemQueryContext), typeof(Item) }),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.ItemQueryResolver_ApplyItemFields_postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Item),
          nameof(Item.CopyFieldsFrom)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(Item_CopyFieldsFrom_Postfix)));
#endif

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(SObject),
          nameof(SObject.onReadyForHarvest)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_onReadyForHarvest_Postfix)));

    // Cask stuff
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Cask),
          nameof(Cask.IsValidCaskLocation)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Cask_IsValidCaskLocation_Postfix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(SObject),
          nameof(SObject.placementAction)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_placementAction_Prefix)));

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Cask),
          nameof(Cask.checkForMaturity)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Cask_checkForMaturity_Postfix)));

    // Return input object
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(SObject),
          nameof(SObject.performRemoveAction)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_performRemoveAction_Postfix)));

    // drawwwww
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(SObject),
          nameof(SObject.draw),
          new Type[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_draw_Postfix)));

    // buff trigger end
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Buff),
          nameof(Buff.OnRemoved)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Buff_OnRemoved_Postfix)));

    // For the "prismatic jelly drop chance" patch
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(GreenSlime),
          nameof(GreenSlime.getExtraDropItems)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.GreenSlime_getExtraDropItems_Postfix)));

    // Patch all vanilla colored object makers to support our prismatic stuff
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredAgedRoe)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredBait)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredDriedFruit)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredDriedMushroom)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredHoney)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredJelly)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredJuice)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredPickle)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredRoe)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredSmokedFish)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));
    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ObjectDataDefinition),
          nameof(ObjectDataDefinition.CreateFlavoredWine)),
        postfix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(CreateFlavoredItem_Postfix)));


    // Transpilers go here
    // Allow non-Object input (by turning them into weeds if necessary to satisfy the non-machine code branches)
    try {
      harmony.Patch(
          original: AccessTools.DeclaredMethod(typeof(SObject),
            nameof(SObject.performObjectDropInAction)),
          transpiler: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_performObjectDropInAction_transpiler)));
      harmony.Patch(
          original: AccessTools.DeclaredMethod(typeof(SObject),
            nameof(SObject.DayUpdate)),
          transpiler: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.SObject_DayUpdate_Transpiler)));
      harmony.Patch(
          original: AccessTools.DeclaredMethod(typeof(GreenSlime),
            nameof(GreenSlime.mateWith)),
          transpiler: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.GreenSlime_mateWith_Transpiler)));
      harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(Cask), nameof(Cask.draw)),
        transpiler: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Cask_draw_Transpiler)));
    }
    catch (Exception e) {
      ModEntry.StaticMonitor.Log("Error when transpiling: " + e.ToString(), LogLevel.Error);
    }

    harmony.Patch(
        original: AccessTools.DeclaredMethod(typeof(ItemContextTagManager),
          nameof(ItemContextTagManager.GetColorFromTags)),
        prefix: new HarmonyMethod(typeof(MachineHarmonyPatcher), nameof(ItemContextTagManager_GetColorFromTags_Prefix)));

  }

  // This patch:
  // * Checks for additional fuel requirements specified in the output rule's custom data, and
  // removes rules that cannot be satisfied
  private static void MachineDataUtility_GetOutputData_prefix(ref List<MachineItemOutput> outputs,
      bool useFirstValidOutput, Item inputItem, Farmer who,
      GameLocation location) {
    if (outputs == null || outputs.Count < 0) {
      return;
    }
    string? invalidMessage = null;
    IInventory inventory = SObject.autoLoadFrom ?? who?.Items ?? Game1.player.Items;
    List<MachineItemOutput> newOutputs = new List<MachineItemOutput>();
    foreach (MachineItemOutput output in outputs) {
      if (output.CustomData == null) {
        newOutputs.Add(output);
        continue;
      }
      if (ModEntry.ModApi.GetFuelsForThisRecipe(output, inputItem, inventory) is not null) {
        newOutputs.Add(output);
      } else {
        if (output.CustomData.TryGetValue(RequirementInvalidMsgKey, out var msg)) {
          invalidMessage ??= msg;
        }
      }
    }
    outputs = newOutputs;
    if (outputs.Count == 0 && invalidMessage != null && (who ?? Game1.player).IsLocalPlayer &&
        SObject.autoLoadFrom == null) {
      Game1.showRedMessage(invalidMessage);
    }
  }

  // This patch:
  // * Generates a replacement input item if that is specified
  private static void MachineDataUtility_GetOutputItem_prefix(SObject machine,
      MachineItemOutput outputData, ref Item? inputItem,
      Farmer who, bool probe) {
    if (outputData?.CustomData?.TryGetValue(OverrideInputItemIdKey, out var overrideInput) ?? false) {
      string overrideInputId = overrideInput == "NEARBY_FLOWER_QUALIFIED_ID" ?
        ItemRegistry.QualifyItemId(MachineDataUtility.GetNearbyFlowerItemId(machine) ?? null) :
        overrideInput;
      if (overrideInputId != null) {
        ItemQueryContext context = new ItemQueryContext(machine.Location, who, Game1.random, "machine '" + machine.QualifiedItemId + "' > output rules - input item replaced with ExtraMachineConfig");
        if (context.CustomFields is null) {
          context.CustomFields = new();
        }
        context.CustomFields["Tile"] = machine.TileLocation;
        context.CustomFields["Machine"] = machine;
        inputItem = ItemQueryResolver.TryResolveRandomItem(overrideInputId, context);
      } else {
        inputItem = null;
      }
    }
  }

  // This is a dirty, dirty hack to prevent an infinite loop where the machine byproducts get
  // their own global machine byproducts attached, leading to cascading calls of
  // GetOutputItems on top of GetOutputItems.
  // (Gods why did I code it like this?)
  public static bool addByproducts = true;

  static string GetExtraPreserveId(string? val, IDictionary<string, Item> usedFuels, Item? inputItem) {
    if (val is null) return "";
    // Fuel id -> flavor
    var dropInIdMatch = DropInIdRegex.Match(val);
    if (dropInIdMatch.Success) {
      string idToCheck = dropInIdMatch.Groups[1].Value;
      if (usedFuels.TryGetValue(idToCheck, out var fuelItem)) {
        return fuelItem.ItemId;
      }
    }
    // Fuel flavor -> flavor
    var dropIdPreserveMatch = DropInPreserveRegex.Match(val);
    if (dropIdPreserveMatch.Success) {
      string idToCheck = dropIdPreserveMatch.Groups[1].Value;
      if (usedFuels.TryGetValue(idToCheck, out var fuelItem)) {
        return (fuelItem as SObject)?.preservedParentSheetIndex.Value ?? "";
      }
    }
    // Input item's extra flavors -> flavor
    var inputExtraPreserveIdMatch = InputExtraIdRegex.Match(val);
    if (inputExtraPreserveIdMatch.Success) {
      string idToCheck = inputExtraPreserveIdMatch.Groups[1].Value;
      if (inputItem?.modData.TryGetValue($"{ExtraPreserveIdKeyPrefix}.{idToCheck}", out var preserveId) is true) {
        return preserveId;
      }
    }
    // TODO: Fuel's extra flavors??? This is super niche I sincerely hope no mod authors plan on using this lmao
    return "";
  }

  static string GetExtraColor(string? val, IDictionary<string, Item> usedFuels, Item? inputItem) {
    if (val is null) return "";
    // Fuel id -> flavor
    var dropInIdMatch = DropInIdRegex.Match(val);
    if (dropInIdMatch.Success) {
      string idToCheck = dropInIdMatch.Groups[1].Value;
      if (usedFuels.TryGetValue(idToCheck, out var fuelItem)) {
        return Utils.colorToStringIncludingPrismatic(fuelItem);
      }
    }
    var dropIdPreserveMatch = DropInPreserveRegex.Match(val);
    if (dropIdPreserveMatch.Success) {
      string idToCheck = dropIdPreserveMatch.Groups[1].Value;
      if (usedFuels.TryGetValue(idToCheck, out var fuelItem)) {
        var preservedIdItem = ItemRegistry.Create((fuelItem as SObject)?.preservedParentSheetIndex.Value);
        return Utils.colorToStringIncludingPrismatic(preservedIdItem);
      }
    }
    var inputExtraPreserveIdMatch = InputExtraIdRegex.Match(val);
    if (inputExtraPreserveIdMatch.Success) {
      string idToCheck = inputExtraPreserveIdMatch.Groups[1].Value;
      if (inputItem?.modData.TryGetValue($"{ExtraColorKeyPrefix}.{idToCheck}", out var color) is true) {
        return color;
      }
    }
    return Utils.colorToString(Color.White);
  }

  // This patch:
  // * Checks for additional fuel requirements specified in the output rule's custom data, and
  // removes them from inventory
  // * Checks if preserve ID is set to inherit the input item's preserve ID, and applies it
  // * Checks if a colored item should be created and apply the changes
  // * Check if more input items should be consumed
  // * Produces extra outputs and put them in a chest saved in the output item's heldObject
  // * Applies the display name override if the output is unflavored
  // * Saves extra flavor and color info if specified
  // * Set the automatic produce count, if this comes from `PlaceInMachine` and it's not set.
  private static void MachineDataUtility_GetOutputItem_postfix(ref Item __result, SObject machine,
      MachineItemOutput? outputData, Item? inputItem,
      Farmer? who, bool probe,
      ref int? overrideMinutesUntilReady) {
    if (__result == null || outputData == null) {
      return;
    }

    var resultObject = __result as SObject;
    var inputObject = inputItem as SObject;

    // Generate the extra output items and save them in a chest saved in the output item's heldObject.
    var extraOutputs = ModEntry.ModApi.GetExtraOutputs(outputData, machine.GetMachineData());
    if (extraOutputs.Count > 0 && resultObject != null) {
      var chest = new Chest(false);
      resultObject.heldObject.Value = chest;
      GameStateQueryContext context = new GameStateQueryContext(machine.Location, who, resultObject, inputItem, Game1.random);
      ItemQueryContext itemContext = new ItemQueryContext(machine.Location, who, Game1.random, "machine '" + machine.QualifiedItemId + "' > output rules - extra output items from with ExtraMachineConfig");
      foreach (var extraOutputData in extraOutputs) {
        if (!GameStateQuery.CheckConditions(extraOutputData.Condition, context)) {
          continue;
        }
        addByproducts = false;
        var item = MachineDataUtility.GetOutputItem(machine, extraOutputData, inputItem, who, false, out var _);
        addByproducts = true;
        if (item != null) {
          chest.addItem(item);
        }
      }
    }

    IInventory inventory = SObject.autoLoadFrom ?? who?.Items ?? Game1.player.Items;
    // Inherit preserve ID
    if ((outputData.PreserveId == "INHERIT" ||
          (outputData.CustomData != null &&
           outputData.CustomData.ContainsKey(InheritPreserveIdKey))) &&
        inputObject is not null &&
        inputObject.preservedParentSheetIndex.Value != "-1" &&
        resultObject != null) {
      resultObject.preservedParentSheetIndex.Value = inputObject.preservedParentSheetIndex.Value;
    }

    // Override display name if unflavored
    if (outputData.CustomData != null &&
        outputData.CustomData.TryGetValue(UnflavoredDisplayNameOverrideKey, out var unflavoredDislayNameOverride) &&
        resultObject != null &&
        (resultObject.preservedParentSheetIndex.Value == null ||
         resultObject.preservedParentSheetIndex.Value == "-1")) {
      resultObject.displayNameFormat = unflavoredDislayNameOverride;
    }

    if (outputData.CustomData == null) {
    }

    // Set the machine automatic production count
    // If a PlaceInMachine-called output rule, always refresh the count
    // otherwise only set it if it doesn't exist (to help migrate existing machines)
    // (but only if this function is called inside OutputMachine)
    if (!probe && enableOutputMachineSideEffect) {
      if (outputData.CustomData?.TryGetValue(AutomaticProduceCountKey, out var str) is true &&
          Int32.TryParse(str, out int automaticProduceCount) &&
          (enableGetOutputItemSideEffect || !machine.modData.ContainsKey(AutomaticProduceCountRemainingKey))) {
        machine.modData[AutomaticProduceCountRemainingKey] = str;
      }
      if (!outputData.CustomData?.ContainsKey(AutomaticProduceCountKey) is true) {
        machine.modData.Remove(AutomaticProduceCountRemainingKey);
      }
      if (outputData.CustomData?.TryGetValue(TriggerActionToRunWhenReady, out var action) is true) {
        machine.modData[TriggerActionToRunWhenReady] = action;
      }
    }


    // PlaceInMachine-exclusive rules below
    if (inputItem is null) return;

    // Remove extra fuel (and add their prices if specified)
    IDictionary<string, Item> usedFuels = new Dictionary<string, Item>();
    foreach (var (fuelItem, entry) in Utils.GetFuelsForThisRecipe(outputData, inputItem, inventory) ?? []) {
      if (enableGetOutputItemSideEffect && !probe) {
        fuelItem.Stack -= entry.count;
        if (fuelItem.Stack == 0) {
          inventory.RemoveButKeepEmptySlot(fuelItem);
        }
      }
      usedFuels[entry.fuelEntryId] = fuelItem;
      if (entry.priceMultiplier > 0 && resultObject is not null) {
        resultObject.Price += (int)(((fuelItem as SObject)?.Price ?? 0) * entry.priceMultiplier);
      }
    }

    int i = 1;
    // Record extra flavors if needed
    while (true) {
      string? val = Utils.getPreserveId(__result, i);
      if (val is not null) {
        var preserveId = GetExtraPreserveId(val, usedFuels, inputItem);
        __result.modData[$"{ExtraPreserveIdKeyPrefix}.{i}"] = preserveId;
        if (resultObject is not null) {
          resultObject.Name = resultObject.Name.Replace($"PRESERVE_ID_{i}", preserveId);
        }
        i++;
      } else {
        break;
      }
    }
    // Record extra colors if needed
    i = 1;
    while (true) {
      if (__result.modData.TryGetValue($"{ExtraColorKeyPrefix}.{i}", out var val)) {
        var color = GetExtraColor(val, usedFuels, inputItem);
        __result.modData[$"{ExtraColorKeyPrefix}.{i}"] = color;
        i++;
      } else {
        break;
      }
    }
    // If necessary, replace the main flavor and color
    if (resultObject is not null) {
      var newPreserveId = GetExtraPreserveId(outputData.PreserveId, usedFuels, inputItem);
      if (!string.IsNullOrEmpty(newPreserveId)) {
        resultObject.preservedParentSheetIndex.Value = newPreserveId;
      }
      if (outputData.CustomData?.TryGetValue(CopyColorFromKey, out var val) is true) {
        var newColor = GetExtraColor(val, usedFuels, inputItem);
        if (newColor == SmokedItemHarmonyPatcher.PrismaticExtraColor
            && ColoredObject.TrySetColor(resultObject, Color.White, out var coloredItem)) {
          // Copy chest since it isn't done automatically
          coloredItem.heldObject.Value = resultObject.heldObject.Value;
          __result = coloredItem;
          resultObject = coloredItem;
          resultObject.modData[ExtraContextTagsKey] = __result.modData.GetValueOrDefault(ExtraContextTagsKey, "") + "," + SmokedItemHarmonyPatcher.DrawPrismaticLayerTag;
          resultObject.MarkContextTagsDirty();
        } else if (ColoredObject.TrySetColor(resultObject, Utils.stringToColor(newColor) ?? Color.White, out var coloredItem2)) {
          // Copy chest since it isn't done automatically
          coloredItem2.heldObject.Value = resultObject.heldObject.Value;
          __result = coloredItem2;
          resultObject = coloredItem2;
        }
      }
    }

    // Color the item (mostly  deprecated - the prismatic branch is to workaround the issue of the
    // output not being a ColoredObject)
    if (resultObject is not null
        && (outputData.CustomData?.ContainsKey(CopyColorKey) is true
          || (Utils.IsPrismatic(inputItem) && outputData.CopyColor))) {
      ColoredObject newColoredObject;
      if (__result is ColoredObject coloredObject) {
        newColoredObject = coloredObject;
      } else {
        newColoredObject = new ColoredObject(
            __result.ItemId,
            __result.Stack,
            Color.White
            );
        ModEntry.Helper.Reflection.GetMethod(newColoredObject, "GetOneCopyFrom").Invoke(__result);
        newColoredObject.Stack = __result.Stack;
        newColoredObject.heldObject.Value = resultObject.heldObject.Value;
      }
      var color = Utils.IsPrismatic(inputItem) ? Color.White : TailoringMenu.GetDyeColor(inputItem);
      if (color != null) {
        newColoredObject.color.Value = (Color)color;
        __result = newColoredObject;
        resultObject = __result as SObject;
      }
    }

    // Consume extra input items and replace output stack count
    if (enableGetOutputItemSideEffect && !probe) {
      if (outputData.CustomData?.ContainsKey(RequiredCountMaxKey) is true &&
          Int32.TryParse(outputData.CustomData[RequiredCountMaxKey], out int requiredCountMax) &&
          MachineDataUtility.TryGetMachineOutputRule(machine, machine.GetMachineData(), MachineOutputTrigger.ItemPlacedInMachine, inputItem, who, machine.Location, out var _, out var triggerRule, out var _, out var _)) {
        int requiredCountMin = triggerRule.RequiredCount;
        if (requiredCountMax < requiredCountMin) {
          ModEntry.StaticMonitor.Log($"Warning: RequiredCountMax value ({requiredCountMax}) smaller than TriggerCount ({requiredCountMin}) for rule {outputData.Id}, ignoring.", LogLevel.Warn);
        } else {
          int baseOutputStack = Math.Min(inputItem.Stack, requiredCountMax);
          if (outputData.CustomData.ContainsKey(RequiredCountDivisibleByKey) &&
              Int32.TryParse(outputData.CustomData[RequiredCountDivisibleByKey], out int requiredCountDivisor)) {
            baseOutputStack -= baseOutputStack % requiredCountDivisor;
            baseOutputStack = Math.Max(triggerRule.RequiredCount, baseOutputStack);
          }
          __result.Stack = (int)Utility.ApplyQuantityModifiers(baseOutputStack, outputData.StackModifiers, outputData.StackModifierMode, machine.Location, who, __result, inputItem);
          SObject.ConsumeInventoryItem(who, inputItem, baseOutputStack - requiredCountMin);
        }
      }
    }

    if (resultObject is not null && inputObject is not null &&
        outputData.CustomData?.TryGetValue(InputEdibilityMultiplierKey, out var inputEdiblityMultiplierStr) is true &&
        Double.TryParse(inputEdiblityMultiplierStr, out var inputEdibilityMultiplier)) {
      resultObject.Edibility = (int)(inputObject.Edibility * inputEdibilityMultiplier);
    }

    // If input item is prismatic, enable the output item's prismatic layer
    if ((outputData.CustomData?.ContainsKey(CopyColorKey) is true || outputData.CopyColor)
         && Utils.IsPrismatic(inputItem)) {
      __result.modData[ExtraContextTagsKey] = __result.modData.GetValueOrDefault(ExtraContextTagsKey, "") + "," + SmokedItemHarmonyPatcher.DrawPrismaticLayerTag;
      __result.MarkContextTagsDirty();
    }
  }

  private static void Item_GetContextTags_postfix(Item __instance, ref HashSet<string> tags) {
    if (__instance.modData.TryGetValue(ExtraContextTagsKey, out string contextTags)) {
      tags.UnionWith(contextTags.Split(","));
    }
    // Some extra helper tags
    //if (__instance is SObject obj && obj.preservedParentSheetIndex.Value is null) {
    //  tags.Add("no_preserve_parent_sheet_index");
    //}
    int i = 1;
    while (true) {
      var extraPreserveId = Utils.getPreserveId(__instance, i);
      if (extraPreserveId is not null) {
        tags.Add($"extra_preserve_sheet_index_{i}_{ItemContextTagManager.SanitizeContextTag(extraPreserveId)}");
        i++;
      } else {
        break;
      }
    }
  }

  private static void Farmer_OnItemReceived_postfix(Farmer __instance, Item item, int countAdded, Item mergedIntoStack, bool hideHudNotification = false) {
    if (item.QualifiedItemId == HolderQualifiedId) {
      __instance.removeItemFromInventory(item);
    }
    if (item is SObject obj && obj.heldObject.Value is Chest chest) {
      __instance.addItemsByMenuIfNecessary(new List<Item>(chest.Items));
      obj.heldObject.Value = null;
    }
  }

  public static void Chest_addItem_postfix(Chest __instance, Item __result, Item item) {
    if (item.QualifiedItemId == HolderQualifiedId) {
      __instance.Items.Remove(item);
    }
    if (__result != null || item is not SObject { heldObject.Value: Chest chest } obj) return;
    foreach (var extraItem in chest.Items) {
      var leftoverItem = __instance.addItem(extraItem);
      if (leftoverItem != null) {
        Game1.createItemDebris(leftoverItem, __instance.TileLocation * 64f, -1, __instance.Location);
      }
    }
    obj.heldObject.Value = null;
  }

  // These two patches ensure GetOutputItem only performs side effects (ie removing items from
  // inventory for additional fuels) if it's called within the context of PlaceInMachine,
  // allowing GetOutputItem to be callable anywhere without ill effects.
  public static void SObject_PlaceInMachine_Prefix(MachineData machineData, Item inputItem, bool probe, Farmer who, bool showMessages = true, bool playSounds = true) {
    if (!probe) enableGetOutputItemSideEffect = true;
  }

  public static void SObject_PlaceInMachine_Postfix(MachineData machineData, Item inputItem, bool probe, Farmer who, bool showMessages = true, bool playSounds = true) {
    enableGetOutputItemSideEffect = false;
  }

  // If a machine ran out of automatic producing count, return false.
  public static void MachineDataUtility_CanApplyOutput_Postfix(ref bool __result, SObject machine, MachineOutputRule rule, MachineOutputTrigger trigger, Item inputItem, Farmer who, GameLocation location, ref MachineOutputTriggerRule triggerRule, ref bool matchesExceptCount) {
    if (trigger == MachineOutputTrigger.OutputCollected &&
        machine.modData.TryGetValue(AutomaticProduceCountRemainingKey, out var str) &&
        Int32.TryParse(str, out var automaticProduceCountRemaining) &&
        automaticProduceCountRemaining <= 0) {
      __result = false;
    }
  }

  public static void SObject_OutputMachine_Prefix(SObject __instance, MachineData machine, MachineOutputRule outputRule, Item inputItem, Farmer who, GameLocation location, bool probe, bool heldObjectOnly = false) {
    if (!probe) enableOutputMachineSideEffect = true;
  }
  public static void SObject_OutputMachine_Postfix(bool __result, SObject __instance, MachineData machine, MachineOutputRule outputRule, Item inputItem, Farmer who, GameLocation location, bool probe, bool heldObjectOnly = false) {
    enableOutputMachineSideEffect = false;
    if (!probe && __result &&
        __instance.modData.TryGetValue(AutomaticProduceCountRemainingKey, out var str) &&
        Int32.TryParse(str, out var automaticProduceCountRemaining)) {
      __instance.modData[AutomaticProduceCountRemainingKey] = (automaticProduceCountRemaining - 1).ToString();
    }
  }

  public static void SObject_loadDisplayName_postfix(ref string __result, SObject __instance) {
    try {
      __result =
        Game1.content.LoadStringReturnNullIfNotFound($"Strings/Objects:{ModEntry.UniqueId}_FlavorNameOverride_{__instance.QualifiedItemId}/{__instance.GetPreservedItemId() ?? "0"}")
        ?? __result;
    }
    catch (ContentLoadException) {
      ModEntry.StaticMonitor.Log("Strings/Objects doesn't exist???", LogLevel.Error);
    }
    catch (InvalidCastException) {
      ModEntry.StaticMonitor.Log("Strings/Objects is the wrong type???", LogLevel.Error);
    }
    int i = 1;
    while (true) {
      var val = Utils.getPreserveId(__instance, i);
      if (val is not null) {
        string preserveDisplayName = (ItemRegistry.GetData("(O)" + val)?.DisplayName ?? "");
        __result = __result.Replace($"{ExtraPreservedDisplayNamePrefix}_{i}", preserveDisplayName);
        i++;
      } else {
        break;
      }
    }
  }

  public static void Slingshot_canThisBeAttached_postfix(ref bool __result, SObject o, int slot) {
    if (!__result &&
        ItemRegistry.GetDataOrErrorItem(o.QualifiedItemId).RawData is ObjectData objectData &&
        (objectData.CustomFields?.ContainsKey(SlingshotDamage) ?? false)) {
      __result = true;
    }
  }

  public static void Slingshot_GetAmmoDamage_postfix(ref int __result, SObject? ammunition) {
    if (ammunition is not null && ItemRegistry.GetDataOrErrorItem(ammunition.QualifiedItemId).RawData is ObjectData objectData &&
        (objectData.CustomFields?.TryGetValue(SlingshotDamage, out var slingshotDamageStr) ?? false) &&
        Int32.TryParse(slingshotDamageStr, out var slingshotDamage)) {
      __result = slingshotDamage;
    }
  }

  public static void Slingshot_GetAmmoCollisionSound_postfix(ref string __result, SObject? ammunition) {
    if (ammunition is not null && ItemRegistry.GetDataOrErrorItem(ammunition.QualifiedItemId).RawData is ObjectData objectData &&
        (objectData.CustomFields?.ContainsKey(SlingshotDamage) ?? false)) {
      __result = (objectData.CustomFields?.ContainsKey(SlingshotExplosiveRadius) ?? false) ?
        "explosion" :
        "hammer";
    }
  }

  public static void Slingshot_GetAmmoCollisionBehavior_postfix(ref BasicProjectile.onCollisionBehavior? __result, SObject? ammunition) {
    if (ammunition is not null && __result is null && ItemRegistry.GetDataOrErrorItem(ammunition.QualifiedItemId).RawData is ObjectData objectData &&
        (objectData.CustomFields?.TryGetValue(SlingshotExplosiveRadius, out var slingshotExplosiveRadiusStr) ?? false) &&
        (objectData.CustomFields?.TryGetValue(SlingshotExplosiveDamage, out var slingshotExplosiveDamageStr) ?? false) &&
        Int32.TryParse(slingshotExplosiveRadiusStr, out var slingshotExplosiveRadius) &&
        Int32.TryParse(slingshotExplosiveDamageStr, out var slingshotExplosiveDamage)) {
      __result = (GameLocation location, int x, int y, Character who) => {
        location.explode(new Vector2(x / 64, y / 64), slingshotExplosiveRadius, who as Farmer, damage_amount: slingshotExplosiveDamage);
      };
    }
  }

  public static bool SObject_DisplayName_prefix(SObject __instance, ref string __result) {
    var item = Utils.GetActualItemForHolder(__instance);
    if (item is not null) {
      __result = item.DisplayName;
      return false;
    }
    return true;
  }

  public static bool SObject_getDescription_prefix(SObject __instance, ref string __result) {
    var item = Utils.GetActualItemForHolder(__instance);
    if (item is not null) {
      __result = item.getDescription();
      return false;
    }
    return true;
  }

  public static void Farmer_GetItemReceiveBehavior_postfix(Item item, ref bool needsInventorySpace, ref bool showNotification) {
    if (item.QualifiedItemId == HolderQualifiedId) {
      showNotification = false;
      if (item is SObject obj &&
          (obj.heldObject.Value is null || (obj.heldObject.Value is Chest chest && chest.Items.Count == 0))) {
        needsInventorySpace = false;
      }
    }
  }
#if SDV1615
  public static void ItemQueryResolver_ApplyItemFields_postfix(ref ISalable __result, ISalable item, int minStackSize, int maxStackSize, int toolUpgradeLevel, string objectInternalName, string objectDisplayName, string objectColor, int quality, bool isRecipe, List<QuantityModifier> stackSizeModifiers, QuantityModifier.QuantityModifierMode stackSizeModifierMode, List<QuantityModifier> qualityModifiers, QuantityModifier.QuantityModifierMode qualityModifierMode, Dictionary<string, string> modData, ItemQueryContext context, Item? inputItem = null) {
    if (__result is Clothing clothing && !string.IsNullOrWhiteSpace(objectColor)) {
      Color? color = Utility.StringToColor(objectColor);
      if (color is not null) {
        clothing.Dye((Color)color);
      }
    }
  }
#endif

  static Item MakeWeeds(SObject? obj) {
    return obj ?? ItemRegistry.Create("(O)0");
  }

  public static IEnumerable<CodeInstruction> SObject_performObjectDropInAction_transpiler(IEnumerable<CodeInstruction> instructions) {
    CodeMatcher matcher = new(instructions);
    // Old: if (!(dropInItem is Object @object)) return false;
    // New: if (!(dropInItem is Object @object)) @object = MakeWeeds();
    matcher.MatchEndForward(
        new CodeMatch(OpCodes.Ldarg_1),
        new CodeMatch(OpCodes.Isinst, typeof(SObject)),
        new CodeMatch(OpCodes.Stloc_0))
      //        new CodeMatch(OpCodes.Ldloc_0),
      //        new CodeMatch(OpCodes.Brtrue_S),
      //        new CodeMatch(OpCodes.Ldc_I4_0),
      //        new CodeMatch(OpCodes.Ret))
      .ThrowIfNotMatch($"Could not find entry point for {nameof(SObject_performObjectDropInAction_transpiler)}")
      .Advance(1)
      .InsertAndAdvance(
        new CodeInstruction(OpCodes.Ldloc_0),
        new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.MakeWeeds))),
        new CodeInstruction(OpCodes.Stloc_0)
          );
    return matcher.InstructionEnumeration();
  }

  static bool HaventRunHarvestAction(SObject machine) {
    return machine.heldObject.Value?.modData.ContainsKey(HarvestActionRun) is true;
  }

  static void SObject_onReadyForHarvest_Postfix(SObject __instance, ref MachineEffects ____machineAnimation, ref bool ____machineAnimationLoop, ref int ____machineAnimationIndex, ref int ____machineAnimationFrame, ref int ____machineAnimationInterval) {
    if (__instance.GetMachineData()?.CustomFields?.TryGetValue(TriggerActionToRunWhenReady, out var action) ?? false
        && !HaventRunHarvestAction(__instance)) {
      if (!TriggerActionManager.TryRunAction(action, out string error, out Exception ex)) {
        ModEntry.StaticMonitor.Log($"Failed running action '{action}' after machine is ready: {error} (exception: {ex})",
            LogLevel.Warn);
      }
      __instance.heldObject.Value?.modData.Add(HarvestActionRun, "true");
    }
    if (__instance.modData.TryGetValue(TriggerActionToRunWhenReady, out var action2)) {
      if (!TriggerActionManager.TryRunAction(action2, out string error, out Exception ex)) {
        ModEntry.StaticMonitor.Log($"Failed running action '{action2}' after machine is ready: {error} (exception: {ex})",
            LogLevel.Warn);
      }
      __instance.modData.Remove(TriggerActionToRunWhenReady);
    }
    // Slime incubator stuff
    if (__instance.GetMachineData()?.CustomFields?.ContainsKey(IsCustomSlimeIncubator) ?? false) {
      var location = __instance.Location;
      if (location.canSlimeHatchHere()) {
        GreenSlime? greenSlime = null;
        Vector2 position = new Vector2((int)__instance.TileLocation.X, (int)__instance.TileLocation.Y + 1) * 64f;
        switch (__instance.heldObject.Value?.QualifiedItemId) {
          case "(O)680":
            greenSlime = new GreenSlime(position, 0);
            break;
          case "(O)413":
            greenSlime = new GreenSlime(position, 40);
            break;
          case "(O)437":
            greenSlime = new GreenSlime(position, 80);
            break;
          case "(O)439":
            greenSlime = new GreenSlime(position, 121);
            break;
          case "(O)857":
            greenSlime = new GreenSlime(position, 121);
            greenSlime.makeTigerSlime();
            break;
          default:
            Utils.MakeSlime(__instance, position, ref greenSlime);
            break;
        }
        if (greenSlime != null) {
          Game1.showGlobalMessage(greenSlime.cute.Value ? Game1.content.LoadString("Strings\\StringsFromCSFiles:Object.cs.12689") : Game1.content.LoadString("Strings\\StringsFromCSFiles:Object.cs.12691"));
          Vector2 vector = Utility.recursiveFindOpenTileForCharacter(greenSlime, location, __instance.TileLocation + new Vector2(0f, 1f), 10, allowOffMap: false);
          greenSlime.setTilePosition((int)vector.X, (int)vector.Y);
          location.characters.Add(greenSlime);
          __instance.ResetParentSheetIndex();
          __instance.heldObject.Value = null;
          __instance.MinutesUntilReady = -1;
        }
      } else {
        __instance.MinutesUntilReady = Utility.CalculateMinutesUntilMorning(Game1.timeOfDay);
        __instance.readyForHarvest.Value = false;
      }
    }
    // ready effects stuff
    if (ModEntry.extraMachineDataAssetHandler.data.TryGetValue(__instance.QualifiedItemId, out var extraMachineData)) {
      foreach (ReadyEffects readyEffects in extraMachineData.ReadyEffects) {
        if (__instance.PlayMachineEffect(readyEffects, true)) {
          ____machineAnimation = readyEffects;
          ____machineAnimationLoop = false;
          ____machineAnimationIndex = 0;
          ____machineAnimationFrame = -1;
          ____machineAnimationInterval = 0;
          if (readyEffects.IncrementMachineParentSheetIndex > 0) {
            __instance.ResetParentSheetIndex();
            __instance.ParentSheetIndex += readyEffects.IncrementMachineParentSheetIndex;
          }
          break;
        }
      }
    }
  }

  static void Cask_IsValidCaskLocation_Postfix(Cask __instance, ref bool __result) {
    if (__instance.GetMachineData()?.CustomFields?.ContainsKey(CaskWorksAnywhere) ?? false) {
      __result = true;
    }
  }

  static bool SObject_placementAction_Prefix(SObject __instance, ref bool __result, GameLocation location, int x, int y, Farmer? who = null) {
    if (__instance.GetMachineData()?.CustomFields?.ContainsKey(IsCustomCask) ?? false) {
      Vector2 vector = new Vector2(x / 64, y / 64);
      var itemId = __instance.ItemId;
      var cask = new Cask(vector);
      cask.ItemId = itemId;
      if (Game1.bigCraftableData.TryGetValue(itemId, out var value)) {
        cask.name = value.Name ?? ItemRegistry.GetDataOrErrorItem($"(BC){itemId}").InternalName;
        cask.Price = value.Price;
        cask.Type = "Crafting";
        cask.Category = -9;
        cask.setOutdoors.Value = value.CanBePlacedOutdoors;
        cask.setIndoors.Value = value.CanBePlacedIndoors;
        cask.Fragility = value.Fragility;
        cask.isLamp.Value = value.IsLamp;
      }
      cask.ResetParentSheetIndex();
      location.objects.Add(vector, cask);
      location.playSound("hammer");
      __result = true;
      return false;
    }
    return true;
  }

  public static void Cask_checkForMaturity_Postfix(Cask __instance) {
    if (__instance.GetMachineData()?.CustomFields?.ContainsKey(AllowMoreThanOneQualityIncrement) ?? false) {
      var produce = __instance.heldObject.Value;
      while (__instance.daysToMature.Value <= __instance.GetDaysForQuality(__instance.GetNextQuality(produce.Quality))) {
        __instance.heldObject.Value.Quality = __instance.GetNextQuality(produce.Quality);
        if (produce.Quality == 4) {
          __instance.MinutesUntilReady = 1;
          return;
        }
      }
    }
  }

  static IEnumerable<CodeInstruction> Cask_draw_Transpiler(IEnumerable<CodeInstruction> instructions) {
    CodeMatcher matcher = new(instructions);

    matcher.MatchEndForward(
        new CodeMatch(OpCodes.Ldc_I4_0),
        new CodeMatch(OpCodes.Cgt),
        new CodeMatch(OpCodes.Brfalse))
      .ThrowIfNotMatch($"Could not find entry point for {nameof(Cask_draw_Transpiler)}");

    object jumpToEnd = matcher.Operand;

    matcher.Advance(1)
      .Insert(
        new CodeInstruction(OpCodes.Ldarg_0),
        new CodeInstruction(OpCodes.Ldarg_1),
        new CodeInstruction(OpCodes.Ldarg_2),
        new CodeInstruction(OpCodes.Ldarg_3),
        new CodeInstruction(OpCodes.Ldarg_S, 4),
        new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.Cask_draw_star_location_method))),
        new CodeInstruction(OpCodes.Brtrue_S, jumpToEnd)
        );

    return matcher.InstructionEnumeration();
  }

  public static bool Cask_draw_star_location_method(Cask instance, SpriteBatch spriteBatch, int x, int y, float alpha = 1f) {
    if ((instance.GetMachineData()?.CustomFields?.ContainsKey(CaskStarLocationX) ?? false) && (instance.GetMachineData()?.CustomFields?.ContainsKey(CaskStarLocationY) ?? false)) {
      int locationX = int.Parse(instance.GetMachineData().CustomFields[CaskStarLocationX]);
      int locationY = int.Parse(instance.GetMachineData().CustomFields[CaskStarLocationY]);

      Vector2 scaleFactor = ((instance.MinutesUntilReady > 0) ? new Vector2(Math.Abs(instance.scale.X - 5f), Math.Abs(instance.scale.Y - 5f)) : Vector2.Zero) * 4f;
      Vector2 position = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64, y * 64 - 64));
      Rectangle destination = new Rectangle((int)(position.X + (locationX * 4) - scaleFactor.X / 2f) + ((instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0), (int)(position.Y + (locationY * 4) - scaleFactor.Y / 2f) + ((instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0), (int)(16f + scaleFactor.X), (int)(16f + scaleFactor.Y / 2f));
      spriteBatch.Draw(Game1.mouseCursors, destination, (instance.heldObject.Value.Quality < 4) ? new Rectangle(338 + (instance.heldObject.Value.Quality - 1) * 8, 400, 8, 8) : new Rectangle(346, 392, 8, 8), Color.White * 0.95f, 0f, Vector2.Zero, SpriteEffects.None, (float)((y + 1) * 64) / 10000f);

      return true;
    }

    return false;
  }

  public static void SObject_performRemoveAction_Postfix(SObject __instance) {
    if (__instance.heldObject.Value is not null &&
        !__instance.readyForHarvest.Value) {
      if (__instance.GetMachineData()?.CustomFields?.ContainsKey(ReturnInput) ?? false) {
        __instance.Location.debris.Add(new Debris(__instance.heldObject.Value, __instance.TileLocation * 64f + new Vector2(32f, 32f)));
      }
      if ((__instance.GetMachineData()?.CustomFields?.ContainsKey(ReturnActualInput) ?? false)
          && __instance.lastInputItem.Value is not null && __instance.lastOutputRuleId.Value is not null) {
        MachineData machineData = __instance.GetMachineData();
        MachineOutputRule? machineOutputRule = machineData.OutputRules?.FirstOrDefault((MachineOutputRule p) => p.Id == __instance.lastOutputRuleId.Value);
        if (machineOutputRule != null) {
          foreach (var trigger in machineOutputRule.Triggers) {
            if (trigger.Trigger.HasFlag(MachineOutputTrigger.ItemPlacedInMachine)
                && (trigger.RequiredItemId == null || ItemRegistry.HasItemId(__instance.lastInputItem.Value, trigger.RequiredItemId))
                && (trigger.RequiredTags == null || trigger.RequiredTags.Count == 0 || ItemContextTagManager.DoAllTagsMatch(trigger.RequiredTags, __instance.lastInputItem.Value.GetContextTags()))) {
              var drop = __instance.lastInputItem.Value.getOne();
              drop.Stack = trigger.RequiredCount;
              __instance.Location.debris.Add(new Debris(drop, __instance.TileLocation * 64f + new Vector2(32f, 32f)));
              return;
            }
          }
        }
      }
    }
  }
  public static void SObject_draw_Postfix(SObject __instance, SpriteBatch spriteBatch, int x, int y, float alpha, int ____machineAnimationFrame, MachineEffects ____machineAnimation) {
    if (__instance.isTemporarilyInvisible || !__instance.bigCraftable.Value || __instance.heldObject.Value is null) return;
    if ((__instance.GetMachineData()?.CustomFields?.TryGetValue(DrawLayerTexture, out var drawLayerTexture) ?? false)) {
      int drawLayerTextureIndex = 0;
      if (!(__instance.GetMachineData()?.CustomFields?.TryGetValue(DrawLayerTextureIndex, out var drawLayerTextureIndexStr) ?? false) ||
          !Int32.TryParse(drawLayerTextureIndexStr, out drawLayerTextureIndex)) {
        drawLayerTextureIndex = 0;
      }
      var offset = __instance.ParentSheetIndex - ItemRegistry.GetDataOrErrorItem(__instance.QualifiedItemId).SpriteIndex;
      var color = (Utils.IsPrismatic(__instance.heldObject.Value) ? Utility.GetPrismaticColor() : TailoringMenu.GetDyeColor(__instance.heldObject.Value)) ?? Color.White;
      int animationOffset = 0;
      if (__instance.showNextIndex.Value) {
        animationOffset = 1;
      }
      if (____machineAnimationFrame >= 0 && ____machineAnimation != null) {
        animationOffset = ____machineAnimationFrame;
      }
      Vector2 vector = __instance.getScale();
      vector *= 4f;
      Vector2 vector2 = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64, y * 64 - 64));
      Rectangle destinationRectangle = new Microsoft.Xna.Framework.Rectangle((int)(vector2.X - vector.X / 2f) + ((__instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0), (int)(vector2.Y - vector.Y / 2f) + ((__instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0), (int)(64f + vector.X), (int)(128f + vector.Y / 2f));
      Texture2D texture = GetTexture(drawLayerTexture);
      float layer = Math.Max(0f, (float)((y + 1) * 64 - 24) / 10000f) + (float)x * 1E-05f + 1E-06f;
      spriteBatch.Draw(
          texture,
          destinationRectangle,
          SObject.getSourceRectForBigCraftable(texture, drawLayerTextureIndex + animationOffset + offset), color * alpha, 0f, Vector2.Zero, SpriteEffects.None, layer);
    }
  }

  static Dictionary<string, Texture2D> textures = new();
  static Texture2D GetTexture(string name) {
    if (textures.TryGetValue(name, out var texture)) {
      return texture;
    }
    try {
      textures[name] = Game1.content.Load<Texture2D>(name);
      return textures[name];
    }
    catch (Exception e) {
      ModEntry.StaticMonitor.Log($"Error loading texture {name}: {e.ToString()}", LogLevel.Error);
      return Game1.bigCraftableSpriteSheet;
    }
  }

  public static void Buff_OnRemoved_Postfix(Buff __instance) {
    var targetItem = ItemRegistry.Create("(O)0");
    targetItem.modData[$"{ModEntry.UniqueId}_BuffName"] = __instance.source ?? "";
    targetItem.modData[$"{ModEntry.UniqueId}_BuffId"] = __instance.id ?? "";
    TriggerActionManager.Raise($"{ModEntry.UniqueId}_BuffRemoved", targetItem: targetItem);
  }

  public static IEnumerable<CodeInstruction> SObject_DayUpdate_Transpiler(IEnumerable<CodeInstruction> instructions) {
    CodeMatcher matcher = new(instructions);
    // Old: case "(O)857": whatevs
    // New: our code
    matcher
      .End()
      .MatchStartBackwards(
          new CodeMatch(OpCodes.Ldloc_S),
          new CodeMatch(OpCodes.Ldc_I4_0),
          new CodeMatch(OpCodes.Newobj, AccessTools.Constructor(typeof(GreenSlime), new[] { typeof(Vector2), typeof(int) })),
          new CodeMatch(OpCodes.Stloc_S)
          )
      .ThrowIfNotMatch($"Could not find entry point 1 for {nameof(SObject_DayUpdate_Transpiler)}");
    var positionVar = matcher.Operand;
    matcher.Advance(3);
    var greenSlimeVar = matcher.Operand;
    matcher
      .MatchEndBackwards(
          new CodeMatch(OpCodes.Ldloc_S),
          new CodeMatch(OpCodes.Ldstr, "(O)857"),
          new CodeMatch(OpCodes.Call),
          new CodeMatch(OpCodes.Brtrue_S),
          new CodeMatch(OpCodes.Br_S))
      .ThrowIfNotMatch($"Could not find entry point 2 for {nameof(SObject_DayUpdate_Transpiler)}")
      .InsertAndAdvance(
          new CodeInstruction(OpCodes.Ldarg_0),
          new CodeInstruction(OpCodes.Ldloc_S, positionVar),
          new CodeInstruction(OpCodes.Ldloca_S, greenSlimeVar),
          new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Utils), nameof(Utils.MakeSlime)))
          );
    return matcher.InstructionEnumeration();
  }

  public static IEnumerable<CodeInstruction> GreenSlime_mateWith_Transpiler(IEnumerable<CodeInstruction> instructions) {
    CodeMatcher matcher = new(instructions);
    // Just insert our own stuff near the end of the function, before doneMating
    // The babby slime is local var 0
    matcher
      .End()
      .MatchStartBackwards(
          new CodeMatch(OpCodes.Ldarg_1),
          new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(GreenSlime), nameof(GreenSlime.doneMating)))
          )
      .ThrowIfNotMatch($"Could not find entry point 1 for {nameof(GreenSlime_mateWith_Transpiler)}")
      .InsertAndAdvance(
          new CodeInstruction(OpCodes.Ldloc_0),
          new CodeInstruction(OpCodes.Ldarg_0),
          new CodeInstruction(OpCodes.Ldarg_1),
          new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(MachineHarmonyPatcher), nameof(MachineHarmonyPatcher.MaybeMakePrismatic)))
          );
    return matcher.InstructionEnumeration();
  }

  static void MaybeMakePrismatic(GreenSlime? child, GreenSlime parent1, GreenSlime parent2) {
    if (child is null) return;
    int prismaticCount = 0;
    if (parent1.prismatic.Value) prismaticCount++;
    if (parent2.prismatic.Value) prismaticCount++;
    if (prismaticCount >= 2 ||
        (prismaticCount == 1 && Game1.random.NextBool(0.5))) {
      child.makePrismatic();
      child.modData[MachineHarmonyPatcher.IsHatchedSlime] = "";
    }
  }

  static double GetPrismaticJellyFromHatchedSlimesChance() {
    return
      DataLoader.Machines(Game1.content).TryGetValue("(BC)156", out var slimeIncubatorEntry)
      && (slimeIncubatorEntry.CustomFields?.TryGetValue(HatchedPrismaticJellyChance, out var chanceStr) ?? false)
      && Double.TryParse(chanceStr, out var chance)
      ? chance : 1.0;

  }

  static void GreenSlime_getExtraDropItems_Postfix(GreenSlime __instance, List<Item> __result) {
    if (__instance.prismatic.Value && __instance.modData.ContainsKey(IsHatchedSlime) &&
        !Game1.random.NextBool(GetPrismaticJellyFromHatchedSlimesChance())) {
      __result.RemoveWhere(item => item.QualifiedItemId == "(O)876");
    }
  }

  static bool ItemContextTagManager_GetColorFromTags_Prefix(Item item, ref Color? __result) {
    var color = ModEntry.ModApi.GetColorOverride(item.ItemId);
    if (color is not null) {
      __result = color;
      return false;
    }
    return true;
  }

  static void Item_CopyFieldsFrom_Postfix(Item __instance, Item source) {
    __instance.Stack = source.Stack;
  }

  static void CreateFlavoredItem_Postfix(SObject? ingredient, ref SObject __result) {
    if (ingredient is not null && __result is ColoredObject && Utils.IsPrismatic(ingredient)) {
      __result.modData[ExtraContextTagsKey] = __result.modData.GetValueOrDefault(ExtraContextTagsKey, "") + "," + SmokedItemHarmonyPatcher.DrawPrismaticLayerTag;
    }
  }
}
