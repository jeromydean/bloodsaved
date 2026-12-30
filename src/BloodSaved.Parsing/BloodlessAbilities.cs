using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing
{
  /// <summary>
  /// The abilities and stat upgrades of Bloodless. The game stores each one as a material in the inventory.
  /// Her basic umbrella attack is always unlocked and has no material, so it is not listed.
  /// </summary>
  public static class BloodlessAbilities
  {
    // Source: PB_DT_BloodlessAbilityData.json (UnlockLinkedItem).
    public static readonly IReadOnlyList<BloodlessAbility> All =
    [
      new("UMBRELLA_CHARGE", ItemId.Bronze),
      new("UMBRELLA_TOSS", ItemId.Iron),
      new("SCARLET_THRUST", ItemId.Obsidian),
      new("SCARLET_THRUST_2", ItemId.Gusionfang),
      new("BLOOD_RAIN", ItemId.Steel),
      new("BLOOD_PILLAR", ItemId.Silver),
      new("BLOOD_PILLAR_2", ItemId.Marbasfang),
      new("SCARLET_CYCLONE", ItemId.DamascusSteel),
      new("BLOOD_STEAL", ItemId.Ectoplasm),
      new("HIGH_JUMP", ItemId.Mithril),
      new("SLIDE", ItemId.Platinum),
      new("STR_UP_1", ItemId.Clystal),
      new("STR_UP_2", ItemId.Gold),
      new("STR_UP_3", ItemId.Hihiirokane),
      new("STR_UP_4", ItemId.Orichalcum),
      new("STR_UP_5", ItemId.Hemp),
      new("STR_UP_6", ItemId.Gaaphorn),
      new("STR_UP_7", ItemId.Gamiginhoof),
      new("STR_UP_8", ItemId.Glashtynhoof),
      new("INT_UP_1", ItemId.Ruby),
      new("INT_UP_2", ItemId.Sapphire),
      new("INT_UP_3", ItemId.Emerald),
      new("INT_UP_4", ItemId.Diamond),
      new("INT_UP_5", ItemId.Bixbite),
      new("INT_UP_6", ItemId.MeltedBone),
      new("INT_UP_7", ItemId.Dragonbone),
      new("INT_UP_8", ItemId.Knightbone),
      new("CON_UP_1", ItemId.Cotton),
      new("CON_UP_2", ItemId.Felt),
      new("CON_UP_3", ItemId.Silk),
      new("CON_UP_4", ItemId.Gieremundfang),
      new("CON_UP_5", ItemId.Wolfclaw),
      new("CON_UP_6", ItemId.Bloodybone),
      new("CON_UP_7", ItemId.MeltingSkull),
      new("CON_UP_8", ItemId.Jeneralskull),
      new("MND_UP_1", ItemId.Leather),
      new("MND_UP_2", ItemId.Halite),
      new("MND_UP_3", ItemId.Batfang),
      new("MND_UP_4", ItemId.Dragonclaw),
      new("MND_UP_5", ItemId.Apenail),
      new("MND_UP_6", ItemId.Warriorskull),
      new("MND_UP_7", ItemId.Bloodyskull),
      new("MND_UP_8", ItemId.Mimicshell),
      new("LCK_UP_1", ItemId.DemonDogFang),
      new("LCK_UP_2", ItemId.Ivory),
      new("LCK_UP_3", ItemId.Devilsfang),
      new("MP_REGEN_UP_1", ItemId.ElmLumber),
      new("MP_REGEN_UP_2", ItemId.OakLumber),
      new("MP_REGEN_UP_3", ItemId.WalnutLumber),
      new("FLOATING_UP", ItemId.MahoganyLumber),
      new("WATER_PROTECT", ItemId.CypressLumber),
      new("SOUL_STEAL", ItemId.Alexandrite),
      new("GUILLOTINE_UMBRELLA", ItemId.Chicomecoatlhorn),
    ];
  }
}