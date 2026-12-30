using System.Text;

namespace BloodSaved.Parsing.Tests
{
  /// <summary>Builds property bytes by hand, without using the writer in BloodSaved.Parsing.</summary>
  internal static class RawBytes
  {
    public static byte[] String(string value)
    {
      byte[] bytes = Encoding.UTF8.GetBytes(value + "\0");
      return [.. Int32(bytes.Length), .. bytes];
    }

    public static byte[] UnicodeString(string value)
    {
      return [.. Int32(-(value.Length + 1)), .. Encoding.Unicode.GetBytes(value + "\0")];
    }

    public static byte[] Int32(int value)
    {
      return BitConverter.GetBytes(value);
    }

    public static byte[] IntProperty(string name, int value)
    {
      return Property(name, "IntProperty", [0], Int32(value));
    }

    public static byte[] FloatProperty(string name, float value)
    {
      return Property(name, "FloatProperty", [0], BitConverter.GetBytes(value));
    }

    public static byte[] BoolProperty(string name, bool value)
    {
      return Property(name, "BoolProperty", [value ? (byte)1 : (byte)0, 0], []);
    }

    public static byte[] NameProperty(string name, string value)
    {
      return Property(name, "NameProperty", [0], String(value));
    }

    public static byte[] UnicodeStrProperty(string name, string value)
    {
      return Property(name, "StrProperty", [0], UnicodeString(value));
    }

    public static byte[] EnumByteProperty(string name, string enumType, string value)
    {
      return Property(name, "ByteProperty", [.. String(enumType), 0], String(value));
    }

    public static byte[] ArrayProperty(string name, string elementType, int count, params byte[][] elements)
    {
      return Property(name, "ArrayProperty", [.. String(elementType), 0], [.. Int32(count), .. Concat(elements)]);
    }

    public static byte[] MapProperty(string name, string keyType, string valueType, int count, params byte[][] entries)
    {
      return Property(name, "MapProperty", [.. String(keyType), .. String(valueType), 0], [.. Int32(0), .. Int32(count), .. Concat(entries)]);
    }

    public static byte[] StructProperty(string name, string structName, params byte[][] properties)
    {
      return Property(name, "StructProperty", [.. String(structName), .. new byte[17]], [.. Concat(properties), .. String("None")]);
    }

    /// <summary>A section stored as a byte array that itself holds properties, such as GameRecord.</summary>
    public static byte[] PropertyListSection(string name, params byte[][] properties)
    {
      byte[] content = [.. Concat(properties), .. String("None"), .. Int32(0)];
      return ArrayProperty(name, "ByteProperty", content.Length, content);
    }

    /// <summary>A property whose type the parser has never seen.</summary>
    public static byte[] UnknownProperty(string name)
    {
      return Property(name, "MysteryProperty", [0], Int32(7));
    }

    private static byte[] Property(string name, string type, byte[] tagExtras, byte[] value)
    {
      return [.. String(name), .. String(type), .. Int32(value.Length), .. Int32(0), .. tagExtras, .. value];
    }

    private static byte[] Concat(byte[][] parts)
    {
      return parts.SelectMany(part => part).ToArray();
    }
  }
}