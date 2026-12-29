using System;
using System.IO;

namespace FlightStreamDeck.Logics;

public class EmbedLinkLogic
{
    private readonly IAction action;

    public interface IAction
    {
        Task RefreshSettingsAsync();
        string? GetImagePath(string fileKey);
        string? GetImageBase64(string fileKey);
        void SetImagePath(string fileKey, string path);
        void SetImageBase64(string fileKey, string? base64);
    }

    public EmbedLinkLogic(IAction action)
    {
        this.action = action;
    }

    public async Task ConvertLinkToEmbedAsync(string? fileKey)
    {
        if (fileKey != null)
        {
            var imagePath = action.GetImagePath(fileKey);
            if (File.Exists(imagePath))
            {
                action.SetImageBase64(fileKey, Convert.ToBase64String(File.ReadAllBytes(imagePath)));
                await action.RefreshSettingsAsync();
            }
        }
    }

    public async Task ConvertEmbedToLinkAsync(string? fileKey)
    {
        if (fileKey == null) return;

        var imagePath = action.GetImagePath(fileKey);
        var base64 = action.GetImageBase64(fileKey);
        if (imagePath != null && base64 != null)
        {
            var path = await SaveFileDialog.ShowAsync(Path.GetFileName(imagePath));
            if (path != null)
            {
                File.WriteAllBytes(path, Convert.FromBase64String(base64));
                action.SetImageBase64(fileKey, null);
                action.SetImagePath(fileKey, path.Replace("\\", "/"));
                await action.RefreshSettingsAsync();
            }
        }
    }
}
