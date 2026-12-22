using System.Text;

namespace Cathedral.Game;

/// <summary>
/// Logger for LLM communications (requests and responses).
/// Creates a detailed log file for debugging and analysis.
/// </summary>
public static class LLMLogger
{
    private static readonly object _lockObject = new object();
    private static string? _logFilePath = null;
    private static bool Active => _logFilePath != null;

    private static readonly string _heavyRule = new('=', 80);
    private static readonly string _lightRule = new('-', 80);
    
    /// <summary>
    /// Initializes the logger with a timestamped log file.
    /// </summary>
    public static void Initialize()
    {
        try
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            var logsDir = Path.Combine(Environment.CurrentDirectory, "logs");
            
            // Create logs directory if it doesn't exist
            if (!Directory.Exists(logsDir))
            {
                Directory.CreateDirectory(logsDir);
            }
            
            _logFilePath = Path.Combine(logsDir, $"llm_communication_{timestamp}.log");
            
            // Write header
            lock (_lockObject)
            {
                File.WriteAllText(_logFilePath, $"=== LLM Communication Log ===\n");
                File.AppendAllText(_logFilePath, $"Session started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                File.AppendAllText(_logFilePath, $"OS: {Environment.OSVersion}\n");
                File.AppendAllText(_logFilePath, $"Platform: {Environment.Is64BitOperatingSystem} bit\n");
                File.AppendAllText(_logFilePath, _heavyRule + "\n\n");
            }
            
            Console.WriteLine($"LLMLogger: Logging to {_logFilePath}");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"LLMLogger: Failed to initialize: {ex.Message}");
            _logFilePath = null;
        }
    }
    
    private static void Append(StringBuilder entry)
    {
        try
        {
            lock (_lockObject) File.AppendAllText(_logFilePath!, entry.ToString());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"LLMLogger: Failed to log: {ex.Message}");
        }
    }

    /// <summary>
    /// Logs server initialization start.
    /// </summary>
    public static void LogServerInitStart(string modelAlias, string serverPath, string modelPath)
    {
        if (!Active) return;

        var sb = new StringBuilder();
        sb.AppendLine($"\n[{DateTime.Now:HH:mm:ss.fff}] SERVER INITIALIZATION START");
        sb.AppendLine(_lightRule);
        sb.AppendLine($"Model Alias: {modelAlias}");
        sb.AppendLine($"Server Path: {serverPath}");
        sb.AppendLine($"Model Path: {modelPath}");
        sb.AppendLine($"Server Exists: {File.Exists(serverPath)}");
        sb.AppendLine($"Model Exists: {File.Exists(modelPath)}");
        sb.AppendLine(_heavyRule + "\n");
        Append(sb);
    }
    
    /// <summary>
    /// Logs server initialization result.
    /// </summary>
    public static void LogServerInitResult(bool success, string message, double durationSeconds)
    {
        if (!Active) return;

        var sb = new StringBuilder();
        var status = success ? "✓ SUCCESS" : "✗ FAILED";
        sb.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] SERVER INITIALIZATION - {status}");
        sb.AppendLine(_lightRule);
        sb.AppendLine($"Duration: {durationSeconds:F1}s");
        sb.AppendLine($"Message: {message}");
        sb.AppendLine($"Server Ready: {success}");
        sb.AppendLine(_heavyRule + "\n");
        Append(sb);
    }
    
    /// <summary>
    /// Logs slot/instance creation.
    /// </summary>
    public static void LogInstanceCreated(int slotId, string role, bool success, string? errorMessage = null, string? systemPrompt = null)
    {
        if (!Active) return;

        var sb = new StringBuilder();
        var status = success ? "✓" : "✗";
        sb.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] {status} Instance Created: Slot {slotId} ({role})");
        if (!success && errorMessage != null)
        {
            sb.AppendLine($"  Error: {errorMessage}");
        }
        if (success && !string.IsNullOrEmpty(systemPrompt))
        {
            sb.AppendLine(_lightRule);
            sb.AppendLine($"SYSTEM PROMPT:");
            sb.AppendLine(WrapText(systemPrompt, 76));
            sb.AppendLine(_heavyRule);
        }
        sb.AppendLine();
        Append(sb);
    }
    
    /// <summary>
    /// Logs slot busy/empty response issues.
    /// </summary>
    public static void LogSlotIssue(int slotId, string issueType, string details)
    {
        if (!Active) return;

        var sb = new StringBuilder();
        sb.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] ⚠ SLOT ISSUE - Slot {slotId}");
        sb.AppendLine(_lightRule);
        sb.AppendLine($"Issue Type: {issueType}");
        sb.AppendLine($"Details: {details}");
        sb.AppendLine(_heavyRule + "\n");
        Append(sb);
    }
    
    /// <summary>
    /// Wraps text to a specific width for better readability.
    /// </summary>
    private static string WrapText(string text, int maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return "";
        
        var lines = text.Split('\n');
        var sb = new StringBuilder();
        
        foreach (var line in lines)
        {
            if (line.Length <= maxWidth)
            {
                sb.AppendLine("  " + line);
            }
            else
            {
                // Word wrap
                var words = line.Split(' ');
                var currentLine = "  ";
                
                foreach (var word in words)
                {
                    if (currentLine.Length + word.Length + 1 > maxWidth)
                    {
                        sb.AppendLine(currentLine);
                        currentLine = "  " + word;
                    }
                    else
                    {
                        if (currentLine.Length > 2)
                            currentLine += " ";
                        currentLine += word;
                    }
                }
                
                if (currentLine.Length > 2)
                    sb.AppendLine(currentLine);
            }
        }
        
        return sb.ToString().TrimEnd();
    }
}
