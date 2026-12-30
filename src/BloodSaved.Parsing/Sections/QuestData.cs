using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class QuestData : ISerializableSection<QuestData>
  {
    private const string AcceptedPropertyName = "Accepted";
    private const string DonePropertyName = "Done";
    private const string AcceptedStructName = "PBAcceptedQuestData";

    public static readonly IReadOnlyList<string> AllQuestIds =
    [
      "Quest_Enemy01",
      "Quest_Memento01",
      "Quest_Memento02",
      "Quest_Enemy02",
      "Quest_Catering01",
      "Quest_Enemy03",
      "Quest_Enemy04",
      "Quest_Enemy05",
      "Quest_Memento03",
      "Quest_Memento04",
      "Quest_Catering17",
      "Quest_StrayMan01",
      "Quest_Enemy06",
      "Quest_Memento05",
      "Quest_Catering14",
      "Quest_Catering08",
      "Quest_Catering06",
      "Quest_Enemy08",
      "Quest_Enemy07",
      "Quest_Memento06",
      "Quest_Memento07",
      "Quest_Memento08",
      "Quest_Memento09",
      "Quest_Catering11",
      "Quest_Enemy09",
      "Quest_Memento10",
      "Quest_Enemy11",
      "Quest_Enemy10",
      "Quest_Enemy12",
      "Quest_Enemy13",
      "Quest_Enemy14",
      "Quest_Memento11",
      "Quest_Memento12",
      "Quest_Memento13",
      "Quest_Enemy15",
      "Quest_StrayMan02",
      "Quest_Catering05",
      "Quest_Catering04",
      "Quest_Catering19",
      "Quest_Catering07",
      "Quest_Catering10",
      "Quest_Catering13",
      "Quest_Catering16",
      "Quest_Catering20",
      "Quest_Catering12",
      "Quest_Catering02",
      "Quest_Catering03",
      "Quest_Enemy16",
      "Quest_StrayMan03",
      "Quest_Enemy17",
      "Quest_Catering09",
      "Quest_Catering15",
      "Quest_Catering18",
      "Quest_Catering21",
      "Quest_Memento14",
      "Quest_Memento15",
      "Quest_Enemy18",
      "Quest_Enemy19",
      "Quest_Enemy20",
    ];

    public List<AcceptedQuest> Accepted { get; } = [];
    public List<string> Done { get; } = [];
    public bool IsDirty { get; private set; }

    public static QuestData Deserialize(SaveSection saveSection)
    {
      QuestData questData = new QuestData();
      using SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset);
      saveReader.ReadTypedArrayProperty(SaveConstants.QuestData, SaveConstants.ByteProperty, out int questDataLength, out _);
      long questDataEnd = saveReader.CurrentPosition - 4 + questDataLength;
      while (saveReader.CurrentPosition < questDataEnd)
      {
        if (!saveReader.TryPeekProperty(out string name, out string type))
        {
          saveReader.VerifyNullPadBytes(4);
          break;
        }

        if (string.Equals(name, AcceptedPropertyName, StringComparison.Ordinal)
          && string.Equals(type, SaveConstants.ArrayProperty, StringComparison.Ordinal))
        {
          questData.Accepted.AddRange(ReadAcceptedArray(saveReader));
        }
        else if (string.Equals(name, DonePropertyName, StringComparison.Ordinal)
          && string.Equals(type, SaveConstants.ArrayProperty, StringComparison.Ordinal))
        {
          questData.Done.AddRange(saveReader.ReadNameArrayProperty(DonePropertyName));
        }
        else
        {
          SkipProperty(saveReader, name, type);
        }
      }

      return questData;
    }

    public void SetAllQuestsDone()
    {
      SetCompletedQuests(AllQuestIds);
    }

    public void SetCompletedQuests(IEnumerable<string> questIds)
    {
      HashSet<string> completed = questIds.ToHashSet(StringComparer.Ordinal);

      Accepted.RemoveAll(quest => completed.Contains(quest.QuestId));
      Done.Clear();
      Done.AddRange(AllQuestIds.Where(completed.Contains));
      IsDirty = true;
    }

    public byte[] Serialize()
    {
      using SaveWriter saveWriter = new SaveWriter();
      saveWriter.WriteArrayProperty(SaveConstants.QuestData, SaveConstants.ByteProperty, out long questDataLengthOffset, out long questDataCountOffset);

      if (Accepted.Count > 0)
      {
        WriteAcceptedArray(saveWriter);
      }

      saveWriter.WriteNameArrayProperty(DonePropertyName, Done);

      saveWriter.WriteLengthPrefixedString(SaveConstants.None);
      saveWriter.Write(0);

      saveWriter.PatchByteArrayLength(questDataLengthOffset, questDataCountOffset);
      return saveWriter.ToArray();
    }

    private static IReadOnlyList<AcceptedQuest> ReadAcceptedArray(SaveReader saveReader)
    {
      List<AcceptedQuest> accepted = [];
      saveReader.ReadArrayProperty(AcceptedPropertyName, out string arrayType, out _, out int count);
      if (!string.Equals(arrayType, SaveConstants.StructProperty, StringComparison.Ordinal))
      {
        throw saveReader.Unexpected($"Accepted quest array type of '{arrayType}' is not correct, expected StructProperty.");
      }

      for (int i = 0; i < count; i++)
      {
        if (!string.Equals(saveReader.PeekLengthPrefixedString(), AcceptedPropertyName, StringComparison.Ordinal))
        {
          break;
        }

        saveReader.ReadStructProperty(AcceptedPropertyName, out string structName, out int structLength, out _);
        if (!string.Equals(structName, AcceptedStructName, StringComparison.Ordinal))
        {
          throw saveReader.Unexpected($"Accepted quest struct type of '{structName}' is not correct, expected {AcceptedStructName}.");
        }

        long structEnd = saveReader.CurrentPosition + structLength;
        AcceptedQuest quest = new AcceptedQuest();
        while (saveReader.CurrentPosition < structEnd)
        {
          if (!saveReader.TryPeekProperty(out string name, out string type))
          {
            break;
          }

          if (string.Equals(name, "QuestID", StringComparison.Ordinal)
            && string.Equals(type, SaveConstants.NameProperty, StringComparison.Ordinal))
          {
            quest.QuestId = saveReader.ReadNameProperty("QuestID");
          }
          else if (string.Equals(name, "EnemyID01", StringComparison.Ordinal)
            && string.Equals(type, SaveConstants.NameProperty, StringComparison.Ordinal))
          {
            quest.EnemyId01 = saveReader.ReadNameProperty("EnemyID01");
          }
          else if (string.Equals(name, "NowKilling", StringComparison.Ordinal)
            && string.Equals(type, SaveConstants.IntProperty, StringComparison.Ordinal))
          {
            quest.NowKilling = saveReader.ReadIntProperty("NowKilling");
          }
          else if (string.Equals(name, "isNew", StringComparison.Ordinal)
            && string.Equals(type, SaveConstants.BoolProperty, StringComparison.Ordinal))
          {
            quest.IsNew = saveReader.ReadBoolProperty("isNew");
          }
          else if (string.Equals(name, "EnemyLocations", StringComparison.Ordinal)
            && string.Equals(type, SaveConstants.ArrayProperty, StringComparison.Ordinal))
          {
            quest.EnemyLocations.AddRange(saveReader.ReadNameArrayProperty("EnemyLocations"));
          }
          else
          {
            SkipProperty(saveReader, name, type);
          }
        }

        saveReader.BaseStream.Position = structEnd;
        accepted.Add(quest);
      }

      return accepted;
    }

    private void WriteAcceptedArray(SaveWriter saveWriter)
    {
      saveWriter.WriteArrayProperty(AcceptedPropertyName, SaveConstants.StructProperty, out long lengthOffset, out long countOffset, count: Accepted.Count);

      foreach (AcceptedQuest quest in Accepted)
      {
        saveWriter.WriteStructProperty(AcceptedPropertyName, AcceptedStructName, Guid.Empty, out long structLengthOffset);
        long structStart = saveWriter.CurrentPosition;

        saveWriter.WriteNameProperty("QuestID", quest.QuestId);
        saveWriter.WriteNameProperty("EnemyID01", quest.EnemyId01);
        saveWriter.WriteIntProperty("NowKilling", quest.NowKilling);
        saveWriter.WriteBoolProperty("isNew", quest.IsNew);
        saveWriter.WriteNameArrayProperty("EnemyLocations", quest.EnemyLocations);
        saveWriter.WriteLengthPrefixedString(SaveConstants.None);

        saveWriter.PatchStructLength(structLengthOffset, structStart);
      }

      saveWriter.PatchArrayLength(lengthOffset, countOffset);
    }

    private static void SkipProperty(SaveReader saveReader, string name, string type)
    {
      switch (type)
      {
        case SaveConstants.FloatProperty:
          saveReader.ReadFloatProperty(name);
          break;
        case SaveConstants.MapProperty:
          saveReader.SkipMapProperty(name);
          break;
        default:
          saveReader.SkipProperty(name, type, SaveConstants.QuestData);
          break;
      }
    }
  }

  public class AcceptedQuest
  {
    public string QuestId { get; set; } = SaveConstants.None;
    public string EnemyId01 { get; set; } = SaveConstants.None;
    public int NowKilling { get; set; }
    public bool IsNew { get; set; }
    public List<string> EnemyLocations { get; } = [];
  }
}
