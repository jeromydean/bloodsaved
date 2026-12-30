using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class EventListenerManager : ISerializableSection<EventListenerManager>
  {
    private const string FlagArrayPropertyName = "m_flagArray";
    private const string IntArrayPropertyName = "m_intArray";
    private const int EventArrayLength = 256;

    public bool[] FlagArray { get; private set; } = new bool[EventArrayLength];
    public int[] IntArray { get; private set; } = new int[EventArrayLength];
    public bool IsDirty { get; private set; }

    public static EventListenerManager Deserialize(SaveSection saveSection)
    {
      EventListenerManager eventListenerManager = new EventListenerManager();
      using SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset);
      saveReader.ReadTypedArrayProperty(SaveConstants.EventListenerManager, SaveConstants.ByteProperty, out int length, out _);
      long sectionEnd = saveReader.CurrentPosition - 4 + length;
      while (saveReader.CurrentPosition < sectionEnd)
      {
        if (!saveReader.TryPeekProperty(out string name, out string type))
        {
          saveReader.VerifyNullPadBytes(4);
          break;
        }

        if (string.Equals(name, FlagArrayPropertyName, StringComparison.Ordinal)
          && string.Equals(type, SaveConstants.ArrayProperty, StringComparison.Ordinal))
        {
          eventListenerManager.FlagArray = saveReader.ReadBoolArrayProperty(FlagArrayPropertyName);
        }
        else if (string.Equals(name, IntArrayPropertyName, StringComparison.Ordinal)
          && string.Equals(type, SaveConstants.ArrayProperty, StringComparison.Ordinal))
        {
          saveReader.ReadTypedArrayProperty(IntArrayPropertyName, SaveConstants.IntProperty, out _, out int count);
          eventListenerManager.IntArray = saveReader.ReadInt32Values(count);
        }
        else
        {
          saveReader.SkipProperty(name, type, SaveConstants.EventListenerManager);
        }
      }

      return eventListenerManager;
    }

    public void EnsureQuestCompletionState()
    {
      EnsureArrayLengths();

      // These are the EventListenerManager values present in the calibrated
      // almost-all-quests-complete save.
      FlagArray[1] = true;
      IntArray[10] = 1;
      IntArray[13] = 1;
      IntArray[21] = 1;
      IsDirty = true;
    }

    public byte[] Serialize()
    {
      EnsureArrayLengths();

      using SaveWriter saveWriter = new SaveWriter();
      saveWriter.WriteArrayProperty(SaveConstants.EventListenerManager, SaveConstants.ByteProperty, out long lengthOffset, out long countOffset);

      saveWriter.WriteBoolArrayProperty(FlagArrayPropertyName, FlagArray);
      saveWriter.WriteIntArrayProperty(IntArrayPropertyName, IntArray);
      saveWriter.WriteLengthPrefixedString(SaveConstants.None);
      saveWriter.Write(0);

      saveWriter.PatchByteArrayLength(lengthOffset, countOffset);
      return saveWriter.ToArray();
    }

    private void EnsureArrayLengths()
    {
      bool[] flagArray = FlagArray;
      Array.Resize(ref flagArray, EventArrayLength);
      FlagArray = flagArray;

      int[] intArray = IntArray;
      Array.Resize(ref intArray, EventArrayLength);
      IntArray = intArray;
    }
  }
}
