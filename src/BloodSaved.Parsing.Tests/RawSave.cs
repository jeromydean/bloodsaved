using System.Security.Cryptography;
using System.Text;

namespace BloodSaved.Parsing.Tests
{
  /// <summary>
  /// A second reader for the save container that shares no code with BloodSaved.Parsing, so a mistake
  /// made in both its reader and its writer still shows up. It finds the end of each property only
  /// from the length stored in the file, which means a wrong length field makes it throw.
  /// </summary>
  internal sealed class RawSave
  {
    public byte[] Header { get; private init; } = [];
    public List<RawProperty> Sections { get; } = [];
    public bool IsEncrypted { get; private init; }
    public bool HasValidChecksum { get; private init; }

    public static RawSave Parse(byte[] fileBytes)
    {
      bool isEncrypted = !fileBytes.AsSpan(0, 4).SequenceEqual("GVAS"u8);
      byte[] expectedChecksum = MD5.HashData(fileBytes.AsSpan(0, fileBytes.Length - 16));
      bool hasValidChecksum = fileBytes.AsSpan(fileBytes.Length - 16).SequenceEqual(expectedChecksum);

      byte[] data = isEncrypted ? Decrypt(fileBytes) : fileBytes;
      if (!data.AsSpan(0, 4).SequenceEqual("GVAS"u8))
      {
        throw new InvalidDataException("The file does not start with GVAS.");
      }

      int offset = 22;//magic, 2 version numbers and the engine version
      ReadString(data, ref offset);//branch
      offset += 4;
      int customVersionCount = BitConverter.ToInt32(data, offset);
      offset += 4 + (customVersionCount * 20);
      ReadString(data, ref offset);//save class

      RawSave save = new() { Header = data[..offset], IsEncrypted = isEncrypted, HasValidChecksum = hasValidChecksum };
      save.Sections.AddRange(ParseProperties(data, ref offset));
      if (offset != data.Length - 20 || BitConverter.ToInt32(data, offset) != 0)
      {
        throw new InvalidDataException($"Expected the properties to end at {data.Length - 20}, but they end at {offset}.");
      }

      return save;
    }

    public static RawSave Load(string sha256Hex)
    {
      return Parse(File.ReadAllBytes(TestSavePaths.Story(sha256Hex)));
    }

    /// <summary>Reads properties up to and including the closing "None".</summary>
    public static List<RawProperty> ParseProperties(byte[] data, ref int offset)
    {
      List<RawProperty> properties = [];
      while (true)
      {
        int start = offset;
        string name = ReadString(data, ref offset);
        if (name == "None")
        {
          return properties;
        }

        offset = start;
        properties.Add(ParseProperty(data, ref offset));
      }
    }

    private static RawProperty ParseProperty(byte[] data, ref int offset)
    {
      int start = offset;
      string name = ReadString(data, ref offset);
      string type = ReadString(data, ref offset);
      int length = BitConverter.ToInt32(data, offset);
      offset += 8;
      switch (type)
      {
        case "StructProperty":
          ReadString(data, ref offset);
          offset += 17;
          break;
        case "BoolProperty":
          offset += 2;
          break;
        case "MapProperty":
          ReadString(data, ref offset);
          ReadString(data, ref offset);
          offset++;
          break;
        case "ArrayProperty":
        case "ByteProperty":
        case "EnumProperty":
          ReadString(data, ref offset);
          offset++;
          break;
        default:
          offset++;
          break;
      }

      int valueOffset = offset - start;
      offset += length;
      return new RawProperty(name, type, data[start..offset], valueOffset);
    }

    /// <summary>Reads the properties inside a section that is stored as a byte array, such as GameRecord.</summary>
    public static List<RawProperty> ParsePropertyList(byte[] sectionData)
    {
      int start = 0;
      RawProperty section = ParseProperty(sectionData, ref start);
      if (start != sectionData.Length)
      {
        throw new InvalidDataException($"The length field of {section.Name} does not match its data.");
      }

      byte[] content = section.Value[4..];
      if (BitConverter.ToInt32(section.Value, 0) != content.Length)
      {
        throw new InvalidDataException($"The count field of {section.Name} does not match its data.");
      }

      int offset = 0;
      List<RawProperty> properties = ParseProperties(content, ref offset);
      if (offset != content.Length - 4)
      {
        throw new InvalidDataException($"The properties of {section.Name} end at {offset} of {content.Length}.");
      }

      return properties;
    }

    /// <summary>Reads the properties inside a struct property.</summary>
    public static List<RawProperty> ParseStruct(RawProperty structProperty)
    {
      byte[] content = structProperty.Value;
      int offset = 0;
      List<RawProperty> properties = ParseProperties(content, ref offset);
      if (offset != content.Length)
      {
        throw new InvalidDataException($"The length field of {structProperty.Name} does not match its data.");
      }

      return properties;
    }

    public static string ReadString(byte[] data, ref int offset)
    {
      int length = BitConverter.ToInt32(data, offset);
      offset += 4;
      int byteCount = length < 0 ? length * -2 : length;
      Encoding encoding = length < 0 ? Encoding.Unicode : Encoding.UTF8;
      string value = encoding.GetString(data, offset, byteCount).TrimEnd('\0');
      offset += byteCount;
      return value;
    }

    public RawProperty? Find(string name)
    {
      return Sections.SingleOrDefault(section => section.Name == name);
    }

    public RawProperty Get(string name)
    {
      return Sections.Single(section => section.Name == name);
    }

    public void Replace(string name, byte[] data)
    {
      int index = Sections.FindIndex(section => section.Name == name);
      Sections[index] = Sections[index] with { Data = data };
    }

    /// <summary>Builds an unencrypted save file with a valid checksum.</summary>
    public byte[] ToFileBytes()
    {
      byte[] body = [.. Header, .. Sections.SelectMany(section => section.Data), .. RawBytes.String("None"), 0, 0, 0, 0];
      return [.. body, .. MD5.HashData(body)];
    }

    private static byte[] Decrypt(byte[] data)
    {
      //the key counts up from 0x3A and wraps from 0xFE to 0x00
      return data.Select((value, index) => (byte)(value ^ ((0x3A + (index % 255)) % 255))).ToArray();
    }
  }
}