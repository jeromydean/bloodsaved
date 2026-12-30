using System.Globalization;
using System.Security.Cryptography;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;

namespace BloodSaved.Parsing.Tests
{
  /// <summary>
  /// Locks the exact bytes written by the largest edits, so a refactor can prove it changed nothing.
  /// The hashes record current behavior, not proven-correct behavior. If one fails after a refactor, the
  /// refactor changed the output. After an intended behavior change, check the new output, then update the hash.
  /// </summary>
  public class GoldenOutputTests
  {
    private const string NewGame = TestSavePaths.StorySaves.StartOfNormalMiriamGame;
    private const string EarlyGame = TestSavePaths.StorySaves.AfterArvantvilleWarpRoomEntry;
    private const string LateGame = TestSavePaths.StorySaves.NativeAllQuestsComplete;

    [Theory]
    [InlineData("None", NewGame, "8974BA6BD7D4ED056F555DE91B0FA0F9")]
    [InlineData("None", EarlyGame, "20410BF56D22C9167E2D98343F08535A")]
    [InlineData("None", LateGame, "EF7A013589FD15B91D9D17ED02ABC5FD")]
    [InlineData("AddAll", NewGame, "AD31F4A74A6DBB6E6CBE5CB0D583C2A6")]
    [InlineData("AddAll", EarlyGame, "05B91C69BE1BB96142F0A430271689B6")]
    [InlineData("AddAll", LateGame, "77737AB0EC6A8E3B8B4C26FAD0D06885")]
    [InlineData("FullMap", NewGame, "ED5E92427E5F71AE69B3AE095FCAC450")]
    [InlineData("FullMap", EarlyGame, "B7935FB5E8CF05C71C2994FEE2AC02C6")]
    [InlineData("FullMap", LateGame, "DB455FB77B54E51CC823D4EA75FAAED5")]
    [InlineData("AllQuests", NewGame, "6A087F11DDE64C657E275181E746E577")]
    [InlineData("AllQuests", EarlyGame, "B4E012973D12ED543D26BCFB4A57F238")]
    [InlineData("AllQuests", LateGame, "EF7A013589FD15B91D9D17ED02ABC5FD")]
    [InlineData("AllDemons", NewGame, "A933C396085D62B50D47AB2CC8C16658")]
    [InlineData("AllDemons", EarlyGame, "08511609A5B78C20FA70749C9D912856")]
    [InlineData("AllDemons", LateGame, "5E9915DECA21C3975292E86C57D21BFC")]
    [InlineData("AllTechniques", NewGame, "4717375183F225A99CCA53BAF472E4E7")]
    [InlineData("AllTechniques", EarlyGame, "555506DAFB751942F1AF96F969E35733")]
    [InlineData("AllTechniques", LateGame, "83EB50B34F7A0F67517D9A3200B6DACE")]
    public void EditProducesTheRecordedBytes(string edit, string sha256Hex, string expectedHash)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);
      CultureInfo previousCulture = CultureInfo.CurrentCulture;
      try
      {
        //new items are sorted with the current culture, so pin it
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Apply(edit, saveSlot);

        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(SaveTestHelper.SaveToBytes(saveSlot, forceEncryption: false)))[..32]);
      }
      finally
      {
        CultureInfo.CurrentCulture = previousCulture;
      }
    }

    private static void Apply(string edit, SaveSlot saveSlot)
    {
      switch (edit)
      {
        case "None":
          break;
        case "AddAll":
          saveSlot.AddAll();
          break;
        case "FullMap":
          saveSlot.SetMapFullyDiscovered();
          break;
        case "AllQuests":
          saveSlot.CompleteAllQuests();
          break;
        case "AllDemons":
          saveSlot.GameRecord!.SetAllDemonsDiscovered();
          break;
        case "AllTechniques":
          foreach (ArtsId artsId in Enum.GetValues<ArtsId>().Where(artsId => artsId.HasMastery()))
          {
            saveSlot.GameRecord!.SetArtsMastered(artsId, mastered: true);
          }

          break;
        default:
          throw new ArgumentOutOfRangeException(nameof(edit));
      }
    }
  }
}