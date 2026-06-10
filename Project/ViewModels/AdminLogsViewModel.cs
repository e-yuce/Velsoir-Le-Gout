using Project.Models;

namespace Project.ViewModels
{
    public class AdminLogsViewModel
    {
        public string? SearchTerm { get; set; }

        public string EventType { get; set; } = "All";

        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int TotalLogs { get; set; }

        public List<string> EventTypes { get; set; } = new List<string>();

        public List<SystemLog> Logs { get; set; } = new List<SystemLog>();
    }
}