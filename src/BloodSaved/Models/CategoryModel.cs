using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BloodSaved.Models
{
  public partial class CategoryModel : ObservableObject
  {
    public ItemCategory Category { get; }

    public string Name { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    [NotifyPropertyChangedFor(nameof(Fraction))]
    private int _ownedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    [NotifyPropertyChangedFor(nameof(Fraction))]
    private int _totalCount;

    public string CountText => $"{OwnedCount}/{TotalCount}";

    public double Fraction => TotalCount == 0 ? 0 : OwnedCount / (double)TotalCount;

    public CategoryModel(ItemCategory category)
    {
      Category = category;
      Name = category.GetDescription();
    }
  }
}