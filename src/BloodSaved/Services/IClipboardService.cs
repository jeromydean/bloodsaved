using System.Threading.Tasks;

namespace BloodSaved.Services
{
  public interface IClipboardService
  {
    Task SetTextAsync(string text);
  }
}