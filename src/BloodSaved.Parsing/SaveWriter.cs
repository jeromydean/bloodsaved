using System.Text;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;

namespace BloodSaved.Parsing
{
  internal class SaveWriter : BinaryWriter
  {
    private static readonly IReadOnlyList<byte> s_intPropertyBytes = [0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
    private static readonly IReadOnlyList<byte> s_floatPropertyBytes = [0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];

    public long CurrentPosition
    {
      get
      {
        return BaseStream.Position;
      }
    }

    public SaveWriter() : base(new MemoryStream()) { }

    public byte[] ToArray()
    {
      return ((MemoryStream)BaseStream).ToArray();
    }

    public void SetPosition(long offset)
    {
      BaseStream.Position = offset;
    }

    /// <summary>Sets the length of an array that ends at the current position. The length includes the count.</summary>
    public void PatchArrayLength(long lengthOffset, long countOffset)
    {
      PatchInt32(lengthOffset, (int)(CurrentPosition - countOffset));
    }

    /// <summary>
    /// Sets the length and count of a byte array that ends at the current position. The count is the number
    /// of bytes, without its own 4.
    /// </summary>
    public void PatchByteArrayLength(long lengthOffset, long countOffset)
    {
      PatchArrayLength(lengthOffset, countOffset);
      PatchInt32(countOffset, (int)(CurrentPosition - countOffset - 4));
    }

    /// <summary>
    /// Sets the length of a map that ends at the current position. The length includes the count and the
    /// 4 null pad bytes before it.
    /// </summary>
    public void PatchMapLength(long lengthOffset, long countOffset)
    {
      PatchInt32(lengthOffset, (int)(CurrentPosition - (countOffset - 4)));
    }

    /// <summary>Sets the length of a struct that ends at the current position. The length covers only its content.</summary>
    public void PatchStructLength(long lengthOffset, long contentOffset)
    {
      PatchInt32(lengthOffset, (int)(CurrentPosition - contentOffset));
    }

    private void PatchInt32(long offset, int value)
    {
      long resumePosition = CurrentPosition;
      SetPosition(offset);
      Write(value);
      SetPosition(resumePosition);
    }

    public void WriteItemId(ItemId itemId)
    {
      WriteLengthPrefixedString(itemId.GetIdString(), itemId.GetEncoding());
    }

    public void WriteLengthPrefixedString(string value)
    {
      WriteLengthPrefixedString(value, Encoding.UTF8);
    }

    public void WriteLengthPrefixedString(string value, Encoding encoding)
    {
      value = string.IsNullOrEmpty(value) ? value : $"{value}\0";
      int stringLength = encoding.GetByteCount(value);
      stringLength = encoding == Encoding.Unicode ? -1 * (stringLength / 2) : stringLength;
      Write(stringLength);
      Write(encoding.GetBytes(value));
    }

    public void WriteArrayProperty(string propertyName,
      string arrayType,
      out long lengthOffset,
      out long countOffset,
      int length = 0,
      int count = 0)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.ArrayProperty);
      lengthOffset = BaseStream.Position;
      Write(length);
      Write(Enumerable.Repeat((byte)0x00, 4).ToArray());
      WriteLengthPrefixedString(arrayType);
      Write((byte)0x00);
      countOffset = BaseStream.Position;
      Write(count);
    }

    public void WriteNameArrayProperty(string propertyName, IReadOnlyCollection<string> values)
    {
      WriteArrayProperty(propertyName, SaveConstants.NameProperty, out long lengthOffset, out long countOffset, count: values.Count);
      foreach (string value in values)
      {
        WriteLengthPrefixedString(value);
      }

      PatchArrayLength(lengthOffset, countOffset);
    }

    public void WriteBoolArrayProperty(string propertyName, bool[] values)
    {
      WriteArrayProperty(propertyName, SaveConstants.BoolProperty, out long lengthOffset, out long countOffset, count: values.Length);
      foreach (bool value in values)
      {
        Write(value ? (byte)1 : (byte)0);
      }

      PatchArrayLength(lengthOffset, countOffset);
    }

    public void WriteIntArrayProperty(string propertyName, int[] values)
    {
      WriteArrayProperty(propertyName, SaveConstants.IntProperty, out long lengthOffset, out long countOffset, count: values.Length);
      foreach (int value in values)
      {
        Write(value);
      }

      PatchArrayLength(lengthOffset, countOffset);
    }

    public void WriteMapProperty(string propertyName,
      string keyType,
      string valueType,
      out long lengthOffset,
      out long countOffset,
      int length = 0,
      int count = 0)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.MapProperty);
      lengthOffset = BaseStream.Position;
      Write(length);
      Write(0);
      WriteLengthPrefixedString(keyType);
      WriteLengthPrefixedString(valueType);
      Write((byte)0x00);
      Write(0);
      countOffset = BaseStream.Position;
      Write(count);
    }

    public void WriteStructProperty(string propertyName,
      string structName,
      Guid structId,
      out long lengthOffset,
      int length = 0)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.StructProperty);
      lengthOffset = BaseStream.Position;
      Write(length);
      Write(0);
      WriteLengthPrefixedString(structName);
      Write(structId.ToByteArray());
      Write((byte)0x00);
    }

    public void WriteIntProperty(string propertyName,
      int value)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.IntProperty);
      Write(s_intPropertyBytes.ToArray());
      Write(value);
    }

    public void WriteBoolProperty(string propertyName,
      bool value)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.BoolProperty);
      Write(Enumerable.Repeat((byte)0x00, 8)
        .Concat(new[] { (value ? (byte)0x01 : (byte)0x00) })
        .Concat([(byte)0x00]).ToArray());
    }

    public void WriteFloatProperty(string propertyName,
      float value)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.FloatProperty);
      Write(s_floatPropertyBytes.ToArray());
      Write(value);
    }

    public void WriteNameProperty(string propertyName,
      ItemId itemId)
    {
      string itemIdString = itemId.GetIdString();
      Encoding encoding = itemId.GetEncoding();

      int itemIdStringLength = encoding == Encoding.Unicode
        ? encoding.GetByteCount(itemIdString) * -1
        : encoding.GetByteCount(itemIdString);

      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.NameProperty);
      Write(4 + itemIdStringLength + 1);
      Write(Enumerable.Repeat((byte)0x00, 5).ToArray());
      WriteLengthPrefixedString(itemIdString, encoding);
    }

    public void WriteNameProperty(string propertyName,
      string value)
    {
      WriteLengthPrefixedString(propertyName);
      WriteLengthPrefixedString(SaveConstants.NameProperty);
      Write(Encoding.UTF8.GetByteCount(value) + 5);
      Write(Enumerable.Repeat((byte)0x00, 5).ToArray());
      WriteLengthPrefixedString(value);
    }
  }
}