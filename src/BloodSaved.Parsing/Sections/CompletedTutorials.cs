using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class CompletedTutorials : ISerializableSection<CompletedTutorials>
  {
    public List<string> Tutorials { get; set; }
    public CompletedTutorials()
    {
      Tutorials = new List<string>();
    }

    public static CompletedTutorials Deserialize(SaveSection saveSection)
    {
      CompletedTutorials completedTutorials = new CompletedTutorials();
      using (SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset))
      {
        saveReader.ReadArrayProperty(SaveConstants.CompletedTutorials, out _, out int completedTutorialsLength, out int completedTutorialsCount);
        long completedTutorialsCountOffset = saveReader.CurrentPosition - 4;

        for (int t = 0; t < completedTutorialsCount; t++)
        {
          completedTutorials.Tutorials.Add(saveReader.ReadLengthPrefixedString());
        }

        if (!saveReader.EndOfStream)
        {
          throw saveReader.Unexpected($"Expected end of 'CompletedTutorials' section.");
        }

        saveReader.VerifyArrayLength(SaveConstants.CompletedTutorials, completedTutorialsCountOffset, completedTutorialsLength);

        if (completedTutorials.Tutorials.Count != completedTutorialsCount)
        {
          throw saveReader.Unexpected($"CompletedTutorials section has invalid count specified, specifed={completedTutorialsCount}, actual={completedTutorials.Tutorials.Count}.");
        }
      }
      return completedTutorials;
    }

    public byte[] Serialize()
    {
      using (SaveWriter saveWriter = new SaveWriter())
      {
        saveWriter.WriteNameArrayProperty(SaveConstants.CompletedTutorials, Tutorials);
        return saveWriter.ToArray();
      }
    }
  }
}