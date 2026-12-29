namespace BloodSaved.Parsing.Tests
{
  /// <summary>
  /// One named property. <see cref="Data"/> is the whole property including its name and type;
  /// the value starts at <see cref="ValueOffset"/>.
  /// </summary>
  internal sealed record RawProperty(string Name, string Type, byte[] Data, int ValueOffset)
  {
    public byte[] Value => Data[ValueOffset..];
  }
}