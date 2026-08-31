using AIchat.Controllers;
using AIchat.Data;
using AIchat.Models;
using AIchat.ViewModels;
using System.Collections.Generic;
using System.Data.Entity;
using System.Reflection;
using System.Threading;

namespace AIchat.ViewModels
{
    public class AnalyticsDashboardViewModel
    {
        // Ticket counts
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int PendingTickets { get; set; }
        public int ClosedTickets { get; set; }

        // Average resolution time in hours
        public double AverageResolutionTime { get; set; }

        // Customer satisfaction average (1-5)
        public double AverageCustomerSatisfaction { get; set; }

        // Tickets per day for chart
        public Dictionary<string, int> TicketsPerDay { get; set; }

        // Agent performance
        public List<AgentPerformanceViewModel> AgentPerformance { get; set; }
    }

    public class AgentPerformanceViewModel
    {
        public int AgentId { get; set; }
        public string AgentName { get; set; }
        public int TicketsResolved { get; set; }
        public double AverageResolutionTime { get; set; }
        public double AverageSatisfaction { get; set; }
    }
}
