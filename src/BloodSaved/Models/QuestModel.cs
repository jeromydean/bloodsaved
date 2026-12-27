using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BloodSaved.Models
{
  public class QuestModel : ObservableObject, IListEntry
  {
    private readonly string _questId;
    private readonly string _name;
    private readonly string _category;
    private bool _isCompleted;
    private bool _isDirty;
    private bool _wasCompleted;

    public string QuestId => _questId;

    public string Name => _name;

    public string Category => _category;

    public bool IsCompleted
    {
      get => _isCompleted;
      set
      {
        if (SetProperty(ref _isCompleted, value))
        {
          _isDirty = true;
          OnPropertyChanged(nameof(IsHeld));
          OnPropertyChanged(nameof(IsModified));
        }
      }
    }

    public bool IsDirty => _isDirty;

    public string SearchDetail => _category;

    public bool IsHeld => _isCompleted;

    public bool IsModified => _isCompleted != _wasCompleted;

    public void AcceptChanges()
    {
      _wasCompleted = _isCompleted;
      OnPropertyChanged(nameof(IsModified));
    }

    public QuestModel(string questId, bool isCompleted)
    {
      _questId = questId;
      _name = QuestDisplayNames.GetDisplayName(questId);
      _category = GetCategory(questId);
      _isCompleted = isCompleted;
      _wasCompleted = _isCompleted;
    }

    private static string GetCategory(string questId)
    {
      if (questId.StartsWith("Quest_Enemy", StringComparison.Ordinal))
      {
        return "Enemy";
      }

      if (questId.StartsWith("Quest_Memento", StringComparison.Ordinal))
      {
        return "Memento";
      }

      if (questId.StartsWith("Quest_Catering", StringComparison.Ordinal))
      {
        return "Food";
      }

      if (questId.StartsWith("Quest_StrayMan", StringComparison.Ordinal))
      {
        return "Stray Man";
      }

      return "Other";
    }
  }
}
