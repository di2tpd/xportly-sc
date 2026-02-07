using System;
using System.IO;
using System.Threading.Tasks;

namespace QueryGetter.Services
{
    public class LoggingService
    {
        private static LoggingService _instance;
        private readonly string _logDirectory;
        private readonly object _lockObject = new object();

        private LoggingService()
        {
            // Create log directory in application folder
            _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }
        }

        public static LoggingService Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new LoggingService();
                }
                return _instance;
            }
        }

        private string GetLogFileName()
        {
            var date = DateTime.Now;
            var fileName = $"log_file_{date:ddMMyyyy}.txt";
            return Path.Combine(_logDirectory, fileName);
        }

        public void LogInfo(string message)
        {
            Log("INFO", message);
        }

        public void LogWarning(string message)
        {
            Log("WARNING", message);
        }

        public void LogError(string message, Exception exception = null)
        {
            var errorMessage = message;
            if (exception != null)
            {
                errorMessage += $"\nException: {exception.GetType().Name}\nMessage: {exception.Message}\nStack Trace: {exception.StackTrace}";
                if (exception.InnerException != null)
                {
                    errorMessage += $"\nInner Exception: {exception.InnerException.Message}";
                }
            }
            Log("ERROR", errorMessage);
        }

        public void LogActivity(string activity, string details = null)
        {
            var message = $"Activity: {activity}";
            if (!string.IsNullOrEmpty(details))
            {
                message += $" | Details: {details}";
            }
            Log("ACTIVITY", message);
        }

        private void Log(string level, string message)
        {
            Task.Run(() =>
            {
                lock (_lockObject)
                {
                    try
                    {
                        var logFile = GetLogFileName();
                        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                        var logEntry = $"[{timestamp}] [{level}] {message}";
                        
                        File.AppendAllText(logFile, logEntry + Environment.NewLine);
                    }
                    catch
                    {
                        // Silently fail if logging fails to prevent application crash
                    }
                }
            });
        }
    }
}

