using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BloodSaved.Models
{
  /// <summary>
  /// The rows of a list that match the search and filter. Rows stay visible while they are edited: the list is
  /// only rebuilt when the search, the filter or the source changes.
  /// </summary>
  public partial class FilteredList<T> : ObservableObject where T : IListEntry
  {
    private readonly IEnumerable<T> _source;
    private readonly Func<T, bool>? _scope;

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private IReadOnlyList<T> _visible = [];

    [ObservableProperty]
    private bool _isEmpty;

    private ListShow _show;

    public bool ShowAll
    {
      get => _show == ListShow.All;
      set => SetShow(ListShow.All, value);
    }

    public bool ShowHeld
    {
      get => _show == ListShow.Held;
      set => SetShow(ListShow.Held, value);
    }

    public bool ShowMissing
    {
      get => _show == ListShow.Missing;
      set => SetShow(ListShow.Missing, value);
    }

    /// <param name="source">All rows.</param>
    /// <param name="scope">Limits the rows while there is no search, for example to one category.</param>
    public FilteredList(IEnumerable<T> source, Func<T, bool>? scope = null)
    {
      _source = source;
      _scope = scope;
    }

    public void Reset()
    {
      SearchText = null;
      SetShow(ListShow.All, true);
      Refresh();
    }

    public void Refresh()
    {
      string search = SearchText?.Trim() ?? string.Empty;
      Visible = _source
        .Where(entry => search.Length > 0
          ? entry.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
            || entry.SearchDetail.Contains(search, StringComparison.CurrentCultureIgnoreCase)
          : _scope?.Invoke(entry) ?? true)
        .Where(entry => _show == ListShow.All || entry.IsHeld == (_show == ListShow.Held))
        .ToList();
      IsEmpty = Visible.Count == 0;
    }

    partial void OnSearchTextChanged(string? value)
    {
      Refresh();
    }

    private void SetShow(ListShow show, bool isSelected)
    {
      if (!isSelected || _show == show)
      {
        return;
      }

      _show = show;
      OnPropertyChanged(nameof(ShowAll));
      OnPropertyChanged(nameof(ShowHeld));
      OnPropertyChanged(nameof(ShowMissing));
      Refresh();
    }
  }
}