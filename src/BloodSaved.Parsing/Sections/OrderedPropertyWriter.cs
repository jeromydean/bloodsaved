using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  /// <summary>
  /// Writes the properties a save already has in their original order, and adds the ones it lacks where the
  /// game would write them. The game leaves out properties that still have their default value.
  /// </summary>
  internal static class OrderedPropertyWriter
  {
    /// <param name="canonicalOrder">The order the game writes the properties in.</param>
    /// <param name="shouldAdd">Whether a property that the save lacks has a value worth adding.</param>
    /// <param name="shouldRewrite">Whether an existing property is written from its parsed value. All others keep their original bytes.</param>
    /// <param name="writeProperty">Writes the current value of a property.</param>
    public static void Write(
      SaveWriter saveWriter,
      IReadOnlyList<SaveSection> existingProperties,
      IReadOnlyList<string> canonicalOrder,
      Func<string, bool> shouldAdd,
      Func<string, bool> shouldRewrite,
      Action<string> writeProperty)
    {
      HashSet<string> handled = existingProperties
        .Select(property => property.Name)
        .ToHashSet(StringComparer.Ordinal);

      foreach (SaveSection property in existingProperties)
      {
        AddMissingBefore(property.Name);

        if (shouldRewrite(property.Name))
        {
          writeProperty(property.Name);
        }
        else
        {
          saveWriter.Write(property.Data);
        }
      }

      AddMissingBefore(nextProperty: null);

      //a next property without a known position gets everything that is still missing in front of it
      void AddMissingBefore(string? nextProperty)
      {
        foreach (string name in canonicalOrder.TakeWhile(name => !string.Equals(name, nextProperty, StringComparison.Ordinal)))
        {
          if (!handled.Contains(name) && shouldAdd(name))
          {
            handled.Add(name);
            writeProperty(name);
          }
        }
      }
    }
  }
}