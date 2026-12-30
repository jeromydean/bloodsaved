using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing.Tests
{
  public class CompletedTutorialsTests
  {
    [Fact]
    public void AddedTutorialPersistsThroughSave()
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      string[] before = [.. saveSlot.CompletedTutorials!.Tutorials];
      Assert.NotEmpty(before);
      saveSlot.CompletedTutorials.Tutorials.Add("TestTutorial");

      Assert.Equal([.. before, "TestTutorial"], SaveTestHelper.Reload(saveSlot).CompletedTutorials!.Tutorials);
    }

    [Fact]
    public void SerializedBytesMatchTheSaveFormat()
    {
      CompletedTutorials tutorials = new() { Tutorials = ["First", "Second"] };

      Assert.Equal(
        RawBytes.ArrayProperty("CompletedTutorials", "NameProperty", 2, RawBytes.String("First"), RawBytes.String("Second")),
        tutorials.Serialize());
    }

    [Fact]
    public void WrongLengthIsRejected()
    {
      byte[] data = RawBytes.ArrayProperty("CompletedTutorials", "NameProperty", 1, RawBytes.String("First"));
      int lengthOffset = RawBytes.String("CompletedTutorials").Length + RawBytes.String("ArrayProperty").Length;
      data[lengthOffset]++;

      Assert.Throws<InvalidDataException>(() => CompletedTutorials.Deserialize(new SaveSection { Data = data }));
    }
  }
}