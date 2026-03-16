using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using AlphaPTS.UI.Forms;
using AlphaPTS.Data;
using AlphaPTS.Core.Infrastructure;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.UI
{
    static class Program
    {
        private static Mutex _mutex;
        private const string MutexName = "AlphaPTS_SingleInstance_Mutex";
        
        [STAThread]
        static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);
            
            if (!createdNew)
            {
                MessageBox.Show("AlphaPTS zaten çalışıyor!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            
            // ✅ 24/7 stability: Proactive memory management
            StartMemoryManagementTask();
            
            // ✅ DI Container kurulumu
            ConfigureServices();
            
            try
            {
                var logger = ServiceContainer.Instance.TryResolve<ILogger>();
                logger?.Info("[STARTUP] AlphaPTS starting...");
                
                // Program açılsın (giriş zorunlu değil)
                // Menüler için giriş kontrol edilecek
                Application.Run(new MainFormV2());
                
                logger?.Info("[SHUTDOWN] AlphaPTS closed normally");
            }
            catch (Exception ex)
            {
                LogError(ex);
                MessageBox.Show($"Kritik hata oluştu:\n\n{ex.Message}\n\nUygulama yeniden başlatılıyor...", 
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _mutex?.ReleaseMutex();
                _mutex?.Dispose();
            }
        }
        
        private static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            LogError(e.Exception);
        }
        
        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            LogError(ex);
            
            if (e.IsTerminating)
            {
                MessageBox.Show($"Kritik hata:\n\n{ex?.Message}\n\nUygulama kapanıyor.", 
                    "Kritik Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private static void LogError(Exception ex)
        {
            try
            {
                // Log via DI logger first
                var logger = ServiceContainer.Instance.TryResolve<ILogger>();
                logger?.Fatal($"{ex?.GetType().Name}: {ex?.Message}", ex);
                
                // Also write to file directly as backup
                var logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (!System.IO.Directory.Exists(logPath))
                    System.IO.Directory.CreateDirectory(logPath);
                
                var logFile = System.IO.Path.Combine(logPath, $"Error_{DateTime.Now:yyyyMMdd}.log");
                var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex?.GetType().Name}: {ex?.Message}\n{ex?.StackTrace}\n\n";
                
                System.IO.File.AppendAllText(logFile, logMessage);
            }
            catch
            {
            }
        }
        
        /// <summary>
        /// ✅ 24/7 Stability: Proactive memory cleanup task
        /// Prevents memory bloat from external processes and internal caches
        /// </summary>
        private static void StartMemoryManagementTask()
        {
            var memoryThread = new Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        Thread.Sleep(60000); // Every 60 seconds
                        
                        // ✅ Force garbage collection (Generation 2 = full cleanup)
                        GC.Collect(2);
                        GC.WaitForPendingFinalizers();
                        GC.Collect(0);
                        
                        // ✅ Write memory stats to log
                        long workingSet = Process.GetCurrentProcess().WorkingSet64;
                        long totalMemory = GC.GetTotalMemory(false);
                        
                        var logger = ServiceContainer.Instance.TryResolve<ILogger>();
                        logger?.Debug($"[MEMORY MGMT] Working Set: {workingSet / 1024 / 1024}MB, GC Heap: {totalMemory / 1024 / 1024}MB");
                    }
                    catch (Exception ex)
                    {
                        var logger = ServiceContainer.Instance.TryResolve<ILogger>();
                        logger?.Error($"[MEMORY MGMT ERROR] {ex.Message}");
                    }
                }
            })
            {
                IsBackground = true,
                Name = "MemoryManagementThread"
            };
            
            memoryThread.Start();
        }
        
        /// <summary>
        /// Configure DI container with all services
        /// </summary>
        private static void ConfigureServices()
        {
            var container = ServiceContainer.Instance;
            
            // Core services (Logger, EventBus)
            container.ConfigureCoreServices();
            
            var logger = container.TryResolve<ILogger>();
            logger?.Info("[DI] Services configured successfully");
        }
    }
}
