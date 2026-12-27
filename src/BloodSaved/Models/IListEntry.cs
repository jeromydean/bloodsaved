using System.ComponentModel;

namespace BloodSaved.Models
{
  /// <summary>A row that can be searched, filtered and tracked for unsaved changes.</summary>
  public interface IListEntry : INotifyPropertyChanged
  {
    string Name { get; }

    /// <summary>Extra text that a search also matches.</summary>
    string SearchDetail { get; }

    /// <summary>True when the item is owned, or the entry is completed.</summary>
    bool IsHeld { get; }

    bool IsModified { get; }

    /// <summary>Makes the current values the ones that later changes are compared with.</summary>
    void AcceptChanges();
  }
}