using CommunityToolkit.Mvvm.ComponentModel;

namespace BloodSaved.Models
{
  public class DemonModel : ObservableObject, IListEntry
  {
    private readonly string _demonId;
    private readonly string _name;
    private bool _isDiscovered;
    private bool _isDirty;
    private bool _wasDiscovered;

    public string DemonId => _demonId;

    public string Name => _name;

    public bool IsDiscovered
    {
      get => _isDiscovered;
      set
      {
        if (SetProperty(ref _isDiscovered, value))
        {
          _isDirty = true;
          OnPropertyChanged(nameof(IsHeld));
          OnPropertyChanged(nameof(IsModified));
        }
      }
    }

    public bool IsDirty => _isDirty;

    public string SearchDetail => _demonId;

    public bool IsHeld => _isDiscovered;

    public bool IsModified => _isDiscovered != _wasDiscovered;

    public void AcceptChanges()
    {
      _wasDiscovered = _isDiscovered;
      OnPropertyChanged(nameof(IsModified));
    }

    public DemonModel(string demonId, bool isDiscovered)
    {
      _demonId = demonId;
      _name = DemonDisplayNames.GetDisplayName(demonId);
      _isDiscovered = isDiscovered;
      _wasDiscovered = _isDiscovered;
    }
  }
}
