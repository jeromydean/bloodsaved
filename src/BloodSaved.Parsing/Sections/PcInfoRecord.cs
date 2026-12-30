using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class PcInfoRecord
  {
    private static readonly string[] CanonicalPropertyOrder =
    [
      SaveConstants.m_ContinuousJumpKickCount,
      SaveConstants.m_TotalMoveDistance,
      SaveConstants.m_TotalBackStepMoveDistance,
      SaveConstants.m_ArtsUseNum,
      SaveConstants.m_ArtsExperience,
      SaveConstants.m_BloodSteeleAmount,
    ];

    private readonly List<SaveSection> _saveSections = new();

    public int ContinuousJumpKickCount { get; set; }

    public float TotalMoveDistance { get; set; }

    public float TotalBackStepMoveDistance { get; set; }

    public int[] ArtsUseNum { get; set; } = new int[TechniqueConstants.ArtsSlotCount];

    public int[] ArtsExperience { get; set; } = new int[TechniqueConstants.ArtsSlotCount];

    public float BloodSteeleAmount { get; set; }

    public Guid StructId { get; private set; }

    public bool HasSerializableData =>
      ContinuousJumpKickCount > 0
      || TotalMoveDistance != 0f
      || TotalBackStepMoveDistance != 0f
      || ArtsUseNum.Any(value => value != 0)
      || ArtsExperience.Any(value => value != 0)
      || BloodSteeleAmount != 0f;

    internal static PcInfoRecord Deserialize(SaveReader saveReader)
    {
      PcInfoRecord pcInfo = new PcInfoRecord();
      saveReader.ReadStructProperty(SaveConstants.PCInfo, out _, out int structLength, out Guid structId);
      pcInfo.StructId = structId;

      long structEnd = saveReader.CurrentPosition + structLength;
      while (saveReader.CurrentPosition < structEnd)
      {
        if (!saveReader.TryPeekProperty(out string name, out string type))
        {
          break;
        }

        switch (type)
        {
          case SaveConstants.IntProperty when string.Equals(name, SaveConstants.m_ContinuousJumpKickCount, StringComparison.Ordinal):
            pcInfo.ContinuousJumpKickCount = saveReader.ReadIntProperty(name);
            break;
          case SaveConstants.FloatProperty when string.Equals(name, SaveConstants.m_TotalMoveDistance, StringComparison.Ordinal):
            pcInfo.TotalMoveDistance = saveReader.ReadFloatProperty(name);
            break;
          case SaveConstants.FloatProperty when string.Equals(name, SaveConstants.m_TotalBackStepMoveDistance, StringComparison.Ordinal):
            pcInfo.TotalBackStepMoveDistance = saveReader.ReadFloatProperty(name);
            break;
          case SaveConstants.FloatProperty when string.Equals(name, SaveConstants.m_BloodSteeleAmount, StringComparison.Ordinal):
            pcInfo.BloodSteeleAmount = saveReader.ReadFloatProperty(name);
            break;
          case SaveConstants.ArrayProperty when string.Equals(name, SaveConstants.m_ArtsUseNum, StringComparison.Ordinal):
            saveReader.ReadArrayProperty(name, out _, out _, out int artsUseNumCount);
            pcInfo.ArtsUseNum = ReadInt32Array(saveReader, artsUseNumCount, TechniqueConstants.ArtsSlotCount);
            break;
          case SaveConstants.ArrayProperty when string.Equals(name, SaveConstants.m_ArtsExperience, StringComparison.Ordinal):
            saveReader.ReadArrayProperty(name, out _, out _, out int artsExperienceCount);
            pcInfo.ArtsExperience = ReadInt32Array(saveReader, artsExperienceCount, TechniqueConstants.ArtsSlotCount);
            break;
          case SaveConstants.IntProperty:
            saveReader.ReadIntProperty(name);
            break;
          case SaveConstants.FloatProperty:
            saveReader.ReadFloatProperty(name);
            break;
          case SaveConstants.BoolProperty:
            saveReader.ReadBoolProperty(name);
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
            throw saveReader.UnexpectedPropertyType(SaveConstants.PCInfo, name, type,
              SaveConstants.IntProperty, SaveConstants.FloatProperty, SaveConstants.BoolProperty, SaveConstants.NameProperty, SaveConstants.ArrayProperty, SaveConstants.MapProperty, SaveConstants.StructProperty);
        }

        pcInfo._saveSections.Add(saveReader.CloneSectionFromCheckpoint(name, type));
      }

      return pcInfo;
    }

    public byte[] Serialize()
    {
      using SaveWriter saveWriter = new SaveWriter();
      saveWriter.WriteStructProperty(SaveConstants.PCInfo, SaveConstants.PBPCRecord, StructId, out long structLengthOffset);
      long contentOffset = saveWriter.CurrentPosition;

      OrderedPropertyWriter.Write(
        saveWriter,
        _saveSections,
        CanonicalPropertyOrder,
        ShouldSynthesizeProperty,
        IsKnownProperty,
        propertyName => WriteKnownProperty(saveWriter, propertyName));

      saveWriter.WriteLengthPrefixedString(SaveConstants.None);

      saveWriter.PatchStructLength(structLengthOffset, contentOffset);

      return saveWriter.ToArray();
    }

    private bool ShouldSynthesizeArtsArrays()
    {
      return ArtsUseNum.Any(value => value != 0) || ArtsExperience.Any(value => value != 0);
    }

    private bool ShouldSynthesizeProperty(string propertyName)
    {
      return propertyName switch
      {
        SaveConstants.m_ContinuousJumpKickCount => ContinuousJumpKickCount > 0,
        SaveConstants.m_TotalMoveDistance => TotalMoveDistance != 0f,
        SaveConstants.m_TotalBackStepMoveDistance => TotalBackStepMoveDistance != 0f,
        SaveConstants.m_ArtsUseNum => ShouldSynthesizeArtsArrays(),
        SaveConstants.m_ArtsExperience => ShouldSynthesizeArtsArrays(),
        SaveConstants.m_BloodSteeleAmount => BloodSteeleAmount != 0f,
        _ => false,
      };
    }

    private static bool IsKnownProperty(string propertyName)
    {
      return CanonicalPropertyOrder.Contains(propertyName, StringComparer.Ordinal);
    }

    private void WriteKnownProperty(SaveWriter saveWriter, string propertyName)
    {
      switch (propertyName)
      {
        case SaveConstants.m_ContinuousJumpKickCount:
          saveWriter.WriteIntProperty(SaveConstants.m_ContinuousJumpKickCount, ContinuousJumpKickCount);
          break;
        case SaveConstants.m_TotalMoveDistance:
          saveWriter.WriteFloatProperty(SaveConstants.m_TotalMoveDistance, TotalMoveDistance);
          break;
        case SaveConstants.m_TotalBackStepMoveDistance:
          saveWriter.WriteFloatProperty(SaveConstants.m_TotalBackStepMoveDistance, TotalBackStepMoveDistance);
          break;
        case SaveConstants.m_ArtsUseNum:
          saveWriter.WriteIntArrayProperty(SaveConstants.m_ArtsUseNum, ArtsUseNum);
          break;
        case SaveConstants.m_ArtsExperience:
          saveWriter.WriteIntArrayProperty(SaveConstants.m_ArtsExperience, ArtsExperience);
          break;
        case SaveConstants.m_BloodSteeleAmount:
          saveWriter.WriteFloatProperty(SaveConstants.m_BloodSteeleAmount, BloodSteeleAmount);
          break;
      }
    }

    private static int[] ReadInt32Array(SaveReader saveReader, int count, int expectedCount)
    {
      if (count != expectedCount)
      {
        throw saveReader.Unexpected($"Expected {expectedCount} array entries but read {count}.");
      }

      return saveReader.ReadInt32Values(count);
    }
  }
}
