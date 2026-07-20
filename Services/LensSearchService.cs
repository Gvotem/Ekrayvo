using System.Diagnostics;
using System.Net;
using Drawing = System.Drawing;

namespace Ekrayvo.Services;

public sealed class LensSearchService
{
    public Task SearchAsync(Drawing.Bitmap bitmap, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var memory = new MemoryStream();
        bitmap.Save(memory, Drawing.Imaging.ImageFormat.Png);
        var base64 = Convert.ToBase64String(memory.ToArray());

        var endpoint = $"https://lens.google.com/v3/upload?ep=cntpubb&hl=ru&st={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}&re=df&s=4&vpw={bitmap.Width}&vph={bitmap.Height}";
        var tempDirectory = Path.Combine(Path.GetTempPath(), "Ekrayvo");
        Directory.CreateDirectory(tempDirectory);
        CleanupOldPages(tempDirectory);

        var pagePath = Path.Combine(tempDirectory, $"lens-upload-{Guid.NewGuid():N}.html");
        var html = $$$"""
        <!doctype html>
        <html lang="ru">
        <head>
          <meta charset="utf-8">
          <meta name="referrer" content="no-referrer">
          <title>Ekrayvo</title>
          <style>
            html,body{height:100%;margin:0;background:#202020;color:#f7f8fa;font:14px 'Segoe UI',sans-serif}
            body{display:grid;place-items:center}.box{text-align:center}.spinner{width:30px;height:30px;margin:0 auto 16px;border:3px solid #3a3a3a;border-top-color:#ff9d43;border-radius:50%;animation:r .8s linear infinite}@keyframes r{to{transform:rotate(360deg)}}
          </style>
        </head>
        <body>
          <div class="box"><div class="spinner"></div><div>Открываю результаты Google Lens…</div></div>
          <form id="lensForm" action="{{{WebUtility.HtmlEncode(endpoint)}}}" method="post" enctype="multipart/form-data">
            <input id="imageInput" name="encoded_image" type="file" accept="image/png" hidden>
          </form>
          <script>
            (() => {
              try {
                const raw = atob('{{{base64}}}');
                const bytes = new Uint8Array(raw.length);
                for (let i = 0; i < raw.length; i++) bytes[i] = raw.charCodeAt(i);
                const file = new File([bytes], 'ekrayvo.png', {type:'image/png'});
                const transfer = new DataTransfer();
                transfer.items.add(file);
                document.getElementById('imageInput').files = transfer.files;
                document.getElementById('lensForm').submit();
              } catch (error) {
                document.querySelector('.box').textContent = 'Не удалось подготовить изображение: ' + error;
              }
            })();
          </script>
        </body>
        </html>
        """;
        File.WriteAllText(pagePath, html, new System.Text.UTF8Encoding(false));
        OpenInChrome(new Uri(pagePath).AbsoluteUri);
        return Task.CompletedTask;
    }

    private static void CleanupOldPages(string directory)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(directory, "lens-upload-*.html"))
            {
                if (File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-1)) File.Delete(file);
            }
        }
        catch { /* Temporary-file cleanup must never block a search. */ }
    }

    private static void OpenInChrome(string url)
    {
        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "Application", "chrome.exe")
        };
        var chrome = candidates.FirstOrDefault(File.Exists);
        var info = chrome is not null
            ? new ProcessStartInfo(chrome, $"--new-tab \"{url}\"") { UseShellExecute = true }
            : new ProcessStartInfo(url) { UseShellExecute = true };
        Process.Start(info);
    }
}
