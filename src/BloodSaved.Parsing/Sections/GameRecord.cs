using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class GameRecord : ISerializableSection<GameRecord>
  {
    private readonly List<SaveSection> _saveSections = new();

    public PcInfoRecord PcInfo { get; set; } = new PcInfoRecord();

    public Dictionary<string, int> TotalBookshelfDiary { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> TotalSpawnFamiliar { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> TotalKill { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> TotalRoomIn { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> TotalItem { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> TotalDropCount { get; set; } = new(StringComparer.Ordinal);

    private readonly HashSet<string> _dirtyMaps = new(StringComparer.Ordinal);

    public int TotalSalesGold { get; set; }

    public int BorrowBooksCount { get; set; }

    public int CookedDishesType { get; set; }

    public string LastEatingDish { get; set; } = string.Empty;

    public int AlchemyCraftCount { get; set; }

    public int AlchemyDismantleCount { get; set; }

    public int QuestClearCount { get; set; }

    public int OpenTreasureBoxCount { get; set; }

    public int DestroyedCandleCount { get; set; }

    public int TotalHairStyleChange { get; set; }

    public int TotalODChairAction { get; set; }

    public int TotalListenFairySong { get; set; }

    public int TotalBrokenWall { get; set; }

    public int TotalRoomInCount { get; set; }

    public int TotalKillCount { get; set; }

  private static readonly string[] CanonicalPropertyOrder =
  [
    SaveConstants.PCInfo,
    SaveConstants.m_TotalSalesGold,
    SaveConstants.m_BorrowBooksCount,
    SaveConstants.m_CookedDishesType,
    SaveConstants.m_EatingDishesTypes,
    SaveConstants.m_LastEatingDish,
    SaveConstants.m_AlchemyCraftCount,
    SaveConstants.m_AlchemyDismantleCount,
    SaveConstants.m_QuestClearCount,
    SaveConstants.m_OpenTreasureBoxCount,
    SaveConstants.m_DestroyedCandleCount,
    SaveConstants.m_TotalItem,
    SaveConstants.m_TotalItemConsumed,
    SaveConstants.m_TotalKill,
    SaveConstants.m_TotalRoomIn,
    SaveConstants.m_TotalBookshelfDiary,
    SaveConstants.m_TotalTipsOpened,
    SaveConstants.m_TotalHairStyleChange,
    SaveConstants.m_TotalODChairAction,
    SaveConstants.m_TotalListenFairySong,
    SaveConstants.m_TotalBrokenWall,
    SaveConstants.m_TotalRoomInCount,
    SaveConstants.m_TotalKillCount,
    SaveConstants.m_TotalSpawnFamiliar,
    SaveConstants.m_TotalDropCount,
  ];

  private static readonly string[] IntProperties =
  [
    SaveConstants.m_TotalSalesGold,
    SaveConstants.m_BorrowBooksCount,
    SaveConstants.m_CookedDishesType,
    SaveConstants.m_AlchemyCraftCount,
    SaveConstants.m_AlchemyDismantleCount,
    SaveConstants.m_QuestClearCount,
    SaveConstants.m_OpenTreasureBoxCount,
    SaveConstants.m_DestroyedCandleCount,
    SaveConstants.m_TotalHairStyleChange,
    SaveConstants.m_TotalODChairAction,
    SaveConstants.m_TotalListenFairySong,
    SaveConstants.m_TotalBrokenWall,
    SaveConstants.m_TotalRoomInCount,
    SaveConstants.m_TotalKillCount,
  ];

    public static GameRecord Deserialize(SaveSection saveSection)
    {
      GameRecord gameRecord = new GameRecord();
      using SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset);
      saveReader.ReadArrayProperty(SaveConstants.GameRecord, out _, out _, out _);

      while (true)
      {
        if (!saveReader.TryPeekProperty(out string name, out string type))
        {
          break;
        }

        if (string.Equals(name, SaveConstants.PCInfo, StringComparison.Ordinal)
          && type == SaveConstants.StructProperty)
        {
          gameRecord.PcInfo = PcInfoRecord.Deserialize(saveReader);
        }
        else if (type == SaveConstants.MapProperty
          && gameRecord.GetNameIntMap(name) is Dictionary<string, int> map)
        {
          //m_TotalDropCount holds structs in real saves, so these three skip a map that is not name to int
          bool skipOtherTypes = name is SaveConstants.m_TotalRoomIn or SaveConstants.m_TotalItem or SaveConstants.m_TotalDropCount;
          ReadNameIntMap(saveReader, name, map, skipOtherTypes);
        }
        else
        {
          switch (type)
          {
            case SaveConstants.IntProperty:
              gameRecord.AssignIntProperty(name, saveReader.ReadIntProperty(name));
              break;
            case SaveConstants.FloatProperty:
              saveReader.ReadFloatProperty(name);
              break;
            case SaveConstants.BoolProperty:
              saveReader.ReadBoolProperty(name);
              break;
            case SaveConstants.NameProperty when string.Equals(name, SaveConstants.m_LastEatingDish, StringComparison.Ordinal):
              gameRecord.LastEatingDish = saveReader.ReadNameProperty(name);
              break;
            case SaveConstants.NameProperty:
              saveReader.ReadNameProperty(name);
              break;
            case SaveConstants.ArrayProperty:
              saveReader.SkipArrayProperty(name);
              break;
            case SaveConstants.MapProperty:
              saveReader.SkipMapProperty(name);
              break;
            case SaveConstants.StructProperty:
              saveReader.SkipStructProperty(name);
              break;
            default:
              throw saveReader.UnexpectedPropertyType(SaveConstants.GameRecord, name, type,
                SaveConstants.IntProperty, SaveConstants.FloatProperty, SaveConstants.BoolProperty, SaveConstants.NameProperty, SaveConstants.ArrayProperty, SaveConstants.MapProperty, SaveConstants.StructProperty);
          }
        }

        gameRecord._saveSections.Add(saveReader.CloneSectionFromCheckpoint(name, type));
      }

      saveReader.VerifyNullPadBytes(4);

      saveReader.VerifyEndOfElement(nameof(GameRecord));

      return gameRecord;
    }

    public byte[] Serialize()
    {
      using SaveWriter saveWriter = new SaveWriter();
      saveWriter.WriteArrayProperty(SaveConstants.GameRecord, SaveConstants.ByteProperty, out long gameRecordLengthOffset, out long gameRecordCountOffset);



      OrderedPropertyWriter.Write(
        saveWriter,
        _saveSections,
        CanonicalPropertyOrder,
        ShouldSynthesizeProperty,
        ShouldRewriteProperty,
        propertyName => WriteKnownProperty(saveWriter, propertyName));

      saveWriter.WriteLengthPrefixedString(SaveConstants.None);
      saveWriter.Write(0);

      saveWriter.PatchByteArrayLength(gameRecordLengthOffset, gameRecordCountOffset);

      return saveWriter.ToArray();
    }

    private bool ShouldSynthesizeProperty(string propertyName)
    {
      if (string.Equals(propertyName, SaveConstants.PCInfo, StringComparison.Ordinal))
      {
        return PcInfo.HasSerializableData;
      }

      return GetNameIntMap(propertyName) is Dictionary<string, int> map
        ? map.Count > 0
        : GetIntProperty(propertyName) != 0;
    }

    private bool ShouldRewriteProperty(string propertyName)
    {
      return string.Equals(propertyName, SaveConstants.PCInfo, StringComparison.Ordinal)
        || _dirtyMaps.Contains(propertyName)
        || IntProperties.Contains(propertyName, StringComparer.Ordinal);
    }

    private void WriteKnownProperty(SaveWriter saveWriter, string propertyName)
    {
      if (string.Equals(propertyName, SaveConstants.PCInfo, StringComparison.Ordinal))
      {
        saveWriter.Write(PcInfo.Serialize());
      }
      else if (GetNameIntMap(propertyName) is Dictionary<string, int> map)
      {
        WriteNameIntMapProperty(saveWriter, propertyName, map);
      }
      else
      {
        saveWriter.WriteIntProperty(propertyName, GetIntProperty(propertyName));
      }
    }

    private Dictionary<string, int>? GetNameIntMap(string propertyName)
    {
      return propertyName switch
      {
        SaveConstants.m_TotalBookshelfDiary => TotalBookshelfDiary,
        SaveConstants.m_TotalSpawnFamiliar => TotalSpawnFamiliar,
        SaveConstants.m_TotalKill => TotalKill,
        SaveConstants.m_TotalRoomIn => TotalRoomIn,
        SaveConstants.m_TotalItem => TotalItem,
        SaveConstants.m_TotalDropCount => TotalDropCount,
        _ => null,
      };
    }

    private int GetIntProperty(string propertyName)
    {
      return propertyName switch
      {
        SaveConstants.m_TotalSalesGold => TotalSalesGold,
        SaveConstants.m_BorrowBooksCount => BorrowBooksCount,
        SaveConstants.m_CookedDishesType => CookedDishesType,
        SaveConstants.m_AlchemyCraftCount => AlchemyCraftCount,
        SaveConstants.m_AlchemyDismantleCount => AlchemyDismantleCount,
        SaveConstants.m_QuestClearCount => QuestClearCount,
        SaveConstants.m_OpenTreasureBoxCount => OpenTreasureBoxCount,
        SaveConstants.m_DestroyedCandleCount => DestroyedCandleCount,
        SaveConstants.m_TotalHairStyleChange => TotalHairStyleChange,
        SaveConstants.m_TotalODChairAction => TotalODChairAction,
        SaveConstants.m_TotalListenFairySong => TotalListenFairySong,
        SaveConstants.m_TotalBrokenWall => TotalBrokenWall,
        SaveConstants.m_TotalRoomInCount => TotalRoomInCount,
        SaveConstants.m_TotalKillCount => TotalKillCount,
        _ => 0,
      };
    }

    private static void ReadNameIntMap(
      SaveReader saveReader,
      string propertyName,
      Dictionary<string, int> target,
      bool skipOtherTypes)
    {
      saveReader.ReadMapProperty(propertyName, out string keyType, out string valueType, out int length, out int count);
      if (skipOtherTypes
        && (!string.Equals(keyType, SaveConstants.NameProperty, StringComparison.Ordinal)
          || !string.Equals(valueType, SaveConstants.IntProperty, StringComparison.Ordinal)))
      {
        saveReader.Skip(length - 8);
        return;
      }

      for (int i = 0; i < count; i++)
      {
        string key = saveReader.ReadLengthPrefixedString();
        int value = saveReader.ReadInt32();
        target[key] = value;
      }
    }

    private static void WriteNameIntMapProperty(
      SaveWriter saveWriter,
      string propertyName,
      Dictionary<string, int> entries)
    {
      saveWriter.WriteMapProperty(propertyName, SaveConstants.NameProperty,
        SaveConstants.IntProperty, out long mapLengthOffset, out long mapCountOffset, count: entries.Count);

      foreach (KeyValuePair<string, int> entry in entries)
      {
        saveWriter.WriteLengthPrefixedString(entry.Key);
        saveWriter.Write(entry.Value);
      }

      saveWriter.PatchMapLength(mapLengthOffset, mapCountOffset);
    }

    public int UniqueFamiliarsSummonedCount => TotalSpawnFamiliar.Count;

    public int DiscoveredDemonsCount => TotalKill.Keys.Count(GameRecordArchiveStatKeys.DemonKillKeys.Contains);

    public static IReadOnlyList<string> AllDemonKeys => GameRecordArchiveStatKeys.DemonKillKeys;

    public void SetUniqueFamiliarsSummonedCount(int count)
    {
      count = Math.Clamp(count, 0, GameRecordArchiveStatKeys.MaxUniqueFamiliarsSummoned);
      _dirtyMaps.Add(SaveConstants.m_TotalSpawnFamiliar);
      SetArchiveEntryCount(
        TotalSpawnFamiliar,
        GameRecordArchiveStatKeys.FamiliarSpawnKeys,
        count,
        defaultValue: 1);
    }

    public void SetAllDemonsDiscovered()
    {
      SetDiscoveredDemons(GameRecordArchiveStatKeys.DemonKillKeys);
    }

    public void SetDiscoveredDemons(IEnumerable<string> demonKeys)
    {
      _dirtyMaps.Add(SaveConstants.m_TotalKill);
      HashSet<string> discovered = demonKeys
        .Where(GameRecordArchiveStatKeys.DemonKillKeys.Contains)
        .ToHashSet(StringComparer.Ordinal);
      HashSet<string> archiveKeys = GameRecordArchiveStatKeys.GetDemonArchiveKeysForDemons(discovered)
        .ToHashSet(StringComparer.Ordinal);

      foreach (string key in GameRecordArchiveStatKeys.DemonArchiveKeys.Where(key => !archiveKeys.Contains(key)))
      {
        TotalKill.Remove(key);
      }

      foreach (string key in archiveKeys)
      {
        TotalKill[key] = TotalKill.TryGetValue(key, out int existing) && existing > 0 ? existing : 1;
      }

      foreach (string shardItemKey in GameRecordArchiveStatKeys.GetShardItemKeysForDemons(discovered))
      {
        if (!TotalItem.ContainsKey(shardItemKey))
        {
          TotalItem[shardItemKey] = 1;
          _dirtyMaps.Add(SaveConstants.m_TotalItem);
        }
      }

      TotalKillCount = Math.Max(TotalKillCount, discovered.Count);
    }

    public void SetAllRoomsVisited()
    {
      _dirtyMaps.Add(SaveConstants.m_TotalRoomIn);
      foreach (string roomName in RoomMasterRoomNames.CompleteRoomInfoRooms.Distinct(StringComparer.Ordinal))
      {
        TotalRoomIn[roomName] = TotalRoomIn.TryGetValue(roomName, out int existing) && existing > 0 ? existing : 1;
      }

      TotalRoomInCount = Math.Max(TotalRoomInCount, TotalRoomIn.Count);
    }

    private static void SetArchiveEntryCount(
      Dictionary<string, int> target,
      IReadOnlyList<string> canonicalKeys,
      int count,
      int defaultValue)
    {
      if (count < 0)
      {
        throw new ArgumentOutOfRangeException(nameof(count));
      }

      HashSet<string> retainedKeys = canonicalKeys.Take(count).ToHashSet(StringComparer.Ordinal);
      foreach (string key in canonicalKeys.Skip(count).Where(target.ContainsKey).ToArray())
      {
        target.Remove(key);
      }

      for (int i = 0; i < count && i < canonicalKeys.Count; i++)
      {
        string key = canonicalKeys[i];
        target[key] = target.TryGetValue(key, out int existing) && existing > 0 ? existing : defaultValue;
      }
    }

    private void AssignIntProperty(string name, int value)
    {
      switch (name)
      {
        case SaveConstants.m_TotalSalesGold:
          TotalSalesGold = value;
          break;
        case SaveConstants.m_BorrowBooksCount:
          BorrowBooksCount = value;
          break;
        case SaveConstants.m_CookedDishesType:
          CookedDishesType = value;
          break;
        case SaveConstants.m_AlchemyCraftCount:
          AlchemyCraftCount = value;
          break;
        case SaveConstants.m_AlchemyDismantleCount:
          AlchemyDismantleCount = value;
          break;
        case SaveConstants.m_QuestClearCount:
          QuestClearCount = value;
          break;
        case SaveConstants.m_OpenTreasureBoxCount:
          OpenTreasureBoxCount = value;
          break;
        case SaveConstants.m_DestroyedCandleCount:
          DestroyedCandleCount = value;
          break;
        case SaveConstants.m_TotalHairStyleChange:
          TotalHairStyleChange = value;
          break;
        case SaveConstants.m_TotalODChairAction:
          TotalODChairAction = value;
          break;
        case SaveConstants.m_TotalListenFairySong:
          TotalListenFairySong = value;
          break;
        case SaveConstants.m_TotalBrokenWall:
          TotalBrokenWall = value;
          break;
        case SaveConstants.m_TotalRoomInCount:
          TotalRoomInCount = value;
          break;
        case SaveConstants.m_TotalKillCount:
          TotalKillCount = value;
          break;
      }
    }

    public Dictionary<ArtsId, int> GetArtsCodexOpenCounts()
    {
      Dictionary<ArtsId, int> artsCounts = new();
      foreach (KeyValuePair<string, int> entry in TotalBookshelfDiary)
      {
        if (ArtsIdExtensions.TryParseArtsIdKey(entry.Key, out ArtsId artsId))
        {
          artsCounts[artsId] = entry.Value;
        }
      }

      return artsCounts;
    }

    public int GetArtsUseCount(TechniqueCommandSlot slot)
    {
      ArtsId? artsId = slot.GetArtsId();
      return artsId.HasValue ? GetArtsUseCount(artsId.Value) : 0;
    }

    public int GetArtsExperience(TechniqueCommandSlot slot)
    {
      ArtsId? artsId = slot.GetArtsId();
      return artsId.HasValue ? GetArtsExperience(artsId.Value) : 0;
    }

    public void SetArtsUseCount(TechniqueCommandSlot slot, int useCount)
    {
      ArtsId? artsId = slot.GetArtsId();
      if (artsId.HasValue)
      {
        SetArtsUseCount(artsId.Value, useCount);
      }
    }

    public void SetArtsExperience(TechniqueCommandSlot slot, int experience)
    {
      ArtsId? artsId = slot.GetArtsId();
      if (artsId.HasValue)
      {
        SetArtsExperience(artsId.Value, experience);
      }
    }

    public int GetArtsUseCount(ArtsId artsId)
    {
      return PcInfo.ArtsUseNum[artsId.GetArrayIndex()];
    }

    public int GetArtsExperience(ArtsId artsId)
    {
      return PcInfo.ArtsExperience[artsId.GetArrayIndex()];
    }

    public int GetArtsCodexOpenCount(ArtsId artsId)
    {
      if (!artsId.HasCodexKey())
      {
        return 0;
      }

      string key = artsId.GetArtsIdKey();
      return TotalBookshelfDiary.TryGetValue(key, out int count) ? count : 0;
    }

    public void SetArtsCodexOpenCount(ArtsId artsId, int count)
    {
      if (!artsId.HasCodexKey())
      {
        return;
      }

      string key = artsId.GetArtsIdKey();
      if (count <= 0)
      {
        if (TotalBookshelfDiary.Remove(key))
        {
          _dirtyMaps.Add(SaveConstants.m_TotalBookshelfDiary);
        }

        return;
      }

      _dirtyMaps.Add(SaveConstants.m_TotalBookshelfDiary);
      TotalBookshelfDiary[key] = count;
    }

    public void EnsureArtsKnown(ArtsId artsId)
    {
      if (GetArtsUseCount(artsId) < 1)
      {
        SetArtsUseCount(artsId, 1);
        return;
      }

      EnsureArtsCodexOpen(artsId);
    }

    public void SetArtsUseCount(ArtsId artsId, int useCount)
    {
      PcInfo.ArtsUseNum[artsId.GetArrayIndex()] = useCount;
      if (useCount > 0)
      {
        EnsureArtsCodexOpen(artsId);
      }
    }

    public void SetArtsExperience(ArtsId artsId, int experience)
    {
      PcInfo.ArtsExperience[artsId.GetArrayIndex()] = experience;
      if (experience > 0)
      {
        EnsureArtsKnown(artsId);
      }
    }

    public bool IsArtsMastered(ArtsId artsId)
    {
      return TechniqueConstants.IsMasteredExperience(artsId, GetArtsExperience(artsId));
    }

    public void SetArtsMastered(ArtsId artsId, bool mastered)
    {
      if (!artsId.HasMastery())
      {
        return;
      }

      if (mastered)
      {
        TechniqueNativeMasteredValues.TryGet(artsId, out int useCount, out int experience);
        SetArtsUseCount(artsId, useCount);
        PcInfo.ArtsExperience[artsId.GetArrayIndex()] = experience;
        EnsureArtsCodexOpen(artsId);
        return;
      }

      SetArtsUseCount(artsId, 0);
      SetArtsExperience(artsId, 0);
    }

    private void EnsureArtsCodexOpen(ArtsId artsId)
    {
      if (artsId.HasCodexKey() && GetArtsCodexOpenCount(artsId) < 1)
      {
        SetArtsCodexOpenCount(artsId, 1);
      }
    }
  }
}
