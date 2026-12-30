using System;
using System.Collections.Generic;

namespace BloodSaved.Models
{
  public static class BloodlessAbilityDisplayNames
  {
    private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
      ["UMBRELLA_CHARGE"] = "Charged Umbrella",
      ["UMBRELLA_TOSS"] = "Umbrella Toss",
      ["SCARLET_THRUST"] = "Scarlet Thrust",
      ["SCARLET_THRUST_2"] = "Scarlet Thrust 2",
      ["BLOOD_RAIN"] = "Blood Rain",
      ["BLOOD_PILLAR"] = "Blood Pillar",
      ["BLOOD_PILLAR_2"] = "Blood Pillar 2",
      ["SCARLET_CYCLONE"] = "Scarlet Cyclone",
      ["BLOOD_STEAL"] = "Blood Steal",
      ["HIGH_JUMP"] = "Blood of Flight (high jump)",
      ["SLIDE"] = "Sliding",
      ["FLOATING_UP"] = "Wing Demon's Blood (float)",
      ["WATER_PROTECT"] = "Water Demon's Blood (water)",
      ["SOUL_STEAL"] = "Vampiric Blood (steal HP)",
      ["GUILLOTINE_UMBRELLA"] = "Guillotine Umbrella",
    };

    //the number of the upgrade follows the prefix
    private static readonly IReadOnlyDictionary<string, (string Name, string Stat)> StatUpgrades = new Dictionary<string, (string Name, string Stat)>
    {
      ["STR_UP_"] = ("Blood of Brutality", "STR +6"),
      ["INT_UP_"] = ("Blood of Erudition", "INT +6"),
      ["CON_UP_"] = ("Blood of Tenacity", "CON +4"),
      ["MND_UP_"] = ("Blood of Faith", "MND +4"),
      ["LCK_UP_"] = ("Blood of Fortune", "LCK +4"),
      ["MP_REGEN_UP_"] = ("Arcane Blood", "MP regen"),
    };

    public static string GetDisplayName(string abilityId)
    {
      if (Names.TryGetValue(abilityId, out string? name))
      {
        return name;
      }

      foreach (KeyValuePair<string, (string Name, string Stat)> upgrade in StatUpgrades)
      {
        if (abilityId.StartsWith(upgrade.Key, StringComparison.Ordinal))
        {
          return $"{upgrade.Value.Name} {abilityId[upgrade.Key.Length..]} ({upgrade.Value.Stat})";
        }
      }

      return abilityId;
    }
  }
}