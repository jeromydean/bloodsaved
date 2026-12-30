using BloodSaved.Parsing.Enums;

namespace BloodSaved.Parsing.Models
{
  /// <param name="Id">The game's name for the ability, without its BLD_ABILITY_ prefix.</param>
  /// <param name="Material">The inventory item that unlocks the ability while it is held.</param>
  public sealed record BloodlessAbility(string Id, ItemId Material);
}