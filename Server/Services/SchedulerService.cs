using System;
using System.Threading;
using System.Threading.Tasks;

namespace Server.Services
{
    public static class SchedulerService
    {
        private static Timer _timer;
        private static bool _isRunning = false;

        public static void Start()
        {
            // Initial delay of 10 seconds, then tick every 60 seconds (60,000 ms)
            _timer = new Timer(ExecuteMaintenance, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(60));
        }

        private static async void ExecuteMaintenance(object state)
        {
            if (_isRunning) return; // Prevent overlapping runs
            _isRunning = true;

            try
            {
                await LibraryWorkflowService.RunMaintenanceAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Scheduler execution error: " + ex.Message);
            }
            finally
            {
                _isRunning = false;
            }
        }

        public static void Stop()
        {
            _timer?.Change(Timeout.Infinite, 0);
            _timer?.Dispose();
        }
    }
}
