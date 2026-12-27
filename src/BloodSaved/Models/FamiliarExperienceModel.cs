using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BloodSaved.Models
{
  public class FamiliarExperienceModel : ObservableObject
  {
    private readonly ItemId _itemId;
    private readonly string _name;
    private readonly string _description;
    private int? _experience;
    private bool _isDirty;
    private int? _savedExperience;

    public ItemId ItemId
    {
      get => _itemId;
    }

    public string Name
    {
      get => _name;
    }

    public string Description
    {
      get => _description;
    }

    public int? Experience
    {
      get => _experience;
      set
      {
        if (SetProperty(ref _experience, value))
        {
          _isDirty = true;
          OnPropertyChanged(nameof(IsModified));
        }
      }
    }

    public bool IsDirty
    {
      get => _isDirty;
    }

    public bool IsModified => (_experience ?? 0) != (_savedExperience ?? 0);

    public void AcceptChanges()
    {
      _savedExperience = _experience;
      OnPropertyChanged(nameof(IsModified));
    }

    public FamiliarExperienceModel(ItemId itemId,
      int? experience = 0)
    {
      _itemId = itemId;
      _name = itemId.GetName();
      _description = itemId.GetDescription();
      _experience = experience;
      _savedExperience = experience;
    }
  }
}
