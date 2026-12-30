using System;
using System.ComponentModel;
using BloodSaved.Parsing.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BloodSaved.Models
{
  /// <summary>
  /// An ability of Bloodless. It has no state of its own: it shows and edits the row of its material, so the
  /// Abilities and Inventory pages always agree.
  /// </summary>
  public class BloodlessAbilityModel : ObservableObject, IListEntry
  {
    private readonly InventoryItemModel _material;

    public BloodlessAbility Ability { get; }

    public string Name { get; }

    public string MaterialName => _material.Name;

    public string SearchDetail => _material.Name;

    public bool IsUnlocked
    {
      get => _material.IsHeld;
      set
      {
        if (value != _material.IsHeld)
        {
          _material.Quantity = value ? 1 : 0;
        }
      }
    }

    public bool IsDirty => _material.IsDirty;

    public bool IsHeld => _material.IsHeld;

    public bool IsModified => _material.IsHeld != WasUnlocked;

    private bool WasUnlocked { get; set; }

    public BloodlessAbilityModel(BloodlessAbility ability, InventoryItemModel material)
    {
      Ability = ability;
      Name = BloodlessAbilityDisplayNames.GetDisplayName(ability.Id);
      _material = material;
      WasUnlocked = material.IsHeld;
      _material.PropertyChanged += MaterialChanged;
    }

    public void AcceptChanges()
    {
      WasUnlocked = IsUnlocked;
      OnPropertyChanged(nameof(IsModified));
    }

    private void MaterialChanged(object? sender, PropertyChangedEventArgs e)
    {
      if (string.Equals(e.PropertyName, nameof(InventoryItemModel.IsHeld), StringComparison.Ordinal))
      {
        OnPropertyChanged(nameof(IsUnlocked));
        OnPropertyChanged(nameof(IsHeld));
        OnPropertyChanged(nameof(IsModified));
      }
    }
  }
}