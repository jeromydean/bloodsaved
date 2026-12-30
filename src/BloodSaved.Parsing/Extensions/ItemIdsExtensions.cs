using System.Reflection;
using System.Text;
using BloodSaved.Parsing.Attributes;
using BloodSaved.Parsing.Enums;

namespace BloodSaved.Parsing.Extensions
{
  public static class ItemIdsExtensions
  {
    public static string GetName(this ItemId itemId)
    {
      ItemNameAttribute? nameAttribute = itemId.GetAttribute<ItemNameAttribute>();

      return nameAttribute?.Name ?? itemId.GetIdString();
    }

    public static string GetIdString(this ItemId itemId)
    {
      ItemIdAttribute? itemIdAttribute = itemId.GetAttribute<ItemIdAttribute>();

      return itemIdAttribute?.ItemId ?? itemId.ToString();
    }

    public static ItemCategory GetCategory(this ItemId itemId)
    {
      ItemCategoryAttribute? itemCategoriesAttribute = itemId.GetAttribute<ItemCategoryAttribute>();
      return itemCategoriesAttribute!.Category;
    }

    public static string GetDescription(this ItemId itemId)
    {
      ItemDescriptionAttribute? descriptionAttribute = itemId.GetAttribute<ItemDescriptionAttribute>();

      return descriptionAttribute?.Description ?? itemId.ToString();
    }

    public static Encoding GetEncoding(this ItemId itemId)
    {
      SerializedAsUnicodeAttribute? unicodeSerializationAttribute = itemId.GetAttribute<SerializedAsUnicodeAttribute>();

      return unicodeSerializationAttribute != null
        ? Encoding.Unicode
        : Encoding.UTF8;
    }

    /// <summary>Throws for a value that isn't a defined item id, so it can't be written to a save.</summary>
    private static TAttribute? GetAttribute<TAttribute>(this ItemId itemId)
      where TAttribute : Attribute
    {
      FieldInfo? itemIdFieldInfo = typeof(ItemId).GetField(Enum.GetName(itemId)!);
      return itemIdFieldInfo!.GetCustomAttribute<TAttribute>();
    }
  }
}