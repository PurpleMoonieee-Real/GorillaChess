using System;

using System.Diagnostics;

using System.IO;

using System.IO.Compression;

using System.Linq;

using System.Threading.Tasks;

using System.Collections;

using BepInEx;

using UnityEngine;

using UnityEngine.Networking;



namespace GorillaChess.Engine;













internal sealed class StockfishInstaller : MonoBehaviour

{

    internal const string DownloadUrl =

        "https://github.com/official-stockfish/Stockfish/releases/download/sf_19/stockfish-windows-x86-64-universal.zip";



    private const string InstallFolderName = "Stockfish19";

    private const string ArchiveName = "stockfish19-windows-x64.zip";

    private bool _installing;

    private Process? _process;

    private GameObject? _notificationObject;

    private TextMesh? _notificationText;

    private Coroutine? _notificationRoutine;



    internal bool IsInstalling => _installing;

    internal bool IsInstalled => ExecutablePath != null;



    internal string InstallDirectory => Path.Combine(

        Paths.PluginPath, "GorillaChess", "Engine", InstallFolderName);



    internal string? ExecutablePath

    {

        get

        {

            if (!Directory.Exists(InstallDirectory)) return null;

            return Directory.GetFiles(InstallDirectory, "*.exe", SearchOption.AllDirectories)

                .FirstOrDefault(path => Path.GetFileName(path).StartsWith(

                    "stockfish", StringComparison.OrdinalIgnoreCase) && new FileInfo(path).Length > 1024 * 1024);

        }

    }





    internal void EnsureInstalled()

    {

        string? executable = ExecutablePath;

        if (executable != null)

        {

            Plugin.Log.LogInfo("Stockfish 19 executable verified at " + executable);

            return;

        }



        if (_installing)

        {

            Plugin.Log.LogInfo("Stockfish 19 installation is already running.");

            return;

        }



        ShowNotification("Stockfish Not Installed, Installing now...");

        StartCoroutine(InstallRoutine());

    }



    private IEnumerator InstallRoutine()

    {

        _installing = true;

        string engineRoot = Path.Combine(Paths.PluginPath, "GorillaChess", "Engine");

        string tempDirectory = Path.Combine(engineRoot, "Stockfish19.tmp");

        string archivePath = Path.Combine(engineRoot, ArchiveName);

        string? downloadError = null;



        UnityWebRequest? request = null;

        UnityWebRequestAsyncOperation? operation = null;

        try

        {

            Directory.CreateDirectory(engineRoot);

            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true);

            Directory.CreateDirectory(tempDirectory);

            if (File.Exists(archivePath)) File.Delete(archivePath);



            Plugin.Log.LogInfo("Downloading Stockfish 19...");

            request = UnityWebRequest.Get(DownloadUrl);

            request.timeout = 180;

            request.downloadHandler = new DownloadHandlerFile(archivePath);

            operation = request.SendWebRequest();

        }

        catch (Exception setupError)

        {

            Plugin.Log.LogError("Could not prepare Stockfish download: " + setupError);

            _installing = false;

            _notificationRoutine = StartCoroutine(FinishNotification("Stockfish installation failed."));

            yield break;

        }



        while (!operation.isDone)

        {

            Plugin.Log.LogDebug(

                $"Stockfish download: {request.downloadProgress * 100f:0}%");

            yield return null;

        }



        if (request!.result != UnityWebRequest.Result.Success)

            downloadError = "Stockfish download failed: " + request.error;

        request.Dispose();



        bool installed = false;

        try

        {

            if (downloadError != null) throw new IOException(downloadError);

            if (!File.Exists(archivePath) || new FileInfo(archivePath).Length < 1024 * 1024)

                throw new InvalidDataException("Downloaded Stockfish archive is missing or unexpectedly small.");



            Plugin.Log.LogInfo("Extracting Stockfish 19...");

            ExtractZipSafely(archivePath, tempDirectory);



            string? executable = Directory.GetFiles(tempDirectory, "*.exe", SearchOption.AllDirectories)

                .FirstOrDefault(path => Path.GetFileName(path).StartsWith(

                    "stockfish", StringComparison.OrdinalIgnoreCase));

            if (executable == null || new FileInfo(executable).Length < 1024 * 1024)

                throw new InvalidDataException("The archive did not contain a valid-looking Stockfish executable.");



            string finalDirectory = InstallDirectory;

            string backupDirectory = finalDirectory + ".old";

            if (Directory.Exists(backupDirectory)) Directory.Delete(backupDirectory, true);

            if (Directory.Exists(finalDirectory)) Directory.Move(finalDirectory, backupDirectory);

            Directory.Move(tempDirectory, finalDirectory);

            if (Directory.Exists(backupDirectory)) Directory.Delete(backupDirectory, true);



            string? installedExecutable = ExecutablePath;

            if (installedExecutable == null)

                throw new InvalidDataException("Stockfish executable was not present after extraction.");

            installed = true;

            Plugin.Log.LogInfo("Stockfish 19 installation verified at " + installedExecutable);

        }

        catch (Exception ex)

        {

            Plugin.Log.LogError("Stockfish installation failed: " + ex);

            if (Directory.Exists(tempDirectory))

            {

                try { Directory.Delete(tempDirectory, true); }

                catch (Exception cleanupError) { Plugin.Log.LogWarning("Could not clean temporary Stockfish files: " + cleanupError.Message); }

            }

        }

        finally

        {

            if (File.Exists(archivePath))

            {

                try { File.Delete(archivePath); }

                catch (Exception cleanupError) { Plugin.Log.LogWarning("Could not remove Stockfish archive: " + cleanupError.Message); }

            }

            _installing = false;

        }



        _notificationRoutine = StartCoroutine(FinishNotification(installed

            ? "Stockfish Installed!"

            : "Stockfish installation failed."));

    }



    private void ShowNotification(string message)

    {

        if (_notificationRoutine != null)

        {

            StopCoroutine(_notificationRoutine);

            _notificationRoutine = null;

        }



        if (_notificationObject != null)

            Destroy(_notificationObject);



        Camera? camera = Camera.main;

        if (camera == null)

        {

            Plugin.Log.LogWarning("Could not display Stockfish notification: main camera unavailable.");

            return;

        }



        _notificationObject = new GameObject("GorillaChess_StockfishNotification");

        _notificationObject.transform.SetParent(camera.transform, false);

        _notificationObject.transform.localPosition = new Vector3(0f, -0.22f, 0.9f);

        _notificationObject.transform.localRotation = Quaternion.identity;



        _notificationText = _notificationObject.AddComponent<TextMesh>();

        _notificationText.text = message;

        _notificationText.anchor = TextAnchor.MiddleCenter;

        _notificationText.alignment = TextAlignment.Center;

        _notificationText.fontSize = 48;

        _notificationText.characterSize = 0.006f;

        _notificationText.color = new Color(0.96f, 0.86f, 0.68f, 1f);

        _notificationText.richText = false;

    }



    private IEnumerator FinishNotification(string finalMessage)

    {

        if (_notificationText == null || _notificationObject == null)

            yield break;



        _notificationText.text = finalMessage;

        yield return new WaitForSeconds(1.75f);



        const float fadeDuration = 0.8f;

        float elapsed = 0f;

        Color initial = _notificationText.color;

        while (elapsed < fadeDuration && _notificationText != null)

        {

            elapsed += Time.deltaTime;

            Color faded = initial;

            faded.a = Mathf.Lerp(initial.a, 0f, Mathf.Clamp01(elapsed / fadeDuration));

            _notificationText.color = faded;

            yield return null;

        }



        if (_notificationObject != null)

            Destroy(_notificationObject);

        _notificationObject = null;

        _notificationText = null;

        _notificationRoutine = null;

    }











    private static void ExtractZipSafely(string zipPath, string destination)

    {

        string root = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;

        using var archive = ZipFile.OpenRead(zipPath);

        long totalExpandedBytes = 0;



        foreach (ZipArchiveEntry entry in archive.Entries)

        {

            if (string.IsNullOrEmpty(entry.FullName)) continue;

            string normalized = entry.FullName.Replace('/', Path.DirectorySeparatorChar);

            if (Path.IsPathRooted(normalized))

                throw new InvalidDataException("ZIP contains a rooted path.");



            string outputPath = Path.GetFullPath(Path.Combine(destination, normalized));

            if (!outputPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))

                throw new InvalidDataException("ZIP contains a path traversal entry.");





            int unixMode = (entry.ExternalAttributes >> 16) & 0xF000;

            if (unixMode == 0xA000) continue;



            if (entry.FullName.EndsWith("/", StringComparison.Ordinal) ||

                entry.FullName.EndsWith("\\", StringComparison.Ordinal))

            {

                Directory.CreateDirectory(outputPath);

                continue;

            }



            totalExpandedBytes += entry.Length;

            if (totalExpandedBytes > 512L * 1024 * 1024)

                throw new InvalidDataException("ZIP expands beyond the 512 MB safety limit.");



            string? parent = Path.GetDirectoryName(outputPath);

            if (parent != null) Directory.CreateDirectory(parent);

            using Stream input = entry.Open();

            using Stream output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);

            input.CopyTo(output);

        }

    }





    internal Process StartEngine()

    {

        if (_installing) throw new InvalidOperationException("Stockfish is still installing.");

        string? executable = ExecutablePath;

        if (executable == null) throw new FileNotFoundException("Stockfish 19 is not installed. Call EnsureInstalled() first.");



        StopEngine();

        _process = Process.Start(new ProcessStartInfo

        {

            FileName = executable,

            WorkingDirectory = Path.GetDirectoryName(executable)!,

            UseShellExecute = false,

            CreateNoWindow = true,

            RedirectStandardInput = true,

            RedirectStandardOutput = true,

            RedirectStandardError = false

        }) ?? throw new InvalidOperationException("Could not start Stockfish.");



        if (_process.HasExited)

            throw new InvalidOperationException("Stockfish exited immediately after process startup.");

        Plugin.Log.LogInfo("Stockfish process started (PID " + _process.Id + ") from " + executable);



        return _process;

    }





    internal IEnumerator FindBestMoveRoutine(string fen, int skillLevel, int moveTimeMs, Action<string> completed)

    {

        Task<string>? task = null;

        Exception? startupError = null;

        try

        {

            task = SearchBestMoveAsync(fen, skillLevel, moveTimeMs);

        }

        catch (Exception ex)

        {

            startupError = ex;

        }



        if (startupError != null || task == null)

        {

            Plugin.Log.LogError("Stockfish UCI startup failed: " + startupError);

            completed(string.Empty);

            yield break;

        }



        while (!task.IsCompleted) yield return null;

        if (task.IsFaulted)

        {

            Plugin.Log.LogError("Stockfish UCI search failed: " + task.Exception);

            completed(string.Empty);

            yield break;

        }

        if (task.IsCanceled)

        {

            completed(string.Empty);

            yield break;

        }

        completed(task.Result ?? string.Empty);

    }



    private async Task<string> SearchBestMoveAsync(string fen, int skillLevel, int moveTimeMs)

    {

        Process process = StartEngine();

        try

        {

            Plugin.Log.LogInfo("Stockfish UCI: sending uci handshake.");

            process.StandardInput.WriteLine("uci");

            string uciReply = await ReadUntilWithTimeoutAsync(process, line => line.Trim() == "uciok", "uciok");

            Plugin.Log.LogInfo("Stockfish UCI handshake ready: " + uciReply.Trim());



            int boundedSkill = Math.Max(0, Math.Min(20, skillLevel));

            process.StandardInput.WriteLine("setoption name Skill Level value " + boundedSkill);

            Plugin.Log.LogInfo("Stockfish UCI: skill level " + boundedSkill + ".");

            process.StandardInput.WriteLine("isready");

            string readyReply = await ReadUntilWithTimeoutAsync(process, line => line.Trim() == "readyok", "readyok");

            Plugin.Log.LogInfo("Stockfish UCI ready: " + readyReply.Trim());



            Plugin.Log.LogInfo("Stockfish UCI: sending position FEN " + fen);

            process.StandardInput.WriteLine("position fen " + fen);

            int boundedMoveTime = Math.Max(100, moveTimeMs);

            process.StandardInput.WriteLine("go movetime " + boundedMoveTime);

            Plugin.Log.LogInfo("Stockfish UCI: search started for " + boundedMoveTime + " ms.");

            string bestLine = await ReadUntilWithTimeoutAsync(process,

                line => line.StartsWith("bestmove ", StringComparison.Ordinal), "bestmove");

            string[] parts = bestLine.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            string move = parts.Length >= 2 ? parts[1] : string.Empty;

            Plugin.Log.LogInfo("Stockfish UCI bestmove response: " + bestLine.Trim());

            return move;

        }

        finally

        {

            StopEngine();

        }

    }



    private static async Task<string> ReadUntilAsync(Process process, Func<string, bool> predicate)

    {

        while (true)

        {

            string? line = await process.StandardOutput.ReadLineAsync();

            if (line == null) throw new EndOfStreamException("Stockfish closed its output before completing the UCI response.");

            Plugin.Log.LogDebug("Stockfish > " + line);

            if (predicate(line)) return line;

        }

    }



    private static async Task<string> ReadUntilWithTimeoutAsync(Process process, Func<string, bool> predicate, string stage)

    {

        Task<string> readTask = ReadUntilAsync(process, predicate);

        Task finished = await Task.WhenAny(readTask, Task.Delay(20000));

        if (finished != readTask) throw new TimeoutException("Stockfish timed out waiting for " + stage + ".");

        return await readTask;

    }



    internal void StopEngine()

    {

        try

        {

            if (_process != null && !_process.HasExited)

            {

                _process.StandardInput.WriteLine("quit");

                if (!_process.WaitForExit(1000)) _process.Kill();

            }

        }

        catch (Exception ex)

        {

            Plugin.Log.LogWarning("Error stopping Stockfish: " + ex.Message);

        }

        finally

        {

            _process?.Dispose();

            _process = null;

        }

    }



    private void OnDestroy() => StopEngine();

}
