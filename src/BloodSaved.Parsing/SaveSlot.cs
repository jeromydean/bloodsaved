using System.Security.Cryptography;
using System.Text;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing
{
  public class SaveSlot
  {
    private static readonly IReadOnlyList<byte> s_cipherKey = [0x3a, 0x3b, 0x3c, 0x3d, 0x3e, 0x3f, 0x40, 0x41, 0x42, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4a, 0x4b, 0x4c, 0x4d, 0x4e, 0x4f, 0x50, 0x51, 0x52, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59, 0x5a, 0x5b, 0x5c, 0x5d, 0x5e, 0x5f, 0x60, 0x61, 0x62, 0x63, 0x64, 0x65, 0x66, 0x67, 0x68, 0x69, 0x6a, 0x6b, 0x6c, 0x6d, 0x6e, 0x6f, 0x70, 0x71, 0x72, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79, 0x7a, 0x7b, 0x7c, 0x7d, 0x7e, 0x7f, 0x80, 0x81, 0x82, 0x83, 0x84, 0x85, 0x86, 0x87, 0x88, 0x89, 0x8a, 0x8b, 0x8c, 0x8d, 0x8e, 0x8f, 0x90, 0x91, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97, 0x98, 0x99, 0x9a, 0x9b, 0x9c, 0x9d, 0x9e, 0x9f, 0xa0, 0xa1, 0xa2, 0xa3, 0xa4, 0xa5, 0xa6, 0xa7, 0xa8, 0xa9, 0xaa, 0xab, 0xac, 0xad, 0xae, 0xaf, 0xb0, 0xb1, 0xb2, 0xb3, 0xb4, 0xb5, 0xb6, 0xb7, 0xb8, 0xb9, 0xba, 0xbb, 0xbc, 0xbd, 0xbe, 0xbf, 0xc0, 0xc1, 0xc2, 0xc3, 0xc4, 0xc5, 0xc6, 0xc7, 0xc8, 0xc9, 0xca, 0xcb, 0xcc, 0xcd, 0xce, 0xcf, 0xd0, 0xd1, 0xd2, 0xd3, 0xd4, 0xd5, 0xd6, 0xd7, 0xd8, 0xd9, 0xda, 0xdb, 0xdc, 0xdd, 0xde, 0xdf, 0xe0, 0xe1, 0xe2, 0xe3, 0xe4, 0xe5, 0xe6, 0xe7, 0xe8, 0xe9, 0xea, 0xeb, 0xec, 0xed, 0xee, 0xef, 0xf0, 0xf1, 0xf2, 0xf3, 0xf4, 0xf5, 0xf6, 0xf7, 0xf8, 0xf9, 0xfa, 0xfb, 0xfc, 0xfd, 0xfe, 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x0f, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1a, 0x1b, 0x1c, 0x1d, 0x1e, 0x1f, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x29, 0x2a, 0x2b, 0x2c, 0x2d, 0x2e, 0x2f, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39];
    private static readonly IReadOnlyList<byte> s_cipheredPreamble = [0x7d, 0x6d, 0x7d, 0x6e];
    private static readonly IReadOnlyList<byte> s_plainPreamble = [0x47, 0x56, 0x41, 0x53];

    //sections the editor can create in saves that lack them, in the order they are written
    private static readonly string[] s_creatableSections =
    [
      "m_RoomInfo",
      VisitedArea.SectionName,
      SaveConstants.EventListenerManager,
      SaveConstants.GraveManager,
      SaveConstants.QuestData,
      SaveConstants.ScenarioFlags
    ];

    //the members set to null! are always set by Load, which is the only way to get an instance
    private Header _header = null!;
    private string _saveClassName = null!;
    private List<SaveSection> _saveSections;
    private bool _isEncrypted = false;
    private byte[] _checksum = null!;
    private bool _validChecksum = false;
    private bool _traverseSectionDirty;


    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public CompletedTutorials? CompletedTutorials
    {
      get;
      private set;
    }

    public StatusData StatusData
    {
      get;
      private set;
    } = null!;

    public Info Info
    {
      get;
      private set;
    } = null!;

    public InventoryData Inventory
    {
      get;
      private set;
    } = null!;

    public ShardPossession ShardPossession
    {
      get;
      private set;
    } = null!;

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public m_RoomInfo? m_RoomInfo
    {
      get;
      private set;
    }

    public m_Traverse m_Traverse
    {
      get;
      private set;
    } = null!;

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public VisitedArea? VisitedArea
    {
      get;
      private set;
    }

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public GameRecord? GameRecord
    {
      get;
      private set;
    }

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public GraveManager? GraveManager
    {
      get;
      private set;
    }

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public EventListenerManager? EventListenerManager
    {
      get;
      private set;
    }

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public QuestData? QuestData
    {
      get;
      private set;
    }

    /// <summary>Null when the save lacks this section, as early-game saves do.</summary>
    public ScenarioFlags? ScenarioFlags
    {
      get;
      private set;
    }

    private SaveSlot()
    {
      _saveSections = new List<SaveSection>();
    }

    public string GenerateSvgMap()
    {

      int dataHeight = 100;
      int roomHeight = 10;
      int roomWidth = 20;

      int minXRoom = 2;
      int maxXRoom = 119;
      int minYRoom = 22;

      int mapWidth = minXRoom + maxXRoom + 1;

      StringBuilder svgBuilder = new StringBuilder();
      svgBuilder.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{mapWidth * roomWidth}"" height=""{dataHeight * roomHeight}"" style=""background-color: #000000;"">");
      svgBuilder.AppendLine(@"  <defs>
        <linearGradient id=""completed"" x1=""0%"" x2=""0%"" y1=""0%"" y2=""100%"">
          <stop offset=""0%"" stop-color=""green"" />
          <stop offset=""100%"" stop-color=""white"" />
        </linearGradient>
        <linearGradient id=""missing"" x1=""0%"" x2=""0%"" y1=""0%"" y2=""100%"">
          <stop offset=""0%"" stop-color=""red"" />
          <stop offset=""100%"" stop-color=""white"" />
        </linearGradient>
      </defs>");

      foreach (MapRoom room in GetMapRooms())
      {
        svgBuilder.AppendLine($@"<rect width=""{roomWidth}"" height=""{roomHeight}"" x=""{room.X * roomWidth}"" y=""{room.Y * roomHeight}"" fill=""url(#{(room.IsDiscovered ? "completed" : "missing")})"" style=""stroke-width:1;stroke:{(room.IsDiscovered ? "#ffffff" : "#ff0000")};"" />");
      }

      int traversedRoomCount = GetTraversedRoomCount();
      svgBuilder.AppendLine($@"<text x=""{roomWidth * 10}"" y=""{roomHeight * minYRoom}"" fill=""#ffffff"" font-size=""30"">{traversedRoomCount}/{SaveConstants.TotalRooms} - {(traversedRoomCount / (double)SaveConstants.TotalRooms).ToString("P2")}</text>");
      svgBuilder.AppendLine(@"</svg>");
      string mapSvgData = svgBuilder.ToString();
      return mapSvgData;
    }

    /// <summary>Lists every map cell that has a room. X counts from the left and Y from the top.</summary>
    public IReadOnlyList<MapRoom> GetMapRooms()
    {
      const int dataWidth = 200;
      const int dataHeight = 100;

      List<MapRoom> rooms = new List<MapRoom>(SaveConstants.TotalRooms);
      for (int i = 0; i < SaveConstants.CompleteMap.Length; i++)
      {
        if (SaveConstants.CompleteMap[i] != 0)
        {
          rooms.Add(new MapRoom(i, i % dataWidth, dataHeight - (i / dataWidth) - 1, m_Traverse.TraverseData[i] != 0));
        }
      }

      return rooms;
    }

    public int GetTraversedRoomCount()
    {
      return GetMapRooms().Count(room => room.IsDiscovered);
    }

    public void SetMapFullyDiscovered()
    {
      m_RoomInfo ??= new m_RoomInfo();
      VisitedArea ??= new VisitedArea();
      m_Traverse.SetFullyDiscovered();
      m_RoomInfo.SetCompletedRooms(RoomMasterRoomNames.CompleteRoomInfoRooms);
      VisitedArea.SetAllAreasVisited();
      GameRecord?.SetAllRoomsVisited();
      _traverseSectionDirty = true;
    }

    public bool SetMapRoomDiscovered(int roomIndex, bool isDiscovered)
    {
      bool previousState = m_Traverse.SetRoomDiscovered(roomIndex, isDiscovered);
      _traverseSectionDirty |= previousState != isDiscovered;
      return previousState;
    }

    public byte[] GetTraverseSectionData()
    {
      return _saveSections.Single(s => s.Name == "m_Traverse").Data;
    }

    public static byte[] Crypt(byte[] data)
    {
      byte[] crypted = new byte[data.Length];
      data.CopyTo(crypted, 0);

      for (int i = 0; i < crypted.Length; i++)
      {
        int keyIndex = i % s_cipherKey.Count;
        crypted[i] ^= s_cipherKey[keyIndex];
      }
      return crypted;
    }

    public static SaveSlot Load(string filename)
    {
      SaveSlot saveSlot = new SaveSlot();

      byte[] saveData = File.ReadAllBytes(filename);
      byte[] fileStart = saveData.Take(4).ToArray();

      //validate checksum
      using (MD5 md5 = MD5.Create())
      {
        saveSlot._isEncrypted = Enumerable.SequenceEqual(s_cipheredPreamble, saveData.Take(4));
        saveSlot._checksum = saveData.Skip(saveData.Length - 16).ToArray();

        byte[] validChecksum = md5.ComputeHash(saveData.Take(saveData.Length - 16).ToArray());

        saveSlot._validChecksum = Enumerable.SequenceEqual(validChecksum, saveSlot._checksum);
      }

      //decrypt the data if needed
      if (saveSlot._isEncrypted)
      {
        saveData = Crypt(saveData);
      }

      if (!Enumerable.SequenceEqual(s_plainPreamble, saveData.Take(4)))
      {
        throw new InvalidDataException($"Expected the file to start with {{{s_plainPreamble.ToArray().ToHexString()}}}, or {{{s_cipheredPreamble.ToArray().ToHexString()}}} if encrypted, but read {{{fileStart.ToHexString()}}}.");
      }

      using (SaveReader saveReader = new SaveReader(saveData))
      {
        saveReader.SetCheckpoint();

        //skip preamble
        saveReader.Skip(4);

        saveSlot._header = saveReader.ReadHeader();

        saveSlot._saveClassName = saveReader.ReadLengthPrefixedString();

        saveSlot._saveSections.Add(new SaveSection
        {
          Name = "Header",
          StartOffset = 0,
          EndOffset = saveReader.BaseStream.Position,
          Data = saveReader.CloneFromCheckpoint()
        });

        while (true)
        {
          if (!saveReader.TryPeekProperty(out string name, out string type))
          {
            break;
          }

          switch (type)
          {
            case SaveConstants.StructProperty:
              saveReader.SkipStructProperty(name);
              break;
            case SaveConstants.BoolProperty:
              saveReader.ReadBoolProperty(name);
              break;
            case SaveConstants.NameProperty:
              saveReader.ReadNameProperty(name);
              break;
            case SaveConstants.FloatProperty:
              saveReader.ReadFloatProperty(name);
              break;
            case SaveConstants.MapProperty:
              saveReader.SkipMapProperty(name);
              break;
            case SaveConstants.ArrayProperty:
              saveReader.SkipArrayProperty(name);
              break;
            case SaveConstants.UInt32Property:
              saveReader.ReadLengthPrefixedString();//name
              saveReader.ReadLengthPrefixedString();//type
              saveReader.ReadBytes(13);
              break;
            default:
              throw saveReader.UnexpectedPropertyType("the save", name, type,
                SaveConstants.StructProperty, SaveConstants.BoolProperty, SaveConstants.NameProperty, SaveConstants.FloatProperty, SaveConstants.MapProperty, SaveConstants.ArrayProperty, SaveConstants.UInt32Property);
          }

          saveSlot._saveSections.Add(saveReader.CloneSectionFromCheckpoint(name, type));
        }

        saveReader.VerifyNullPadBytes(4);
        saveReader.ReadBytes(16);

        if (!saveReader.EndOfStream)
        {
          throw saveReader.Unexpected("Expected end of save data.");
        }
      }

      saveSlot.Info = Info.Deserialize(saveSlot.GetRequiredSection(SaveConstants.Info));

      if (saveSlot.FindSection(SaveConstants.CompletedTutorials) is SaveSection completedTutorialsSection)
      {
        saveSlot.CompletedTutorials = CompletedTutorials.Deserialize(completedTutorialsSection);
      }

      if (saveSlot.FindSection("m_RoomInfo") is SaveSection roomInfoSection)
      {
        saveSlot.m_RoomInfo = m_RoomInfo.Deserialize(roomInfoSection);
      }

      if (saveSlot.FindSection(VisitedArea.SectionName) is SaveSection visitedAreaSection)
      {
        saveSlot.VisitedArea = VisitedArea.Deserialize(visitedAreaSection);
      }

      //map data
      saveSlot.m_Traverse = m_Traverse.Deserialize(saveSlot.GetRequiredSection("m_Traverse"));

      //total experience, etc.
      saveSlot.StatusData = StatusData.Deserialize(saveSlot.GetRequiredSection(SaveConstants.StatusData));

      saveSlot.Inventory = InventoryData.Deserialize(saveSlot.GetRequiredSection(SaveConstants.InventoryData));

      saveSlot.ShardPossession = ShardPossession.Deserialize(saveSlot.GetRequiredSection(SaveConstants.ShardPossession));

      if (saveSlot.FindSection(SaveConstants.GameRecord) is SaveSection gameRecordSection)
      {
        saveSlot.GameRecord = GameRecord.Deserialize(gameRecordSection);
      }

      if (saveSlot.FindSection(SaveConstants.EventListenerManager) is SaveSection eventListenerManagerSection)
      {
        saveSlot.EventListenerManager = EventListenerManager.Deserialize(eventListenerManagerSection);
      }

      if (saveSlot.FindSection(SaveConstants.GraveManager) is SaveSection graveManagerSection)
      {
        saveSlot.GraveManager = GraveManager.Deserialize(graveManagerSection);
      }

      if (saveSlot.FindSection(SaveConstants.QuestData) is SaveSection questDataSection)
      {
        saveSlot.QuestData = QuestData.Deserialize(questDataSection);
      }

      if (saveSlot.FindSection(SaveConstants.ScenarioFlags) is SaveSection scenarioFlagsSection)
      {
        saveSlot.ScenarioFlags = ScenarioFlags.Deserialize(scenarioFlagsSection);
      }

      return saveSlot;
    }

    private SaveSection GetRequiredSection(string name)
    {
      return FindSection(name)
        ?? throw new InvalidDataException($"Expected a '{name}' section, but the save doesn't have one.");
    }

    private SaveSection? FindSection(string name)
    {
      return _saveSections.SingleOrDefault(s => s.Name == name);
    }

    public void Save(string filename,
      bool? forceEncryption = null)
    {
      using (FileStream stream = new FileStream(filename, FileMode.Create, FileAccess.ReadWrite))
      {
        Save(stream, forceEncryption);
      }
    }

    public void Save(Stream stream,
      bool? forceEncryption = null)
    {
      byte[] savedata;
      using (SaveWriter writer = new SaveWriter())
      {
        HashSet<string> presentSections = _saveSections
          .Select(section => section.Name)
          .ToHashSet(StringComparer.Ordinal);
        HashSet<string> synthesizedSections = new(StringComparer.Ordinal);

        foreach (SaveSection section in _saveSections)
        {
          WriteSynthesizedTopLevelSectionsBefore(writer, section.Name, presentSections, synthesizedSections);

          switch (section.Name)
          {
            case SaveConstants.Info:
              writer.Write(Info.Serialize());
              break;
            case SaveConstants.StatusData:
              writer.Write(StatusData.Serialize());
              break;
            case SaveConstants.CompletedTutorials:
              writer.Write(CompletedTutorials!.Serialize());
              break;
            case SaveConstants.InventoryData:
              writer.Write(Inventory.Serialize());
              break;
            case SaveConstants.ShardPossession:
              writer.Write(ShardPossession.Serialize());
              break;
            case SaveConstants.GameRecord:
              writer.Write(GameRecord!.Serialize());
              break;
            case "m_Traverse":
              writer.Write(_traverseSectionDirty ? m_Traverse.Serialize() : section.Data);
              break;
            default:
              writer.Write(SerializeIfDirty(section.Name) ?? section.Data);
              break;
          }
        }

        WriteSynthesizedTopLevelSectionsBefore(writer, nextSectionName: null, presentSections, synthesizedSections);

        writer.WriteLengthPrefixedString(SaveConstants.None);
        writer.Write(0);

        savedata = writer.ToArray();
      }

      bool encrypt = forceEncryption.HasValue ? forceEncryption.Value : _isEncrypted;

      byte[] encryptedSaveData = Crypt(savedata);
      byte[] checksum = new byte[16];
      byte[] encryptedChecksum = new byte[16];
      using (MD5 md5 = MD5.Create())
      {
        encryptedChecksum = md5.ComputeHash(encryptedSaveData);
        checksum = md5.ComputeHash(savedata);
        //checksum = Crypt(savedata.Concat(encryptedChecksum).ToArray()).Skip(savedata.Length - 16).ToArray();
      }

      using (BinaryWriter writer = new BinaryWriter(stream))
      {
        writer.Write(encrypt ? encryptedSaveData : savedata);
        writer.Write(encrypt ? encryptedChecksum : checksum);
      }
    }

    public void AddAll()
    {
      //add all items
      AddOrUpdateInventory(Enum.GetValues<ItemId>()
        .Where(i => i.GetCategory() <= ItemCategory.Book)
        .Select(itemId => new InventoryItem
        {
          ItemId = itemId,
          Quantity = 999,
          FlagBytes = InventoryFlagBytes.DefaultForAddAll(itemId)
        }));

      //add all shards
      AddOrUpdateInventory(Enum.GetValues<ItemId>()
        .Where(i => i.GetCategory() >= ItemCategory.ConjureShards
        && i.GetCategory() <= ItemCategory.FamiliarShards)
        .Select(itemId => new Shard
        {
          ItemId = itemId,
          Quantity = 999,
          Rank = 999,
          RankValue = 50f,
          GradeValue = 50f
        }));

      //add all skills
      AddOrUpdateInventory(Enum.GetValues<ItemId>()
        .Where(i => i.GetCategory() == ItemCategory.SkillShards)
        .Select(itemId => new SkillShard
        {
          ItemId = itemId,
          Quantity = 999,
          Rank = 999,
          RankValue = 50f,
          GradeValue = 50f
        }));
    }

    public void CompleteAllQuests()
    {
      SetCompletedQuests(QuestData.AllQuestIds);
    }

    public void SetCompletedQuests(IEnumerable<string> questIds)
    {
      QuestData ??= new QuestData();
      GraveManager ??= new GraveManager();
      EventListenerManager ??= new EventListenerManager();
      ScenarioFlags ??= new ScenarioFlags();

      string[] completedQuestIds = questIds
        .Where(QuestData.AllQuestIds.Contains)
        .Distinct(StringComparer.Ordinal)
        .ToArray();

      QuestData.SetCompletedQuests(completedQuestIds);
      GraveManager.SetCompletedMementos(completedQuestIds);
      EventListenerManager.EnsureQuestCompletionState();
      ScenarioFlags.UnlockQuestArchiveEntries(completedQuestIds);

      if (GameRecord != null)
      {
        GameRecord.QuestClearCount = completedQuestIds.Length;
      }
    }

    private void WriteSynthesizedTopLevelSectionsBefore(
      SaveWriter writer,
      string? nextSectionName,
      HashSet<string> presentSections,
      HashSet<string> synthesizedSections)
    {
      int nextOrder = GetTopLevelSectionOrder(nextSectionName);
      foreach (string sectionName in s_creatableSections)
      {
        if (GetTopLevelSectionOrder(sectionName) >= nextOrder
          || presentSections.Contains(sectionName)
          || synthesizedSections.Contains(sectionName))
        {
          continue;
        }

        if (SerializeIfDirty(sectionName) is byte[] data)
        {
          writer.Write(data);
          synthesizedSections.Add(sectionName);
        }
      }
    }

    /// <summary>Returns null for a section that has no changes or doesn't track them; its original bytes must be kept.</summary>
    private byte[]? SerializeIfDirty(string sectionName)
    {
      return sectionName switch
      {
        "m_RoomInfo" when m_RoomInfo?.IsDirty == true => m_RoomInfo.Serialize(),
        VisitedArea.SectionName when VisitedArea?.IsDirty == true => VisitedArea.Serialize(),
        SaveConstants.EventListenerManager when EventListenerManager?.IsDirty == true => EventListenerManager.Serialize(),
        SaveConstants.GraveManager when GraveManager?.IsDirty == true => GraveManager.Serialize(),
        SaveConstants.QuestData when QuestData?.IsDirty == true => QuestData.Serialize(),
        SaveConstants.ScenarioFlags when ScenarioFlags?.IsDirty == true => ScenarioFlags.Serialize(),
        _ => null,
      };
    }

    private static int GetTopLevelSectionOrder(string? sectionName)
    {
      if (string.Equals(sectionName, "Header", StringComparison.Ordinal))
      {
        return -1;
      }

      return Enum.TryParse(sectionName, out BloodSaved.Parsing.Enums.Sections section)
        ? (int)section
        : int.MaxValue;
    }

    public void AddOrUpdateInventory(params IItem[] items)
    {
      AddOrUpdateInventory((IEnumerable<IItem>)items);
    }

    public void AddOrUpdateInventory(IEnumerable<IItem> items)
    {
      foreach (IItem item in items)
      {
        if (item is not InventoryItem inventoryItem)
        {
          throw new ArgumentException($"Inventory updates require {nameof(InventoryItem)} instances.", nameof(items));
        }

        ApplyInventoryItemUpdate(inventoryItem);

        if (item is SkillShard skillShard)
        {
          ApplySkillShardUpdate(skillShard);
        }
        else if (item is Shard shard)
        {
          ApplyShardUpdate(shard);
        }
      }
    }

    /// <summary>
    /// Unlocks or removes an ability of Bloodless by adding or removing its material. An ability that is
    /// already unlocked keeps its item as it is.
    /// </summary>
    public void SetBloodlessAbility(BloodlessAbility ability, bool isUnlocked)
    {
      if (Info.PlayerType != EPBGameModePlayer.Bloodless)
      {
        throw new InvalidOperationException($"Only saves played as Bloodless have these abilities, but this one is played as {Info.PlayerType}.");
      }

      if (!isUnlocked)
      {
        Inventory.Items.RemoveAll(item => item.ItemId == ability.Material);
      }
      else if (!Inventory.Items.Any(item => item.ItemId == ability.Material && item.Quantity > 0))
      {
        AddOrUpdateInventory(new InventoryItem { ItemId = ability.Material, Quantity = 1 });
      }
    }

    private void ApplyInventoryItemUpdate(InventoryItem item)
    {
      InventoryItem? existingItem = Inventory.Items.SingleOrDefault(i => i.ItemId == item.ItemId);
      if (existingItem == null)
      {
        if (item.ItemId.GetCategory() != ItemCategory.SkillShards)
        {
          item.FlagBytes = InventoryFlagBytes.ResolveForInventoryItem(item.ItemId, item.FlagBytes);
        }

        Inventory.Items.Add(item);
        return;
      }

      existingItem.Quantity = item.Quantity;

      if (!InventoryFlagBytes.IsEmpty(item.FlagBytes))
      {
        existingItem.FlagBytes = InventoryFlagBytes.Copy(item.FlagBytes);
      }
    }

    private void ApplyShardUpdate(Shard shard)
    {
      Shard? existingShard = ShardPossession.Shards.SingleOrDefault(s => s.ItemId == shard.ItemId);
      if (existingShard == null)
      {
        existingShard = new Shard { ItemId = shard.ItemId };
        ShardPossession.Shards.Add(existingShard);
      }

      CopyGradeAndRank(shard, existingShard);
    }

    private void ApplySkillShardUpdate(SkillShard skillShard)
    {
      SkillShard? existingSkillShard = ShardPossession.Skills.SingleOrDefault(s => s.ItemId == skillShard.ItemId);
      if (existingSkillShard == null)
      {
        existingSkillShard = new SkillShard { ItemId = skillShard.ItemId, IsOn = skillShard.IsOn };
        ShardPossession.Skills.Add(existingSkillShard);
      }

      // An existing IsOn is left alone: callers only edit grade and rank, so theirs is just the default.
      CopyGradeAndRank(skillShard, existingSkillShard);
    }

    private static void CopyGradeAndRank(Shard source, Shard target)
    {
      target.Quantity = source.Quantity;
      target.GradeValue = source.GradeValue;
      target.Rank = source.Rank;
      target.RankValue = source.RankValue;
    }
  }
}
