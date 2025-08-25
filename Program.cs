using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

public static class FileInputHelper
{
    // Get the project directory (where the executable is running from)
    public static string GetProjectDirectory()
    {
        return AppDomain.CurrentDomain.BaseDirectory;
    }

    // Get default video files directory within project
    public static string GetDefaultVideosDirectory()
    {
        string videosDir = Path.Combine(GetProjectDirectory(), "InputVideos"); // Changed to match VideoConverter
        if (!Directory.Exists(videosDir))
            Directory.CreateDirectory(videosDir);
        return videosDir;
    }

    // Method to select single file with project directory as default
    public static string SelectSingleFile(string defaultDirectory = null)
    {
        defaultDirectory ??= GetDefaultVideosDirectory();
        
        Console.WriteLine($"\nCurrent project directory: {GetProjectDirectory()}");
        Console.WriteLine($"Default videos directory: {defaultDirectory}");
        Console.WriteLine("\nPlease enter the path to the video file:");
        Console.WriteLine("(Press Enter to use default videos directory, or type 'project' for project root)");
        Console.Write("File path: ");
        
        string input = Console.ReadLine().Trim('"').Trim();

        if (string.IsNullOrEmpty(input))
        {
            // User pressed Enter - show files in default directory
            return SelectFromDefaultDirectory(defaultDirectory);
        }
        else if (input.ToLower() == "project")
        {
            // User typed 'project' - use project root
            return SelectFromProjectRoot();
        }
        else if (File.Exists(input))
        {
            return input;
        }
        else if (Directory.Exists(input))
        {
            return SelectFromCustomDirectory(input);
        }
        else
        {
            // Check if file exists in default directory
            string possiblePath = Path.Combine(defaultDirectory, input);
            if (File.Exists(possiblePath))
                return possiblePath;
            
            Console.WriteLine("File not found. Please try again.");
            return null;
        }
    }

    private static string SelectFromDefaultDirectory(string defaultDirectory)
    {
        var files = GetVideoFilesInDirectory(defaultDirectory);
        if (files.Count == 0)
        {
            Console.WriteLine($"No video files found in {defaultDirectory}");
            Console.WriteLine("Please enter a full file path manually:");
            return Console.ReadLine().Trim('"').Trim();
        }

        Console.WriteLine($"\nFiles found in default directory:");
        for (int i = 0; i < files.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {Path.GetFileName(files[i])}");
        }

        Console.Write($"\nSelect file (1-{files.Count}) or enter custom path: ");
        string choice = Console.ReadLine();

        if (int.TryParse(choice, out int index) && index >= 1 && index <= files.Count)
        {
            return files[index - 1];
        }
        else
        {
            return choice; // Assume it's a custom path
        }
    }

    private static string SelectFromProjectRoot()
    {
        var files = GetVideoFilesInDirectory(GetProjectDirectory());
        if (files.Count == 0)
        {
            Console.WriteLine("No video files found in project root directory.");
            return SelectSingleFile(); // Fall back to default behavior
        }

        Console.WriteLine($"\nFiles found in project root:");
        for (int i = 0; i < files.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {Path.GetFileName(files[i])}");
        }

        Console.Write($"\nSelect file (1-{files.Count}): ");
        if (int.TryParse(Console.ReadLine(), out int index) && index >= 1 && index <= files.Count)
        {
            return files[index - 1];
        }

        return null;
    }

    private static string SelectFromCustomDirectory(string directoryPath)
    {
        var files = GetVideoFilesInDirectory(directoryPath);
        if (files.Count == 0)
        {
            Console.WriteLine("No video files found in the specified directory.");
            return null;
        }

        Console.WriteLine($"\nFiles found in {directoryPath}:");
        for (int i = 0; i < files.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {Path.GetFileName(files[i])}");
        }

        Console.Write($"\nSelect file (1-{files.Count}): ");
        if (int.TryParse(Console.ReadLine(), out int index) && index >= 1 && index <= files.Count)
        {
            return files[index - 1];
        }

        return null;
    }

    private static List<string> GetVideoFilesInDirectory(string directoryPath)
    {
        var supportedExtensions = new[] { ".mp4", ".mov", ".avi", ".mkv", ".m4v", ".ts", ".m2ts", ".webm" };
        return Directory.GetFiles(directoryPath)
                       .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower()))
                       .ToList();
    }

    // Added missing method
    public static List<string> SelectMultipleFiles()
    {
        var filePaths = new List<string>();
        
        Console.WriteLine("Enter file paths (one per line). Press Enter twice to finish:");
        
        while (true)
        {
            Console.Write("File path: ");
            string filePath = Console.ReadLine().Trim('"').Trim();
            
            if (string.IsNullOrEmpty(filePath))
                break;
            
            if (File.Exists(filePath))
                filePaths.Add(filePath);
            else
                Console.WriteLine("File not found. Skipping...");
        }

        return filePaths;
    }
}

public class FileConversionResult
{
    public string InputPath { get; set; }
    public string OutputPath { get; set; }
    public bool Success { get; set; }
    public string Error { get; set; }
}

public class VideoConverter
{
    private readonly string _ffmpegPath;
    private readonly string _defaultInputDirectory;
    private readonly string _defaultOutputDirectory;

    public VideoConverter(string ffmpegPath, string defaultInputDirectory = null, string defaultOutputDirectory = null)
    {
        _ffmpegPath = ffmpegPath;
        _defaultInputDirectory = defaultInputDirectory ?? GetDefaultVideosDirectory();
        _defaultOutputDirectory = defaultOutputDirectory ?? GetDefaultOutputDirectory();

        // Create directories if they don't exist
        EnsureDirectoryExists(_defaultInputDirectory);
        EnsureDirectoryExists(_defaultOutputDirectory);
    }

    private string GetDefaultVideosDirectory()
    {
        string videosDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "InputVideos");
        return videosDir;
    }

    private string GetDefaultOutputDirectory()
    {
        string outputDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ConvertedVideos");
        return outputDir;
    }

    private void EnsureDirectoryExists(string path)
    {
        if (!Directory.Exists(path))
            Directory.CreateDirectory(path);
    }

    public string DefaultInputDirectory => _defaultInputDirectory;
    public string DefaultOutputDirectory => _defaultOutputDirectory;

    // Enhanced conversion method with default paths
    public async Task<bool> ConvertWithDefaultsAsync(
        string inputFileName,
        Action<string> progressCallback = null,
        string preset = "medium",
        int crf = 23)
    {
        string inputPath;

        // Check if inputFileName is already a full path
        if (File.Exists(inputFileName))
        {
            inputPath = inputFileName;
        }
        else
        {
            // Assume it's a filename in the default input directory
            inputPath = Path.Combine(_defaultInputDirectory, inputFileName);
            if (!File.Exists(inputPath))
            {
                throw new FileNotFoundException($"File not found in default input directory: {inputPath}");
            }
        }

        string outputPath = GetOutputPath(inputPath, _defaultOutputDirectory, "hevc");

        return await ConvertH264ToHEVCAsync(inputPath, outputPath, progressCallback, preset, crf);
    }

    // Added missing method
    public async Task<bool> ConvertSingleFileAsync(
        string inputFilePath, 
        string outputDirectory = null,
        Action<string> progressCallback = null,
        string preset = "medium",
        int crf = 23)
    {
        if (!File.Exists(inputFilePath))
            throw new FileNotFoundException("Input file not found", inputFilePath);

        string outputPath = GetOutputPath(inputFilePath, outputDirectory, "hevc");
        
        return await ConvertH264ToHEVCAsync(inputFilePath, outputPath, progressCallback, preset, crf);
    }

    // Added missing method
    public async Task<List<FileConversionResult>> ConvertMultipleFilesAsync(
        List<string> inputFilePaths,
        string outputDirectory = null,
        Action<string, string> progressCallback = null,
        string preset = "medium",
        int crf = 23)
    {
        var results = new List<FileConversionResult>();
        
        foreach (var inputFilePath in inputFilePaths)
        {
            if (!File.Exists(inputFilePath))
            {
                results.Add(new FileConversionResult 
                { 
                    InputPath = inputFilePath, 
                    Success = false, 
                    Error = "File not found" 
                });
                continue;
            }

            try
            {
                string outputPath = GetOutputPath(inputFilePath, outputDirectory, "hevc");
                
                progressCallback?.Invoke(inputFilePath, "Starting conversion...");
                
                bool success = await ConvertH264ToHEVCAsync(
                    inputFilePath, 
                    outputPath, 
                    progress => progressCallback?.Invoke(inputFilePath, progress),
                    preset, 
                    crf
                );

                results.Add(new FileConversionResult 
                { 
                    InputPath = inputFilePath, 
                    OutputPath = outputPath, 
                    Success = success 
                });
            }
            catch (Exception ex)
            {
                results.Add(new FileConversionResult 
                { 
                    InputPath = inputFilePath, 
                    Success = false, 
                    Error = ex.Message 
                });
            }
        }

        return results;
    }

    private string GetOutputPath(string inputFilePath, string outputDirectory, string format)
    {
        string fileName = Path.GetFileNameWithoutExtension(inputFilePath);
        string extension = Path.GetExtension(inputFilePath);
        
        string outputExtension = format.ToLower() == "hevc" ? ".mp4" : extension;
        string outputFileName = $"{fileName}_{format}{outputExtension}";
        
        string outputDir = outputDirectory ?? _defaultOutputDirectory;
        
        return Path.Combine(outputDir, outputFileName);
    }

    // Added missing method
    private async Task<bool> ConvertH264ToHEVCAsync(
        string inputPath, 
        string outputPath, 
        Action<string> progressCallback = null,
        string preset = "medium",
        int crf = 23)
    {
        var arguments = $"-i \"{inputPath}\" " +
                       $"-c:v libx265 " +
                       $"-preset {preset} " +
                       $"-crf {crf} " +
                       $"-c:a copy " +
                       $"-tag:v hvc1 " +
                       $"\"{outputPath}\" " +
                       $"-y";

        return await RunFFmpegCommandAsync(arguments, progressCallback);
    }

    // Added missing method
    private async Task<bool> RunFFmpegCommandAsync(string arguments, Action<string> progressCallback)
    {
        try
        {
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = _ffmpegPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        progressCallback?.Invoke(e.Data);
                };

                process.Start();
                process.BeginErrorReadLine();

                await process.WaitForExitAsync();

                return process.ExitCode == 0;
            }
        }
        catch (Exception ex)
        {
            progressCallback?.Invoke($"Error: {ex.Message}");
            return false;
        }
    }

    // Method to scan and list available files in default directory
    public List<string> GetAvailableInputFiles()
    {
        return GetVideoFilesInDirectory(_defaultInputDirectory);
    }

    public List<string> GetAvailableOutputFiles()
    {
        return GetVideoFilesInDirectory(_defaultOutputDirectory);
    }

    private List<string> GetVideoFilesInDirectory(string directoryPath)
    {
        var supportedExtensions = new[] { ".mp4", ".mov", ".avi", ".mkv", ".m4v", ".ts", ".m2ts", ".webm" };

        if (!Directory.Exists(directoryPath))
            return new List<string>();

        return Directory.GetFiles(directoryPath)
                       .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower()))
                       .ToList();
    }
}

// Extension method for async process waiting
public static class ProcessExtensions
{
    public static Task WaitForExitAsync(this Process process)
    {
        var tcs = new TaskCompletionSource<bool>();
        process.EnableRaisingEvents = true;
        process.Exited += (sender, args) => tcs.TrySetResult(true);
        return tcs.Task;
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        string ffmpegPath = @"C:\ffmpeg\bin\ffmpeg.exe";

        // Initialize converter with default directories
        var converter = new VideoConverter(ffmpegPath);

        Console.WriteLine("=== H.264 to HEVC Video Converter ===");
        Console.WriteLine($"Project Directory: {AppDomain.CurrentDomain.BaseDirectory}");
        Console.WriteLine($"Default Input: {converter.DefaultInputDirectory}");
        Console.WriteLine($"Default Output: {converter.DefaultOutputDirectory}");
        Console.WriteLine();

        // Show available files in default directory
        var availableFiles = converter.GetAvailableInputFiles();
        if (availableFiles.Count > 0)
        {
            Console.WriteLine("Files available in default input directory:");
            foreach (var file in availableFiles)
            {
                Console.WriteLine($"  • {Path.GetFileName(file)}");
            }
            Console.WriteLine();
        }

        Console.WriteLine("Options:");
        Console.WriteLine("1. Convert file from default directory");
        Console.WriteLine("2. Convert file from custom path");
        Console.WriteLine("3. Convert multiple files");
        Console.WriteLine("4. Open default input directory");
        Console.WriteLine("5. Open default output directory");
        Console.Write("Choose option (1-5): ");

        var choice = Console.ReadLine();

        switch (choice)
        {
            case "1":
                await ConvertFromDefaultDirectory(converter);
                break;
            case "2":
                await ConvertFromCustomPath(converter);
                break;
            case "3":
                await ConvertMultipleFiles(converter);
                break;
            case "4":
                OpenDirectory(converter.DefaultInputDirectory);
                break;
            case "5":
                OpenDirectory(converter.DefaultOutputDirectory);
                break;
            default:
                Console.WriteLine("Invalid option");
                break;
        }
    }

    private static async Task ConvertFromDefaultDirectory(VideoConverter converter)
    {
        var files = converter.GetAvailableInputFiles();
        if (files.Count == 0)
        {
            Console.WriteLine("No files found in default input directory.");
            return;
        }

        Console.WriteLine("\nAvailable files:");
        for (int i = 0; i < files.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {Path.GetFileName(files[i])}");
        }

        Console.Write($"\nSelect file (1-{files.Count}): ");
        if (int.TryParse(Console.ReadLine(), out int index) && index >= 1 && index <= files.Count)
        {
            string selectedFile = files[index - 1];
            await converter.ConvertWithDefaultsAsync(
                selectedFile,
                progress =>
                {
                    if (progress.Contains("time="))
                        Console.WriteLine($"Progress: {progress}");
                }
            );
            Console.WriteLine($"Converted file saved to: {converter.DefaultOutputDirectory}");
        }
    }

    private static async Task ConvertFromCustomPath(VideoConverter converter)
    {
        string filePath = FileInputHelper.SelectSingleFile(converter.DefaultInputDirectory);
        if (filePath != null)
        {
            // Ask if user wants to use default output directory
            Console.Write($"Use default output directory? ({converter.DefaultOutputDirectory}) [Y/n]: ");
            string useDefaultOutput = Console.ReadLine().ToLower();

            string outputDir = useDefaultOutput != "n" ? null : GetCustomOutputDirectory();

            await converter.ConvertSingleFileAsync(
                filePath,
                outputDir,
                progress =>
                {
                    if (progress.Contains("time="))
                        Console.WriteLine($"Progress: {progress}");
                }
            );
        }
    }

    private static string GetCustomOutputDirectory()
    {
        Console.Write("Enter custom output directory: ");
        string customDir = Console.ReadLine();
        return string.IsNullOrEmpty(customDir) ? null : customDir;
    }

    private static async Task ConvertMultipleFiles(VideoConverter converter)
    {
        Console.WriteLine("1. Convert all files in default input directory");
        Console.WriteLine("2. Select multiple files manually");
        Console.Write("Choose option (1-2): ");

        var choice = Console.ReadLine();

        if (choice == "1")
        {
            var files = converter.GetAvailableInputFiles();
            if (files.Count > 0)
            {
                var results = await converter.ConvertMultipleFilesAsync(
                    files,
                    converter.DefaultOutputDirectory,
                    (file, progress) =>
                    {
                        if (progress.Contains("time="))
                            Console.WriteLine($"{Path.GetFileName(file)}: {progress}");
                    }
                );

                PrintConversionResults(results);
            }
        }
        else
        {
            // Manual multiple file selection
            var files = FileInputHelper.SelectMultipleFiles();
            if (files.Count > 0)
            {
                var results = await converter.ConvertMultipleFilesAsync(
                    files,
                    converter.DefaultOutputDirectory,
                    (file, progress) =>
                    {
                        if (progress.Contains("time="))
                            Console.WriteLine($"{Path.GetFileName(file)}: {progress}");
                    }
                );

                PrintConversionResults(results);
            }
        }
    }

    private static void PrintConversionResults(List<FileConversionResult> results)
    {
        Console.WriteLine("\n=== Conversion Results ===");
        foreach (var result in results)
        {
            string status = result.Success ? "✓ SUCCESS" : $"✗ FAILED: {result.Error}";
            Console.WriteLine($"{Path.GetFileName(result.InputPath)} -> {status}");

            if (result.Success)
            {
                var inputInfo = new FileInfo(result.InputPath);
                var outputInfo = new FileInfo(result.OutputPath);
                double reduction = 100 - (outputInfo.Length * 100.0 / inputInfo.Length);
                Console.WriteLine($"   Size: {inputInfo.Length / 1024 / 1024}MB → {outputInfo.Length / 1024 / 1024}MB (-{reduction:0.0}%)");
            }
        }
    }

    private static void OpenDirectory(string directoryPath)
    {
        try
        {
            Process.Start("explorer.exe", directoryPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Could not open directory: {ex.Message}");
        }
    }
}