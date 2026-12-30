using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class GraveManager : ISerializableSection<GraveManager>
  {
    private const string GravesPropertyName = "Graves";

    public static readonly IReadOnlyList<string> AllMementoQuestIds =
    [
      "Quest_Memento01",
      "Quest_Memento02",
      "Quest_Memento03",
      "Quest_Memento04",
      "Quest_Memento05",
      "Quest_Memento06",
      "Quest_Memento07",
      "Quest_Memento08",
      "Quest_Memento09",
      "Quest_Memento10",
      "Quest_Memento11",
      "Quest_Memento12",
      "Quest_Memento13",
    ];

    public List<string> Graves { get; } = [];
    public bool IsDirty { get; private set; }

    public static GraveManager Deserialize(SaveSection saveSection)
    {
      GraveManager graveManager = new GraveManager();
      using SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset);
      saveReader.ReadTypedArrayProperty(SaveConstants.GraveManager, SaveConstants.ByteProperty, out int length, out _);
      long sectionEnd = saveReader.CurrentPosition - 4 + length;
      while (saveReader.CurrentPosition < sectionEnd)
      {
        if (!saveReader.TryPeekProperty(out string name, out string type))
        {
          saveReader.VerifyNullPadBytes(4);
          break;
        }

        if (string.Equals(name, GravesPropertyName, StringComparison.Ordinal)
          && string.Equals(type, SaveConstants.ArrayProperty, StringComparison.Ordinal))
        {
          graveManager.Graves.AddRange(saveReader.ReadNameArrayProperty(GravesPropertyName));
        }
        else
        {
          saveReader.SkipProperty(name, type, SaveConstants.GraveManager);
        }
      }

      return graveManager;
    }

    public void SetAllMementosCompleted()
    {
      SetCompletedMementos(AllMementoQuestIds);
    }

    public void SetCompletedMementos(IEnumerable<string> questIds)
    {
      HashSet<string> completed = questIds.ToHashSet(StringComparer.Ordinal);
      Graves.Clear();
      Graves.AddRange(AllMementoQuestIds.Where(completed.Contains));
      IsDirty = true;
    }

    public byte[] Serialize()
    {
      using SaveWriter saveWriter = new SaveWriter();
      saveWriter.WriteArrayProperty(SaveConstants.GraveManager, SaveConstants.ByteProperty, out long lengthOffset, out long countOffset);

      saveWriter.WriteNameArrayProperty(GravesPropertyName, Graves);
      saveWriter.WriteLengthPrefixedString(SaveConstants.None);
      saveWriter.Write(0);

      saveWriter.PatchByteArrayLength(lengthOffset, countOffset);
      return saveWriter.ToArray();
    }
  }
}
