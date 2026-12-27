using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using BloodSaved.Models;
using BloodSaved.Parsing;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Sections;
using BloodSaved.Parsing.Models;
using BloodSaved.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkiaSharp;
using Svg.Skia;

namespace BloodSaved.ViewModels
{
  public partial class MainViewModel : ViewModelBase
  {
    private readonly IWindowService _windowService;
    private readonly IFilePickerService _filePickerService;

    private const double DefaultMapScale = 1d;
    private const double DefaultMaxHPBonusLimit = 9999d;
    private const double DefaultMaxMPBonusLimit = 9999d;
    //the game caps bullet capacity at 999, and the base capacity is 29
    private const int DefaultMaxBulletBonusLimit = 970;

    private string? _loadedSaveSlotPath;
    private SaveSlot? _saveSlot;
    private readonly Stack<(int Index, bool PreviousState)> _mapRoomUndo = new();
    private int? _mapRoomAtPointer;

    [ObservableProperty]
    private string _loadErrorText;

    private SKSvg? _mapSvg;

    [ObservableProperty]
    private SKPicture? _map;

    [ObservableProperty]
    private int _mapTraversedRoomCount;

    [ObservableProperty]
    private int _mapTotalRoomCount = 1553;

    [ObservableProperty]
    private double _mapScale = DefaultMapScale;

    [ObservableProperty]
    private bool _isSaveSlotLoaded;

    [ObservableProperty]
    private int _totalExperience;

    [ObservableProperty]
    private double _additionalMaxHP;

    [ObservableProperty]
    private double _additionalMaxMP;

    [ObservableProperty]
    private int _additionalMaxBullet;

    [ObservableProperty]
    private double _maxHPBonusLimit = DefaultMaxHPBonusLimit;

    [ObservableProperty]
    private double _maxMPBonusLimit = DefaultMaxMPBonusLimit;

    [ObservableProperty]
    private int _maxBulletBonusLimit = DefaultMaxBulletBonusLimit;

    [ObservableProperty]
    private int _totalCoins;

    [ObservableProperty]
    private EPBGameLevel _ePBGameLevel;

    [ObservableProperty]
    private bool _hasGameRecord;

    [ObservableProperty]
    private int _totalSalesGold;

    [ObservableProperty]
    private int _borrowBooksCount;

    [ObservableProperty]
    private int _cookedDishesType;

    [ObservableProperty]
    private int _alchemyCraftCount;

    [ObservableProperty]
    private int _questClearCount;

    [ObservableProperty]
    private int _openTreasureBoxCount;

    [ObservableProperty]
    private int _destroyedCandleCount;

    [ObservableProperty]
    private int _totalOdChairAction;

    [ObservableProperty]
    private int _totalBrokenWall;

    [ObservableProperty]
    private int _totalRoomInCount;

    [ObservableProperty]
    private int _totalKillCount;

    [ObservableProperty]
    private int _demonsDiscoveredCount;

    [ObservableProperty]
    private int _uniqueFamiliarsSummonedCount;

    [ObservableProperty]
    private int _continuousJumpKickCount;

    [ObservableProperty]
    private double _totalMoveDistance;

    [ObservableProperty]
    private double _totalBackStepMoveDistance;

    [ObservableProperty]
    private double _bloodSteeleAmount;

    
    private List<InventoryItemModel>? _selectedShards = null;

    [ObservableProperty]
    private bool _shardsSelected;

    private List<InventoryItemModel>? _selectedItems = null;

    [ObservableProperty]
    private bool _itemsSelected;

    private List<TechniqueModel>? _selectedTechniques = null;

    [ObservableProperty]
    private bool _techniquesSelected;

    private List<QuestModel>? _selectedQuests = null;

    [ObservableProperty]
    private bool _questsSelected;

    private List<DemonModel>? _selectedDemons = null;

    [ObservableProperty]
    private bool _demonsSelected;

    public ICommand OpenedCommand { get; private set; }
    public ICommand OpenCommand { get; private set; }
    public ICommand CloseCommand { get; private set; }
    public ICommand SaveCommand { get; private set; }
    public ICommand SaveAsCommand { get; private set; }
    public ICommand ExitCommand { get; private set; }
    public ICommand AboutCommand { get; private set; }
    public ICommand ShardSelectionChangedCommand { get; private set; }
    public ICommand SetSelectedShardGradeCommand { get; private set; }
    public ICommand SetSelectedShardRankCommand { get; private set; }
    public ICommand ItemSelectionChangedCommand { get; private set; }
    public ICommand SetSelectedItemQuantityCommand { get; private set; }
    public ICommand TechniqueSelectionChangedCommand { get; private set; }
    public ICommand MasterSelectedTechniquesCommand { get; private set; }
    public ICommand QuestSelectionChangedCommand { get; private set; }
    public ICommand CompleteSelectedQuestsCommand { get; private set; }
    public ICommand DemonSelectionChangedCommand { get; private set; }
    public ICommand DiscoverSelectedDemonsCommand { get; private set; }
    public ICommand SaveMapAsCommand { get; private set; }
    public ICommand CompleteMapCommand { get; private set; }
    public ICommand UndiscoverMapRoomCommand { get; private set; }
    public ICommand UndoMapRoomChangeCommand { get; private set; }
    public ICommand DiscoverAllDemonsCommand { get; private set; }

    public ObservableCollection<InventoryItemModel> InventoryItems { get; private set; }
    public ObservableCollection<InventoryItemModel> Shards { get; private set; }
    public ObservableCollection<EPBGameLevel> EPBGameLevels { get; private set; }
    public ObservableCollection<FamiliarExperienceModel> FamiliarExperience { get; private set; }
    public ObservableCollection<TechniqueModel> Techniques { get; private set; }
    public ObservableCollection<QuestModel> Quests { get; private set; }
    public ObservableCollection<DemonModel> Demons { get; private set; }

    public MainViewModel(IFilePickerService filePickerService,
      IWindowService windowService)
    {
      _filePickerService = filePickerService;
      _windowService = windowService;

      OpenedCommand = new AsyncRelayCommand(Initialize);
      OpenCommand = new AsyncRelayCommand(OpenFilePicker);
      CloseCommand = new RelayCommand(CloseSaveSlot);
      SaveCommand = new RelayCommand(SaveSaveSlot);
      SaveAsCommand = new AsyncRelayCommand<bool>(SaveAs);
      ExitCommand = new RelayCommand(CloseApplication);
      AboutCommand = new RelayCommand(ShowAbout);

      SaveMapAsCommand = new AsyncRelayCommand<SKPicture?>(SaveMapAs);
      CompleteMapCommand = new RelayCommand(CompleteMap);
      UndiscoverMapRoomCommand = new RelayCommand(UndiscoverMapRoom);
      UndoMapRoomChangeCommand = new RelayCommand(UndoMapRoomChange);

      ShardSelectionChangedCommand = new RelayCommand<IList>(SelectedShardsChanged);
      SetSelectedShardGradeCommand = new RelayCommand<int>((g) =>
      {
        _selectedShards.ForEach(s => s.Quantity = g);
      });
      SetSelectedShardRankCommand = new RelayCommand<int>((r) =>
      {
        _selectedShards.ForEach(s => s.Rank = r);
      });

      ItemSelectionChangedCommand = new RelayCommand<IList>(SelectedItemsChanged);
      SetSelectedItemQuantityCommand = new RelayCommand<int>((q) =>
      {
        _selectedItems.ForEach(s => s.Quantity = q);
      });

      TechniqueSelectionChangedCommand = new RelayCommand<IList?>(SelectedTechniquesChanged);
      MasterSelectedTechniquesCommand = new RelayCommand(MasterSelectedTechniques);

      QuestSelectionChangedCommand = new RelayCommand<IList?>(SelectedQuestsChanged);
      CompleteSelectedQuestsCommand = new RelayCommand(CompleteSelectedQuests);

      DemonSelectionChangedCommand = new RelayCommand<IList?>(SelectedDemonsChanged);
      DiscoverSelectedDemonsCommand = new RelayCommand(DiscoverSelectedDemons);
      DiscoverAllDemonsCommand = new RelayCommand(DiscoverAllDemons);

      InventoryItems = new ObservableCollection<InventoryItemModel>();
      Shards = new ObservableCollection<InventoryItemModel>();
      EPBGameLevels = new ObservableCollection<EPBGameLevel>(Enum.GetValues<EPBGameLevel>());
      FamiliarExperience = new ObservableCollection<FamiliarExperienceModel>();
      Techniques = new ObservableCollection<TechniqueModel>();
      Quests = new ObservableCollection<QuestModel>();
      Demons = new ObservableCollection<DemonModel>();
    }

    private void SelectedItemsChanged(IList selectedItems)
    {
      _selectedItems = selectedItems.Cast<InventoryItemModel>().ToList();
      ItemsSelected = _selectedItems.Any();
    }

    private void SelectedShardsChanged(IList selectedShards)
    {
      _selectedShards = selectedShards.Cast<InventoryItemModel>().ToList();
      ShardsSelected = _selectedShards.Any();
    }

    private void SelectedTechniquesChanged(IList? selectedTechniques)
    {
      _selectedTechniques = selectedTechniques?.Cast<TechniqueModel>().ToList() ?? [];
      TechniquesSelected = _selectedTechniques.Any(technique => technique.HasMastery);
    }

    private void MasterSelectedTechniques()
    {
      foreach (TechniqueModel technique in _selectedTechniques?.Where(technique => technique.HasMastery) ?? [])
      {
        technique.IsMastered = true;
      }
    }

    private void SelectedQuestsChanged(IList? selectedQuests)
    {
      _selectedQuests = selectedQuests?.Cast<QuestModel>().ToList() ?? [];
      QuestsSelected = _selectedQuests.Any();
    }

    private void CompleteSelectedQuests()
    {
      foreach (QuestModel quest in _selectedQuests ?? [])
      {
        quest.IsCompleted = true;
      }
    }

    private void SelectedDemonsChanged(IList? selectedDemons)
    {
      _selectedDemons = selectedDemons?.Cast<DemonModel>().ToList() ?? [];
      DemonsSelected = _selectedDemons.Any();
    }

    private void DiscoverSelectedDemons()
    {
      foreach (DemonModel demon in _selectedDemons ?? [])
      {
        demon.IsDiscovered = true;
      }

      RefreshDiscoveredDemonCount();
    }

    private async Task Initialize()
    {

    }

    private void LoadSaveGame(string path)
    {
      try
      {
        IsSaveSlotLoaded = false;
        LoadErrorText = null;
        _saveSlot = SaveSlot.Load(path);

        TotalCoins = _saveSlot.Info.TotalCoins;
        TotalExperience = _saveSlot.StatusData.TotalExperience;
        //raise the limits for saves that are already above them, so the fields don't lower the value
        MaxHPBonusLimit = Math.Max(DefaultMaxHPBonusLimit, _saveSlot.StatusData.AdditionalMaxHP);
        MaxMPBonusLimit = Math.Max(DefaultMaxMPBonusLimit, _saveSlot.StatusData.AdditionalMaxMP);
        MaxBulletBonusLimit = Math.Max(DefaultMaxBulletBonusLimit, _saveSlot.StatusData.AdditionalMaxBullet);
        AdditionalMaxHP = _saveSlot.StatusData.AdditionalMaxHP;
        AdditionalMaxMP = _saveSlot.StatusData.AdditionalMaxMP;
        AdditionalMaxBullet = _saveSlot.StatusData.AdditionalMaxBullet;
        EPBGameLevel = _saveSlot.Info.EPBGameLevel;

        InventoryItems.Clear();
        foreach (IGrouping<ItemCategory, ItemId> groupedItems in Enum.GetValues<ItemId>().Where(i => i.GetCategory() <= ItemCategory.Book).GroupBy(i => i.GetCategory()).OrderBy(g => g.Key))
        {
          foreach(ItemId item in groupedItems.OrderBy(i => i.GetName()))
          {
            InventoryItem? inventoryItem = _saveSlot.Inventory.Items.SingleOrDefault(i => i.ItemId == item);
            InventoryItems.Add(new InventoryItemModel(item,
              quantity: inventoryItem?.Quantity,
              flagBytes: inventoryItem?.FlagBytes));
          }
        }

        Shards.Clear();
        foreach (IGrouping<ItemCategory, ItemId> groupedItems in Enum.GetValues<ItemId>().Where(i => i.GetCategory() >= ItemCategory.ConjureShards).GroupBy(i => i.GetCategory()).OrderBy(g => g.Key))
        {
          foreach (ItemId item in groupedItems.OrderBy(i => i.GetName()))
          {
            InventoryItem? inventoryItem = item.GetCategory() == ItemCategory.SkillShards
              ? _saveSlot.ShardPossession.Skills.SingleOrDefault(i => i.ItemId == item)
              : _saveSlot.ShardPossession.Shards.SingleOrDefault(i => i.ItemId == item);
            InventoryItem? inventoryFlags = _saveSlot.Inventory.Items.SingleOrDefault(i => i.ItemId == item);

            Shards.Add(new InventoryItemModel(item,
              quantity: inventoryItem?.Quantity,
              rank: inventoryItem?.Rank,
              flagBytes: inventoryFlags?.FlagBytes));
          }
        }

        FamiliarExperience.Clear();
        foreach(ItemId familiarItem in Enum.GetValues<ItemId>().Where(i => i.GetCategory() == ItemCategory.FamiliarShards).OrderBy(i => i.GetName()))
        {
          KeyValuePair<ItemId, int> kvp = _saveSlot.StatusData.FamiliarTotalExperience.SingleOrDefault(de => de.Key == familiarItem);
          FamiliarExperience.Add(new FamiliarExperienceModel(familiarItem, kvp.Value));
        }

        LoadGameRecord();
        LoadQuests();
        LoadDemons();

        _mapRoomUndo.Clear();
        _mapRoomAtPointer = null;
        RefreshMapView();

        _loadedSaveSlotPath = path;
        IsSaveSlotLoaded = true;
      }
      catch(Exception ex)
      {
        LoadErrorText = $"There was an error loading the save.  Verify you are loading a normal story save and not the system slot or classic game variants.{Environment.NewLine}{ex}";
      }
    }

    public async Task OpenFilePicker()
    {
      IStorageFile? storageFile = (await _filePickerService.OpenFilePickerAsync("Open Save File",
        allowMultiple: false,
        suggestedStartLocation: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"BloodstainedRotN/Saved/SaveGames".Replace('/', Path.DirectorySeparatorChar)),
        filters: new[] { new("Save Slot") { Patterns = new[] { "*.sav" }, MimeTypes = new[] { "/*" } }, FilePickerFileTypes.All })).SingleOrDefault();

      if (storageFile != null)
      {
        LoadSaveGame(storageFile.Path.LocalPath);
      }
    }

    private void WriteChanges()
    {
      _saveSlot.Info.TotalCoins = TotalCoins;
      _saveSlot.StatusData.TotalExperience = TotalExperience;
      _saveSlot.StatusData.AdditionalMaxHP = (float)AdditionalMaxHP;
      _saveSlot.StatusData.AdditionalMaxMP = (float)AdditionalMaxMP;
      _saveSlot.StatusData.AdditionalMaxBullet = AdditionalMaxBullet;
      _saveSlot.Info.EPBGameLevel = EPBGameLevel;

      _saveSlot.AddOrUpdateInventory(InventoryItems.Where(i => i.IsDirty).Select(im => new InventoryItem
      {
        ItemId = im.ItemId,
        Quantity = im.Quantity ?? 0,
        FlagBytes = InventoryFlagBytes.Copy(im.FlagBytes)
      }));

      //normal shards
      _saveSlot.AddOrUpdateInventory(Shards.Where(s => s.IsDirty && s.ItemId.GetCategory() != ItemCategory.SkillShards).Select(sm => new Shard
      {
        ItemId = sm.ItemId,
        Quantity = sm.Quantity ?? 0,
        Rank = sm.Rank ?? 0,
        FlagBytes = InventoryFlagBytes.Copy(sm.FlagBytes)
      }));

      //skill shards
      _saveSlot.AddOrUpdateInventory(Shards.Where(s => s.IsDirty && s.ItemId.GetCategory() == ItemCategory.SkillShards).Select(sm => new SkillShard
      {
        ItemId = sm.ItemId,
        Quantity = sm.Quantity ?? 0,
        Rank = sm.Rank ?? 0
      }));

      //familiar experience
      foreach (FamiliarExperienceModel fem in FamiliarExperience.Where(fe => fe.IsDirty))
      {
        _saveSlot.StatusData.FamiliarTotalExperience[fem.ItemId] = fem.Experience ?? 0;
      }

      WriteGameRecordChanges();
      WriteDemonChanges();
      WriteQuestChanges();
    }

    private void LoadGameRecord()
    {
      Techniques.Clear();
      HasGameRecord = _saveSlot?.GameRecord != null;
      if (_saveSlot?.GameRecord == null)
      {
        return;
      }

      GameRecord gameRecord = _saveSlot.GameRecord;
      PcInfoRecord pcInfo = gameRecord.PcInfo;
      ContinuousJumpKickCount = pcInfo.ContinuousJumpKickCount;
      TotalMoveDistance = pcInfo.TotalMoveDistance;
      TotalBackStepMoveDistance = pcInfo.TotalBackStepMoveDistance;
      BloodSteeleAmount = pcInfo.BloodSteeleAmount;
      TotalSalesGold = gameRecord.TotalSalesGold;
      BorrowBooksCount = gameRecord.BorrowBooksCount;
      CookedDishesType = gameRecord.CookedDishesType;
      AlchemyCraftCount = gameRecord.AlchemyCraftCount;
      QuestClearCount = gameRecord.QuestClearCount;
      OpenTreasureBoxCount = gameRecord.OpenTreasureBoxCount;
      DestroyedCandleCount = gameRecord.DestroyedCandleCount;
      TotalOdChairAction = gameRecord.TotalODChairAction;
      TotalBrokenWall = gameRecord.TotalBrokenWall;
      TotalRoomInCount = gameRecord.TotalRoomInCount;
      TotalKillCount = gameRecord.TotalKillCount;
      DemonsDiscoveredCount = gameRecord.DiscoveredDemonsCount;
      UniqueFamiliarsSummonedCount = gameRecord.UniqueFamiliarsSummonedCount;

      foreach (ArtsId artsId in Enum.GetValues<ArtsId>().OrderBy(a => a.GetTechniqueName()))
      {
        Techniques.Add(new TechniqueModel(
          artsId,
          gameRecord.GetArtsUseCount(artsId),
          gameRecord.GetArtsExperience(artsId),
          gameRecord.GetArtsCodexOpenCount(artsId)));
      }
    }

    private void WriteGameRecordChanges()
    {
      if (_saveSlot?.GameRecord == null)
      {
        return;
      }

      GameRecord gameRecord = _saveSlot.GameRecord;
      PcInfoRecord pcInfo = gameRecord.PcInfo;
      pcInfo.ContinuousJumpKickCount = ContinuousJumpKickCount;
      pcInfo.TotalMoveDistance = (float)TotalMoveDistance;
      pcInfo.TotalBackStepMoveDistance = (float)TotalBackStepMoveDistance;
      pcInfo.BloodSteeleAmount = (float)BloodSteeleAmount;
      gameRecord.TotalSalesGold = TotalSalesGold;
      gameRecord.BorrowBooksCount = BorrowBooksCount;
      gameRecord.CookedDishesType = CookedDishesType;
      gameRecord.AlchemyCraftCount = AlchemyCraftCount;
      gameRecord.QuestClearCount = QuestClearCount;
      gameRecord.OpenTreasureBoxCount = OpenTreasureBoxCount;
      gameRecord.DestroyedCandleCount = DestroyedCandleCount;
      gameRecord.TotalODChairAction = TotalOdChairAction;
      gameRecord.TotalBrokenWall = TotalBrokenWall;
      gameRecord.TotalRoomInCount = TotalRoomInCount;
      gameRecord.TotalKillCount = TotalKillCount;
      gameRecord.SetUniqueFamiliarsSummonedCount(UniqueFamiliarsSummonedCount);

      foreach (TechniqueModel technique in Techniques)
      {
        if (technique.HasMastery && technique.IsMastered)
        {
          gameRecord.SetArtsMastered(technique.ArtsId, mastered: true);
        }
        else
        {
          gameRecord.SetArtsUseCount(technique.ArtsId, technique.UseCount);
          gameRecord.SetArtsExperience(technique.ArtsId, technique.Experience);
        }

        if (technique.HasCodexKey && technique.CodexOpenCount > 0)
        {
          gameRecord.SetArtsCodexOpenCount(technique.ArtsId, technique.CodexOpenCount);
        }
      }
    }

    private void LoadQuests()
    {
      Quests.Clear();
      HashSet<string> completedQuestIds = _saveSlot?.QuestData?.Done.ToHashSet(StringComparer.Ordinal)
        ?? new HashSet<string>(StringComparer.Ordinal);

      foreach (string questId in QuestData.AllQuestIds)
      {
        Quests.Add(new QuestModel(questId, completedQuestIds.Contains(questId)));
      }
    }

    private void LoadDemons()
    {
      Demons.Clear();
      HashSet<string> discoveredDemonIds = _saveSlot?.GameRecord?.TotalKill.Keys.ToHashSet(StringComparer.Ordinal)
        ?? new HashSet<string>(StringComparer.Ordinal);

      foreach (string demonId in GameRecord.AllDemonKeys)
      {
        Demons.Add(new DemonModel(demonId, discoveredDemonIds.Contains(demonId)));
      }

      RefreshDiscoveredDemonCount();
    }

    private void WriteQuestChanges()
    {
      if (_saveSlot == null || !Quests.Any(quest => quest.IsDirty))
      {
        return;
      }

      _saveSlot.SetCompletedQuests(Quests
        .Where(quest => quest.IsCompleted)
        .Select(quest => quest.QuestId));

      QuestClearCount = _saveSlot.GameRecord?.QuestClearCount ?? QuestClearCount;
    }

    private void WriteDemonChanges()
    {
      if (_saveSlot?.GameRecord == null || !Demons.Any(demon => demon.IsDirty))
      {
        return;
      }

      _saveSlot.GameRecord.SetDiscoveredDemons(Demons
        .Where(demon => demon.IsDiscovered)
        .Select(demon => demon.DemonId));

      RefreshDiscoveredDemonCount();
      TotalKillCount = _saveSlot.GameRecord.TotalKillCount;
    }

    private void SaveSaveSlot()
    {
      WriteChanges();
      _saveSlot.Save(_loadedSaveSlotPath);
    }

    private async Task SaveAs(bool forceEncryption)
    {
      IStorageFile? saveAsStorageFile = await _filePickerService.SaveFilePickerAsync($"Save {(forceEncryption ? "Encrypted" : "Decrypted")} As", "sav");
      if (saveAsStorageFile != null)
      {
        WriteChanges();
        _saveSlot.Save(saveAsStorageFile.Path.LocalPath, forceEncryption);
      }
    }

    private void CompleteMap()
    {
      if (_saveSlot == null)
      {
        return;
      }

      _saveSlot.SetMapFullyDiscovered();
      _mapRoomUndo.Clear();
      RefreshMapView();
    }

    public void SetMapRoomPointerPosition(double xFraction, double yFraction)
    {
      // SVG dimensions are 2440x1000; each map cell is 20x10 pixels.
      int x = (int)(Math.Clamp(xFraction, 0, 0.999999) * 122);
      int svgY = (int)(Math.Clamp(yFraction, 0, 0.999999) * 100);
      int index = (99 - svgY) * 200 + x;
      _mapRoomAtPointer = index;
    }

    private void UndiscoverMapRoom()
    {
      if (_saveSlot == null || !_mapRoomAtPointer.HasValue) return;
      try
      {
        bool previousState = _saveSlot.SetMapRoomDiscovered(_mapRoomAtPointer.Value, false);
        if (previousState)
        {
          _mapRoomUndo.Push((_mapRoomAtPointer.Value, previousState));
          RefreshMapView();
        }
      }
      catch (ArgumentOutOfRangeException)
      {
        // Pointer was over a non-room cell.
      }
    }

    private void UndoMapRoomChange()
    {
      if (_saveSlot == null || _mapRoomUndo.Count == 0) return;
      (int index, bool previousState) = _mapRoomUndo.Pop();
      _saveSlot.SetMapRoomDiscovered(index, previousState);
      RefreshMapView();
    }

    private void DiscoverAllDemons()
    {
      foreach (DemonModel demon in Demons)
      {
        demon.IsDiscovered = true;
      }

      RefreshDiscoveredDemonCount();
    }

    private void RefreshDiscoveredDemonCount()
    {
      DemonsDiscoveredCount = Demons.Count(demon => demon.IsDiscovered);
    }

    private void RefreshMapView()
    {
      if (_saveSlot == null)
      {
        return;
      }

      MapTraversedRoomCount = _saveSlot.GetTraversedRoomCount();

      Map?.Dispose();
      _mapSvg?.Dispose();
      using (MemoryStream mapStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(_saveSlot.GenerateSvgMap())))
      {
        _mapSvg = new SKSvg();
        _mapSvg.Load(mapStream);
      }

      MapScale = DefaultMapScale;
      Map = _mapSvg.Picture;
    }

    private async Task SaveMapAs(SKPicture? _)
    {
      IStorageFile? saveAsStorageFile = await _filePickerService.SaveFilePickerAsync($"Save Map SVG As", "svg");
      if (saveAsStorageFile != null)
      {
        using(FileStream mapStream = new FileStream(saveAsStorageFile.Path.LocalPath, FileMode.Create))
        {
          using (StreamWriter mapWriter = new StreamWriter(mapStream))
          {
            mapWriter.Write(_saveSlot.GenerateSvgMap());
          }
        }
      }
    }

    private void CloseSaveSlot()
    {
      IsSaveSlotLoaded = false;
      _saveSlot = null;
      InventoryItems.Clear();
      Shards.Clear();
      Techniques.Clear();
      Quests.Clear();
      Demons.Clear();
      _selectedTechniques = null;
      TechniquesSelected = false;
      _selectedQuests = null;
      QuestsSelected = false;
      _selectedDemons = null;
      DemonsSelected = false;
      DemonsDiscoveredCount = 0;
      HasGameRecord = false;
      Map?.Dispose();
      Map = null;
      _mapSvg?.Dispose();
      _mapSvg = null;
      MapScale = DefaultMapScale;
      _loadedSaveSlotPath = null;
    }

    public void ShowAbout()
    {
      _windowService.ShowDialog<AboutView>();
    }

    public void CloseApplication()
    {
      if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopApp)
      {
        desktopApp.Shutdown();
      }
    }
  }
}
