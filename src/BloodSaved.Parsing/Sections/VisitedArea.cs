using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class VisitedArea : ISerializableSection<VisitedArea>
  {
    public const string SectionName = "VisitedArea";

    public static readonly IReadOnlyList<string> CompleteMapAreas =
    [
      "ACT01_SIP",
      "ACT02_VIL",
      "ACT03_ENT",
      "ACT04_GDN",
      "ACT05_SAN",
      "ACT09_TRN",
      "ACT08_TWR",
      "ACT07_LIB",
      "ACT13_ARC",
      "ACT19_K2C",
      "ACT06_KNG",
      "ACT88_BKR003",
      "ACT11_UGD",
      "ACT12_SND",
      "ACT14_TAR",
      "ACT17_RVA",
      "ACT51_EBT",
      "ACT15_JPN",
      "ACT88_BKR004",
      "ACT20_JRN",
      "ACT10_BIG",
      "ACT18_ICE",
      "ACT88_BKR001",
      "ACT88_BKR002",
    ];

    public List<string> Areas { get; } = [];
    public bool IsDirty { get; private set; }

    public static VisitedArea Deserialize(SaveSection saveSection)
    {
      VisitedArea visitedArea = new();
      using SaveReader saveReader = new(saveSection.Data);
      visitedArea.Areas.AddRange(saveReader.ReadNameArrayProperty(SectionName));
      saveReader.VerifyEndOfElement(SectionName);

      return visitedArea;
    }

    public void SetAllAreasVisited()
    {
      foreach (string area in CompleteMapAreas)
      {
        if (!Areas.Contains(area, StringComparer.Ordinal))
        {
          Areas.Add(area);
        }
      }

      IsDirty = true;
    }

    public byte[] Serialize()
    {
      using SaveWriter saveWriter = new();
      saveWriter.WriteNameArrayProperty(SectionName, Areas);
      return saveWriter.ToArray();
    }
  }
}
