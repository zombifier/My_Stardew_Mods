using System;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using System.Collections.Generic;

using SObject = StardewValley.Object;

namespace Selph.StardewMods.MachineTerrainFramework;

public class MachineTerrainFrameworkApi : IMachineTerrainFrameworkApi {
  public event Action<ICropHarvestedEvent>? CropHarvested;

  internal void RunCropHarvestedEvents(Crop crop, ref Item produce, ref int count, bool isExtraDrops, JunimoHarvester? junimo, bool isForcedScytheHarvest) {
    if (CropHarvested is null) return;
    var ev = new CropHarvestedEvent(crop, produce, count, isExtraDrops, junimo, isForcedScytheHarvest);
    foreach (Action<ICropHarvestedEvent> del in CropHarvested.GetInvocationList()) {
      try {
        del.Invoke(ev);
      }
      catch (Exception e) {
        ModEntry.StaticMonitor.Log("Error processing CropHarvestedEvent: " + e.ToString(), LogLevel.Error);
      }
    }
    produce = ev.produce ?? produce;
    count = Math.Max(1, ev.count);
    return;
  }
  public List<Item> GetCropHarvestItems(Crop crop) {
    List<Item> items = new();
    var data = crop.GetData();
    if (data is null) return items;
    Item? item = null;
    if (crop.isWildSeedCrop()) {
      item = ItemRegistry.Create<SObject>(crop.replaceWithObjectOnFullGrown.Value ?? crop.getRandomWildCropForSeason());
      if (Game1.player.professions.Contains(16)) {
        item.Quality = 4;
      } else if (Game1.random.NextDouble() < (double)((float)Game1.player.ForagingLevel / 30f)) {
        item.Quality = 2;
      } else if (Game1.random.NextDouble() < (double)((float)Game1.player.ForagingLevel / 15f)) {
        item.Quality = 1;
      }
    } else {
      item = ItemRegistry.Create<SObject>(crop.indexOfHarvest.Value ?? "(O)24");
      item.Quality = CropExtensionHandler.RollQuality(crop.Dirt, data.HarvestMinQuality, data.HarvestMaxQuality);
    }
    if (item is not null) {
      int count = 0;
      RunCropHarvestedEvents(crop, ref item, ref count, false, null, false);
      items.Add(item);
    }
    return items;
  }
}

public class CropHarvestedEvent : ICropHarvestedEvent {
  public Crop crop { get; }
  public Item produce { get; set; }
  public int count { get; set; }
  public bool isExtraDrops { get; }
  public JunimoHarvester? junimo { get; }
  public bool isForcedScytheHarvest { get; }

  internal CropHarvestedEvent(Crop crop, Item produce, int count, bool isExtraDrops, JunimoHarvester? junimo, bool isForcedScytheHarvest) {
    this.crop = crop;
    this.produce = produce;
    this.count = count;
    this.isExtraDrops = isExtraDrops;
    this.junimo = junimo;
    this.isForcedScytheHarvest = isForcedScytheHarvest;
  }
}
