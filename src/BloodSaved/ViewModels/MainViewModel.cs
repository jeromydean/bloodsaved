using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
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

namespace BloodSaved.ViewModels
{
  public partial class MainViewModel : ViewModelBase
  {
    private readonly IFilePickerService _filePickerService;
    private readonly INotificationService _notificationService;
    private readonly IClipboardService _clipboardService;

    private const double DefaultMapScale = 1d;
    private const double MinMapScale = .25d;
    private const double MaxMapScale = 10d;
    private const double MapScaleButtonStep = .5d;
    //the part of the 200x100 cell map that has rooms, with a margin of one cell
    private const int MapFirstColumn = 1;
    private const int MapFirstRow = 21;
    private const int MapColumns = 120;
    private const int MapRows = 51;
    private const int MapCellWidth = 20;
    private const int MapCellHeight = 10;
    private const double DefaultMaxHPBonusLimit = 9999d;
    private const double DefaultMaxMPBonusLimit = 9999d;
    //the game caps bullet capacity at 999, and the base capacity is 29
    private const int DefaultMaxBulletBonusLimit = 970;
    //the number of familiar shard types
    private const int MaxUniqueFamiliars = 11;

    /// <summary>Limit for hairstyle changes and fairy songs. A higher number already in the save is kept.</summary>
    private const int MaxRareActionCount = 999;

    private string? _loadedSaveSlotPath;
    private SaveSlot? _saveSlot;
    private readonly Stack<(int Index, bool PreviousState)> _mapRoomUndo = new();
    private int? _mapRoomAtPointer;
    private HashSet<int> _savedMapRooms = new();
    private bool _mapCompleted;
    private EPBGameLevel _savedGameLevel;
    private bool _summaryRefreshPending;

    [ObservableProperty]
    private string? _loadErrorText;

    /// <summary>Everything a bug report needs about the load error, including the stack trace.</summary>
    private string? _loadErrorDetails;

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
    private string _characterName = nameof(EPBGameModePlayer.Miriam);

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
    [NotifyPropertyChangedFor(nameof(HasArchives))]
    private bool _hasGameRecord;

    /// <summary>False for Bloodless, who has abilities instead.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAbilities))]
    [NotifyPropertyChangedFor(nameof(HasInventory))]
    [NotifyPropertyChangedFor(nameof(HasArchives))]
    private bool _hasShards = true;

    [ObservableProperty]
    private int _totalSalesGold;

    [ObservableProperty]
    private int _borrowBooksCount;

    [ObservableProperty]
    private int _cookedDishesType;

    [ObservableProperty]
    private int _alchemyCraftCount;

    [ObservableProperty]
    private int _alchemyDismantleCount;

    [ObservableProperty]
    private int _totalHairStyleChange;

    [ObservableProperty]
    private int _totalListenFairySong;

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

    [ObservableProperty]
    private int _selectedItemCount;

    [ObservableProperty]
    private int _selectedShardCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStatsSection))]
    [NotifyPropertyChangedFor(nameof(IsInventorySection))]
    [NotifyPropertyChangedFor(nameof(IsShardsSection))]
    [NotifyPropertyChangedFor(nameof(IsAbilitiesSection))]
    [NotifyPropertyChangedFor(nameof(IsTechniquesSection))]
    [NotifyPropertyChangedFor(nameof(IsQuestsSection))]
    [NotifyPropertyChangedFor(nameof(IsDemonsSection))]
    [NotifyPropertyChangedFor(nameof(IsMapSection))]
    [NotifyPropertyChangedFor(nameof(SectionTitle))]
    [NotifyPropertyChangedFor(nameof(SectionSummary))]
    private int _selectedSectionIndex;

    [ObservableProperty]
    private CategoryModel? _selectedItemCategory;

    [ObservableProperty]
    private CategoryModel? _selectedShardCategory;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnsavedChanges))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private int _unsavedChangeCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private string? _lastSaveText;

    [ObservableProperty]
    private string? _loadedFileName;

    public bool HasAbilities => !HasShards;

    /// <summary>False for Bloodless: her inventory holds only the materials of her abilities, and a few keys.</summary>
    public bool HasInventory => !HasAbilities;

    /// <summary>Whether to show techniques, quests and demons. Bloodless has no techniques or quests, and the game doesn't show her the demons.</summary>
    public bool HasArchives => HasGameRecord && !HasAbilities;

    private MainSection SelectedSection => (MainSection)SelectedSectionIndex;
    public bool IsStatsSection => SelectedSection == MainSection.Stats;
    public bool IsInventorySection => SelectedSection == MainSection.Inventory;
    public bool IsShardsSection => SelectedSection == MainSection.Shards;
    public bool IsAbilitiesSection => SelectedSection == MainSection.Abilities;
    public bool IsTechniquesSection => SelectedSection == MainSection.Techniques;
    public bool IsQuestsSection => SelectedSection == MainSection.Quests;
    public bool IsDemonsSection => SelectedSection == MainSection.Demons;
    public bool IsMapSection => SelectedSection == MainSection.Map;
    public string SectionTitle => SelectedSection.ToString();

    public string? SectionSummary => SelectedSection switch
    {
      MainSection.Inventory => $"{ItemCategories.Sum(c => c.OwnedCount):N0} of {InventoryItems.Count:N0} owned",
      MainSection.Shards => $"{ShardCategories.Sum(c => c.OwnedCount):N0} of {Shards.Count:N0} owned",
      MainSection.Abilities => $"{Abilities.Count(a => a.IsUnlocked)} of {Abilities.Count} unlocked",
      MainSection.Techniques => $"{Techniques.Count(t => t.IsMastered)} of {Techniques.Count(t => t.HasMastery)} mastered",
      MainSection.Quests => $"{Quests.Count(q => q.IsCompleted)} of {Quests.Count} completed",
      MainSection.Demons => $"{Demons.Count(d => d.IsDiscovered)} of {Demons.Count} discovered",
      MainSection.Map => $"{MapTraversedRoomCount:N0} of {MapTotalRoomCount:N0} rooms ({MapTraversedRoomCount / (double)MapTotalRoomCount:P1})",
      _ => null
    };

    public bool HasUnsavedChanges => UnsavedChangeCount > 0;

    public string StatusText => UnsavedChangeCount switch
    {
      0 => LastSaveText ?? "No changes",
      1 => "1 unsaved change",
      _ => $"{UnsavedChangeCount:N0} unsaved changes"
    };

    public string AppVersion => $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}";

    public IReadOnlyList<StatFieldModel> MainFields { get; }
    public IReadOnlyList<StatFieldModel> RecordFields { get; }
    public IReadOnlyList<CategoryModel> ItemCategories { get; }
    public IReadOnlyList<CategoryModel> ShardCategories { get; }
    public FilteredList<InventoryItemModel> ItemList { get; }
    public FilteredList<InventoryItemModel> ShardList { get; }
    public FilteredList<BloodlessAbilityModel> AbilityList { get; }
    public FilteredList<TechniqueModel> TechniqueList { get; }
    public FilteredList<QuestModel> QuestList { get; }
    public FilteredList<DemonModel> DemonList { get; }

    public ICommand OpenedCommand { get; private set; }
    public ICommand OpenCommand { get; private set; }
    public ICommand CopyLoadErrorCommand { get; private set; }
    public ICommand CloseCommand { get; private set; }
    public ICommand SaveCommand { get; private set; }
    public ICommand SaveAsCommand { get; private set; }
    public ICommand ShardSelectionChangedCommand { get; private set; }
    public ICommand SetSelectedShardGradeCommand { get; private set; }
    public ICommand SetSelectedShardRankCommand { get; private set; }
    public ICommand ItemSelectionChangedCommand { get; private set; }
    public ICommand SetSelectedItemQuantityCommand { get; private set; }
    public ICommand UnlockVisibleAbilitiesCommand { get; private set; }
    public ICommand MasterVisibleTechniquesCommand { get; private set; }
    public ICommand CompleteVisibleQuestsCommand { get; private set; }
    public ICommand DiscoverVisibleDemonsCommand { get; private set; }
    public ICommand SaveMapAsCommand { get; private set; }
    public ICommand CompleteMapCommand { get; private set; }
    public ICommand UndiscoverMapRoomCommand { get; private set; }
    public ICommand UndoMapRoomChangeCommand { get; private set; }
    public ICommand RevertCommand { get; private set; }
    public ICommand ZoomMapInCommand { get; private set; }
    public ICommand ZoomMapOutCommand { get; private set; }

    public ObservableCollection<InventoryItemModel> InventoryItems { get; private set; }
    public ObservableCollection<InventoryItemModel> Shards { get; private set; }
    public ObservableCollection<EPBGameLevel> EPBGameLevels { get; private set; }
    public ObservableCollection<FamiliarExperienceModel> FamiliarExperience { get; private set; }
    public ObservableCollection<BloodlessAbilityModel> Abilities { get; private set; }
    public ObservableCollection<TechniqueModel> Techniques { get; private set; }
    public ObservableCollection<QuestModel> Quests { get; private set; }
    public ObservableCollection<DemonModel> Demons { get; private set; }

    public MainViewModel(IFilePickerService filePickerService, INotificationService notificationService, IClipboardService clipboardService)
    {
      _filePickerService = filePickerService;
      _notificationService = notificationService;
      _clipboardService = clipboardService;

      OpenedCommand = new AsyncRelayCommand(Initialize);
      OpenCommand = new AsyncRelayCommand(OpenFilePicker);
      CopyLoadErrorCommand = new AsyncRelayCommand(CopyLoadErrorAsync);
      CloseCommand = new RelayCommand(CloseSaveSlot);
      SaveCommand = new RelayCommand(SaveSaveSlot);
      SaveAsCommand = new AsyncRelayCommand<bool>(SaveAs);
      RevertCommand = new RelayCommand(RevertChanges);

      SaveMapAsCommand = new AsyncRelayCommand<SKPicture?>(SaveMapAs);
      CompleteMapCommand = new RelayCommand(CompleteMap);
      UndiscoverMapRoomCommand = new RelayCommand(UndiscoverMapRoom);
      UndoMapRoomChangeCommand = new RelayCommand(UndoMapRoomChange);

      ShardSelectionChangedCommand = new RelayCommand<IList>(SelectedShardsChanged);
      SetSelectedShardGradeCommand = new RelayCommand<int>((g) =>
      {
        _selectedShards?.ForEach(s => s.Quantity = g);
      });
      SetSelectedShardRankCommand = new RelayCommand<int>((r) =>
      {
        _selectedShards?.ForEach(s => s.Rank = r);
      });

      ItemSelectionChangedCommand = new RelayCommand<IList>(SelectedItemsChanged);
      SetSelectedItemQuantityCommand = new RelayCommand<int>((q) =>
      {
        _selectedItems?.ForEach(s => s.Quantity = q);
      });

      UnlockVisibleAbilitiesCommand = new RelayCommand(UnlockVisibleAbilities);
      MasterVisibleTechniquesCommand = new RelayCommand(MasterVisibleTechniques);
      CompleteVisibleQuestsCommand = new RelayCommand(CompleteVisibleQuests);
      DiscoverVisibleDemonsCommand = new RelayCommand(DiscoverVisibleDemons);
      ZoomMapInCommand = new RelayCommand(() => MapScale = Math.Min(MapScale + MapScaleButtonStep, MaxMapScale));
      ZoomMapOutCommand = new RelayCommand(() => MapScale = Math.Max(MapScale - MapScaleButtonStep, MinMapScale));

      InventoryItems = new ObservableCollection<InventoryItemModel>();
      Shards = new ObservableCollection<InventoryItemModel>();
      EPBGameLevels = new ObservableCollection<EPBGameLevel>(Enum.GetValues<EPBGameLevel>());
      FamiliarExperience = new ObservableCollection<FamiliarExperienceModel>();
      Abilities = new ObservableCollection<BloodlessAbilityModel>();
      Techniques = new ObservableCollection<TechniqueModel>();
      Quests = new ObservableCollection<QuestModel>();
      Demons = new ObservableCollection<DemonModel>();

      ItemList = new FilteredList<InventoryItemModel>(InventoryItems, i => i.ItemId.GetCategory() == SelectedItemCategory?.Category);
      ShardList = new FilteredList<InventoryItemModel>(Shards, s => s.ItemId.GetCategory() == SelectedShardCategory?.Category);
      AbilityList = new FilteredList<BloodlessAbilityModel>(Abilities);
      TechniqueList = new FilteredList<TechniqueModel>(Techniques);
      QuestList = new FilteredList<QuestModel>(Quests);
      DemonList = new FilteredList<DemonModel>(Demons);

      ItemCategory[] categories = Enum.GetValues<ItemId>().Select(i => i.GetCategory()).Distinct().Order().ToArray();
      ItemCategories = categories.Where(c => c <= ItemCategory.Book).Select(c => new CategoryModel(c)).ToList();
      ShardCategories = categories.Where(c => c >= ItemCategory.ConjureShards).Select(c => new CategoryModel(c)).ToList();
      SelectedItemCategory = ItemCategories[0];
      SelectedShardCategory = ShardCategories[0];

      //the HP and MP steps are what one upgrade adds in the game, which is less for Bloodless
      MainFields =
      [
        new(nameof(TotalCoins), "Coins", () => TotalCoins, v => TotalCoins = (int)v, increment: () => 100),
        new(nameof(TotalExperience), "Experience", () => TotalExperience, v => TotalExperience = (int)v, increment: () => 1000),
        new(nameof(AdditionalMaxHP), "Max HP bonus", () => AdditionalMaxHP, v => AdditionalMaxHP = v, increment: () => HasShards ? 20 : 15, maximum: () => MaxHPBonusLimit),
        new(nameof(AdditionalMaxMP), "Max MP bonus", () => AdditionalMaxMP, v => AdditionalMaxMP = v, increment: () => HasShards ? 10 : 3, maximum: () => MaxMPBonusLimit),
        new(nameof(AdditionalMaxBullet), "Max bullet bonus", () => AdditionalMaxBullet, v => AdditionalMaxBullet = (int)v, increment: () => 5, maximum: () => MaxBulletBonusLimit, isVisible: () => HasShards)
      ];
      RecordFields =
      [
        new(nameof(TotalKillCount), "Demons Slain", () => TotalKillCount, v => TotalKillCount = (int)v),
        new(nameof(TotalRoomInCount), "Room entries", () => TotalRoomInCount, v => TotalRoomInCount = (int)v),
        new(nameof(TotalSalesGold), "Total Sales Earnings", () => TotalSalesGold, v => TotalSalesGold = (int)v),
        new(nameof(QuestClearCount), "Quests Completed", () => QuestClearCount, v => QuestClearCount = (int)v),
        new(nameof(AlchemyCraftCount), "Transmutations", () => AlchemyCraftCount, v => AlchemyCraftCount = (int)v),
        new(nameof(AlchemyDismantleCount), "Disassembled", () => AlchemyDismantleCount, v => AlchemyDismantleCount = (int)v),
        new(nameof(OpenTreasureBoxCount), "Treasure Chests Opened", () => OpenTreasureBoxCount, v => OpenTreasureBoxCount = (int)v),
        new(nameof(DestroyedCandleCount), "Candleholders Broken", () => DestroyedCandleCount, v => DestroyedCandleCount = (int)v),
        new(nameof(TotalBrokenWall), "Walls broken", () => TotalBrokenWall, v => TotalBrokenWall = (int)v),
        new(nameof(TotalOdChairAction), "OD chair actions", () => TotalOdChairAction, v => TotalOdChairAction = (int)v),
        new(nameof(TotalHairStyleChange), "Hairstyle Changes", () => TotalHairStyleChange, v => TotalHairStyleChange = (int)v, maximum: () => Math.Max(MaxRareActionCount, TotalHairStyleChange)),
        new(nameof(TotalListenFairySong), "Fairy Songs", () => TotalListenFairySong, v => TotalListenFairySong = (int)v, maximum: () => Math.Max(MaxRareActionCount, TotalListenFairySong)),
        new(nameof(BorrowBooksCount), "Book Checkouts", () => BorrowBooksCount, v => BorrowBooksCount = (int)v),
        new(nameof(CookedDishesType), "Unique Recipes Prepared", () => CookedDishesType, v => CookedDishesType = (int)v),
        new(nameof(UniqueFamiliarsSummonedCount), "Unique Familiars Summoned", () => UniqueFamiliarsSummonedCount, v => UniqueFamiliarsSummonedCount = (int)v, maximum: () => MaxUniqueFamiliars),
        new(nameof(ContinuousJumpKickCount), "Longest Jump Kick Streak", () => ContinuousJumpKickCount, v => ContinuousJumpKickCount = (int)v),
        new(nameof(TotalMoveDistance), "Distance Traveled", () => TotalMoveDistance, v => TotalMoveDistance = v, decimals: 2),
        new(nameof(TotalBackStepMoveDistance), "Backstep Distance Traveled", () => TotalBackStepMoveDistance, v => TotalBackStepMoveDistance = v, decimals: 2),
        new(nameof(BloodSteeleAmount), "Blood Volume Absorbed", () => BloodSteeleAmount, v => BloodSteeleAmount = v, decimals: 2)
      ];
    }

    private IEnumerable<StatFieldModel> StatFields => MainFields.Concat(RecordFields);

    private IEnumerable<IListEntry> ListEntries => InventoryItems.Cast<IListEntry>()
      .Concat(Shards)
      .Concat(Techniques)
      .Concat(Quests)
      .Concat(Demons);

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
      base.OnPropertyChanged(e);

      //the constructor sets properties before the fields exist
      if (MainFields == null || RecordFields == null)
      {
        return;
      }

      StatFieldModel? field = StatFields.FirstOrDefault(f => string.Equals(f.PropertyName, e.PropertyName, StringComparison.Ordinal));
      if (field != null || string.Equals(e.PropertyName, nameof(EPBGameLevel), StringComparison.Ordinal))
      {
        field?.Refresh();
        QueueSummaryRefresh();
      }
    }

    partial void OnSelectedItemCategoryChanged(CategoryModel? value)
    {
      if (value != null)
      {
        ItemList.SearchText = null;
        ItemList.Refresh();
      }
    }

    partial void OnSelectedShardCategoryChanged(CategoryModel? value)
    {
      if (value != null)
      {
        ShardList.SearchText = null;
        ShardList.Refresh();
      }
    }

    private void EntryChanged(object? sender, PropertyChangedEventArgs e)
    {
      if (string.Equals(e.PropertyName, nameof(IListEntry.IsModified), StringComparison.Ordinal))
      {
        QueueSummaryRefresh();
      }
    }

    //a bulk edit changes hundreds of rows, so count once after all of them
    private void QueueSummaryRefresh()
    {
      if (_summaryRefreshPending)
      {
        return;
      }

      _summaryRefreshPending = true;
      Dispatcher.UIThread.Post(RefreshSummary);
    }

    private void RefreshSummary()
    {
      _summaryRefreshPending = false;
      if (_saveSlot == null)
      {
        UnsavedChangeCount = 0;
        return;
      }

      CountCategories(ItemCategories, InventoryItems);
      CountCategories(ShardCategories, Shards);

      int mapChanges = _saveSlot.GetMapRooms().Count(room => room.IsDiscovered != _savedMapRooms.Contains(room.Index));
      if (_mapCompleted)
      {
        //completing the map also changes data other than the rooms
        mapChanges = Math.Max(mapChanges, 1);
      }

      UnsavedChangeCount = MainFields.Count(f => f.IsModified)
        + (HasGameRecord ? RecordFields.Count(f => f.IsModified) : 0)
        + (EPBGameLevel != _savedGameLevel ? 1 : 0)
        + FamiliarExperience.Count(f => f.IsModified)
        + ListEntries.Count(e => e.IsModified)
        + mapChanges;
      if (HasUnsavedChanges)
      {
        LastSaveText = null;
      }

      OnPropertyChanged(nameof(SectionSummary));
    }

    private static void CountCategories(IEnumerable<CategoryModel> categories, IEnumerable<InventoryItemModel> items)
    {
      ILookup<ItemCategory, InventoryItemModel> itemsByCategory = items.ToLookup(i => i.ItemId.GetCategory());
      foreach (CategoryModel category in categories)
      {
        category.TotalCount = itemsByCategory[category.Category].Count();
        category.OwnedCount = itemsByCategory[category.Category].Count(i => i.IsHeld);
      }
    }

    private void AcceptChanges()
    {
      foreach (StatFieldModel field in StatFields)
      {
        field.AcceptChanges();
      }

      foreach (FamiliarExperienceModel familiar in FamiliarExperience)
      {
        familiar.AcceptChanges();
      }

      foreach (IListEntry entry in ListEntries)
      {
        entry.AcceptChanges();
      }

      //not in ListEntries, because their changes are already counted as changes of the materials
      foreach (BloodlessAbilityModel ability in Abilities)
      {
        ability.AcceptChanges();
      }

      _savedGameLevel = EPBGameLevel;
      _savedMapRooms = _saveSlot?.GetMapRooms().Where(room => room.IsDiscovered).Select(room => room.Index).ToHashSet() ?? new();
      _mapCompleted = false;
      RefreshSummary();
    }

    private void RevertChanges()
    {
      if (_loadedSaveSlotPath != null)
      {
        _notificationService.Clear();
        LoadSaveGame(_loadedSaveSlotPath);
      }
    }

    private void SelectedItemsChanged(IList? selectedItems)
    {
      _selectedItems = selectedItems?.Cast<InventoryItemModel>().ToList() ?? new List<InventoryItemModel>();
      ItemsSelected = _selectedItems.Any();
      SelectedItemCount = _selectedItems.Count;
    }

    private void SelectedShardsChanged(IList? selectedShards)
    {
      _selectedShards = selectedShards?.Cast<InventoryItemModel>().ToList() ?? new List<InventoryItemModel>();
      ShardsSelected = _selectedShards.Any();
      SelectedShardCount = _selectedShards.Count;
    }

    private void UnlockVisibleAbilities()
    {
      foreach (BloodlessAbilityModel ability in AbilityList.Visible)
      {
        ability.IsUnlocked = true;
      }
    }

    private void MasterVisibleTechniques()
    {
      foreach (TechniqueModel technique in TechniqueList.Visible.Where(technique => technique.HasMastery))
      {
        technique.IsMastered = true;
      }
    }

    private void CompleteVisibleQuests()
    {
      foreach (QuestModel quest in QuestList.Visible)
      {
        quest.IsCompleted = true;
      }
    }

    private void DiscoverVisibleDemons()
    {
      foreach (DemonModel demon in DemonList.Visible)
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
        _loadErrorDetails = null;
        _saveSlot = SaveSlot.Load(path);

        CharacterName = _saveSlot.Info.PlayerType == EPBGameModePlayer.ChildofLight
          ? "Aurora"
          : _saveSlot.Info.PlayerType.ToString();
        HasShards = _saveSlot.Info.PlayerType != EPBGameModePlayer.Bloodless;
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

        LoadAbilities();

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
        MapScale = DefaultMapScale;
        RefreshMapView();

        foreach (IListEntry entry in ListEntries)
        {
          entry.PropertyChanged += EntryChanged;
        }

        foreach (FamiliarExperienceModel familiar in FamiliarExperience)
        {
          familiar.PropertyChanged += EntryChanged;
        }

        if (!HasArchives && SelectedSection is (MainSection.Techniques or MainSection.Quests or MainSection.Demons))
        {
          SelectedSectionIndex = (int)MainSection.Stats;
        }

        if (!HasShards && SelectedSection == MainSection.Shards)
        {
          SelectedSectionIndex = (int)MainSection.Abilities;
        }
        else if (!HasInventory && SelectedSection == MainSection.Inventory)
        {
          SelectedSectionIndex = (int)MainSection.Stats;
        }
        else if (HasShards && SelectedSection == MainSection.Abilities)
        {
          SelectedSectionIndex = (int)MainSection.Shards;
        }

        LastSaveText = null;
        AcceptChanges();
        ItemList.Refresh();
        ShardList.Refresh();
        AbilityList.Refresh();
        TechniqueList.Refresh();
        QuestList.Refresh();
        DemonList.Refresh();

        _loadedSaveSlotPath = path;
        LoadedFileName = Path.GetFileName(path);
        IsSaveSlotLoaded = true;
      }
      catch(Exception ex)
      {
        string fileName = Path.GetFileName(path);
        LoadErrorText = $"{fileName} couldn't be loaded. Check that it is a story save (Story_Slot*.sav), not a system or classic mode save.{Environment.NewLine}{Environment.NewLine}{ex.Message}";
        _loadErrorDetails = $"BloodSaved {AppVersion}{Environment.NewLine}File: {fileName}{Environment.NewLine}{ex}";
      }
    }

    private async Task CopyLoadErrorAsync()
    {
      if (_loadErrorDetails == null)
      {
        return;
      }

      try
      {
        await _clipboardService.SetTextAsync(_loadErrorDetails);
      }
      catch (Exception ex)
      {
        _notificationService.ShowError("Copy failed", ex.Message);
        return;
      }

      _notificationService.ShowSuccess("Details copied", "Paste them into a bug report.");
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
      if (_saveSlot == null)
      {
        return;
      }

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

      //the inventory update above can't remove items, so this removes the materials of locked abilities
      foreach (BloodlessAbilityModel ability in Abilities.Where(a => a.IsDirty))
      {
        _saveSlot.SetBloodlessAbility(ability.Ability, ability.IsUnlocked);
      }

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

    private void LoadAbilities()
    {
      Abilities.Clear();
      if (!HasAbilities)
      {
        return;
      }

      foreach (BloodlessAbility ability in BloodlessAbilities.All)
      {
        Abilities.Add(new BloodlessAbilityModel(ability, InventoryItems.Single(i => i.ItemId == ability.Material)));
      }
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
      AlchemyDismantleCount = gameRecord.AlchemyDismantleCount;
      QuestClearCount = gameRecord.QuestClearCount;
      OpenTreasureBoxCount = gameRecord.OpenTreasureBoxCount;
      DestroyedCandleCount = gameRecord.DestroyedCandleCount;
      TotalOdChairAction = gameRecord.TotalODChairAction;
      TotalHairStyleChange = gameRecord.TotalHairStyleChange;
      TotalListenFairySong = gameRecord.TotalListenFairySong;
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
      gameRecord.AlchemyDismantleCount = AlchemyDismantleCount;
      gameRecord.QuestClearCount = QuestClearCount;
      gameRecord.OpenTreasureBoxCount = OpenTreasureBoxCount;
      gameRecord.DestroyedCandleCount = DestroyedCandleCount;
      gameRecord.TotalODChairAction = TotalOdChairAction;
      gameRecord.TotalHairStyleChange = TotalHairStyleChange;
      gameRecord.TotalListenFairySong = TotalListenFairySong;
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
      if (_saveSlot == null || _loadedSaveSlotPath == null)
      {
        return;
      }

      _notificationService.Clear();
      try
      {
        WriteChanges();
        _saveSlot.Save(_loadedSaveSlotPath);
      }
      catch (Exception ex)
      {
        ShowSaveError(LoadedFileName, ex);
        return;
      }

      AcceptChanges();
      LastSaveText = "Saved";
      _notificationService.ShowSuccess("Saved", $"Your changes were written to {LoadedFileName}.");
    }

    private void ShowSaveError(string? fileName, Exception ex)
    {
      //the write may have failed partway, so don't claim that the file is unchanged
      _notificationService.ShowError("Save failed",
        $"{fileName} was not saved and may be incomplete. Your edits are still open here: keep the editor open and try again, or use Save as to write a copy.{Environment.NewLine}{ex.Message}");
    }

    private async Task SaveAs(bool forceEncryption)
    {
      if (_saveSlot == null)
      {
        return;
      }

      IStorageFile? saveAsStorageFile = await _filePickerService.SaveFilePickerAsync($"Save {(forceEncryption ? "Encrypted" : "Decrypted")} As",
        "sav",
        filters: new[] { new FilePickerFileType("Save Slot") { Patterns = new[] { "*.sav" } }, FilePickerFileTypes.All });
      if (saveAsStorageFile != null)
      {
        _notificationService.Clear();
        try
        {
          WriteChanges();
          _saveSlot.Save(saveAsStorageFile.Path.LocalPath, forceEncryption);
        }
        catch (Exception ex)
        {
          ShowSaveError(saveAsStorageFile.Name, ex);
          return;
        }

        _notificationService.ShowSuccess($"{(forceEncryption ? "Encrypted" : "Decrypted")} copy saved", $"Your changes were written to {saveAsStorageFile.Name}.");
      }
    }

    private void CompleteMap()
    {
      if (_saveSlot == null)
      {
        return;
      }

      _saveSlot.SetMapFullyDiscovered();
      _mapCompleted = true;
      _mapRoomUndo.Clear();
      RefreshMapView();
    }

    public void SetMapRoomPointerPosition(double xFraction, double yFraction)
    {
      int x = MapFirstColumn + (int)(Math.Clamp(xFraction, 0, 0.999999) * MapColumns);
      int row = MapFirstRow + (int)(Math.Clamp(yFraction, 0, 0.999999) * MapRows);
      int index = (99 - row) * 200 + x;
      _mapRoomAtPointer = index;
    }

    private void UndiscoverMapRoom()
    {
      if (_saveSlot == null || !_mapRoomAtPointer.HasValue)
      {
        return;
      }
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
      if (_saveSlot == null || _mapRoomUndo.Count == 0)
      {
        return;
      }
      (int index, bool previousState) = _mapRoomUndo.Pop();
      _saveSlot.SetMapRoomDiscovered(index, previousState);
      RefreshMapView();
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

      //don't dispose the previous picture: the render thread may still be drawing it, so leave it to the garbage collector
      Map = DrawMap(_saveSlot.GetMapRooms());
      QueueSummaryRefresh();
    }

    private static SKPicture DrawMap(IEnumerable<MapRoom> rooms)
    {
      using (SKPictureRecorder recorder = new())
      using (SKPaint discovered = new() { Color = new SKColor(125, 180, 255) })
      using (SKPaint missing = new() { Color = new SKColor(122, 40, 58) })
      {
        SKCanvas canvas = recorder.BeginRecording(new SKRect(0, 0, MapColumns * MapCellWidth, MapRows * MapCellHeight));
        foreach (MapRoom room in rooms)
        {
          float x = (room.X - MapFirstColumn) * MapCellWidth;
          float y = (room.Y - MapFirstRow) * MapCellHeight;
          canvas.DrawRect(x + 1, y + 1, MapCellWidth - 2, MapCellHeight - 2, room.IsDiscovered ? discovered : missing);
        }

        return recorder.EndRecording();
      }
    }

    private async Task SaveMapAs(SKPicture? _)
    {
      if (_saveSlot == null)
      {
        return;
      }

      IStorageFile? saveAsStorageFile = await _filePickerService.SaveFilePickerAsync($"Save Map SVG As",
        "svg",
        filters: new[] { new FilePickerFileType("SVG Image") { Patterns = new[] { "*.svg" }, MimeTypes = new[] { "image/svg+xml" } } });
      if (saveAsStorageFile != null)
      {
        try
        {
          using (FileStream mapStream = new FileStream(saveAsStorageFile.Path.LocalPath, FileMode.Create))
          {
            using (StreamWriter mapWriter = new StreamWriter(mapStream))
            {
              mapWriter.Write(_saveSlot.GenerateSvgMap());
            }
          }
        }
        catch (Exception ex)
        {
          _notificationService.ShowError("Map export failed", $"{saveAsStorageFile.Name} was not exported.{Environment.NewLine}{ex.Message}");
          return;
        }

        _notificationService.ShowSuccess("Map exported", $"The map was written to {saveAsStorageFile.Name}.");
      }
    }

    private void CloseSaveSlot()
    {
      _notificationService.Clear();
      IsSaveSlotLoaded = false;
      _saveSlot = null;
      InventoryItems.Clear();
      Shards.Clear();
      Abilities.Clear();
      Techniques.Clear();
      Quests.Clear();
      Demons.Clear();
      FamiliarExperience.Clear();
      DemonsDiscoveredCount = 0;
      HasGameRecord = false;
      HasShards = true;
      //not disposed, for the same reason as in RefreshMapView
      Map = null;
      MapScale = DefaultMapScale;
      _loadedSaveSlotPath = null;
      LoadedFileName = null;
      LastSaveText = null;
      SelectedSectionIndex = (int)MainSection.Stats;
      ItemList.Reset();
      ShardList.Reset();
      AbilityList.Reset();
      TechniqueList.Reset();
      QuestList.Reset();
      DemonList.Reset();
      SelectedItemCategory = ItemCategories[0];
      SelectedShardCategory = ShardCategories[0];
      RefreshSummary();
    }
  }
}
