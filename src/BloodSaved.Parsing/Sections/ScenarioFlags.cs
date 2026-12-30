using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class ScenarioFlags : ISerializableSection<ScenarioFlags>
  {
    public const int ScenarioFlagCount = 11264;

    public bool[] Flags { get; private set; } = new bool[ScenarioFlagCount];
    public bool IsDirty { get; private set; }

    public static ScenarioFlags Deserialize(SaveSection saveSection)
    {
      ScenarioFlags scenarioFlags = new ScenarioFlags();
      using SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset);
      scenarioFlags.Flags = saveReader.ReadBoolArrayProperty(SaveConstants.ScenarioFlags);
      return scenarioFlags;
    }

    public void UnlockAllQuestArchiveEntries()
    {
      UnlockQuestArchiveEntries(QuestData.AllQuestIds);
    }

    public void UnlockQuestArchiveEntries(IEnumerable<string> questIds)
    {
      EnsureFlagCount();
      foreach (int flagIndex in questIds.Select(QuestArchiveFlagIndexes.GetQuestArchiveFlagIndex))
      {
        Flags[flagIndex] = true;
      }

      IsDirty = true;
    }

    public byte[] Serialize()
    {
      EnsureFlagCount();

      using SaveWriter saveWriter = new SaveWriter();
      saveWriter.WriteBoolArrayProperty(SaveConstants.ScenarioFlags, Flags);
      return saveWriter.ToArray();
    }

    private void EnsureFlagCount()
    {
      bool[] flags = Flags;
      Array.Resize(ref flags, ScenarioFlagCount);
      Flags = flags;
    }
  }

  public static class QuestArchiveFlagIndexes
  {
    public static readonly IReadOnlyList<int> All = QuestData.AllQuestIds
      .Select(GetQuestArchiveFlagIndex)
      .ToArray();

    public static int GetQuestArchiveFlagIndex(string questId)
    {
      int number = int.Parse(questId[^2..]);
      if (questId.StartsWith("Quest_Enemy", StringComparison.Ordinal))
      {
        return 6235 + number;
      }

      if (questId.StartsWith("Quest_Memento", StringComparison.Ordinal))
      {
        return 6255 + number;
      }

      if (questId.StartsWith("Quest_Catering", StringComparison.Ordinal))
      {
        return 6270 + number;
      }

      if (questId.StartsWith("Quest_StrayMan", StringComparison.Ordinal))
      {
        return 6292 + number;
      }

      throw new InvalidDataException($"Unknown quest archive flag mapping for '{questId}'.");
    }
  }
}
