using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Extensions
{
  internal static class ItemExtensions
  {
    /// <summary>Puts items in the order they are written: existing ones by index, then new ones by name.</summary>
    public static List<T> ToSaveOrder<T>(this IEnumerable<T> items)
      where T : IItem
    {
      return items.OrderBy(item => item.Index).ThenBy(item => item.ItemId.ToString()).ToList();
    }
  }
}