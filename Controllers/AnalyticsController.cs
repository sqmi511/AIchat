using AIchat.Data;
using AIchat.Models;
using AIchat.ViewModels;
using System;
using System.Data.Entity;
using System.Linq;
using System.Reflection;
using System.Web.Mvc;
using System.Web.UI.WebControls;

namespace AIchat.Controllers
{
    public class AnalyticsController : Controller
    {
        private AppDbContext db = new AppDbContext();

        // ============================================================
        // DASHBOARD
        // ============================================================

        [HttpGet]
        public ActionResult Dashboard()
        {
            if (Session["UserRole"] == null ||
                Session["UserRole"].ToString() != "Manager")
                return RedirectToAction("Login", "User");

            var model = new AnalyticsDashboardViewModel();

            // LINQ: ticket counts
            model.TotalTickets = db.Tickets.Count();
            model.OpenTickets = db.Tickets.Count(t => t.Status == "Open");
            model.PendingTickets = db.Tickets.Count(t => t.Status == "Pending");
            model.ClosedTickets = db.Tickets.Count(t => t.Status == "Closed");

            // LINQ: average resolution time in hours
            model.AverageResolutionTime = db.Analytics
                .Any() ? db.Analytics
                .AsEnumerable()
                .Average(a => a.ResolutionTime.TotalHours) : 0;

            // LINQ: average customer satisfaction
            model.AverageCustomerSatisfaction = db.Analytics
                .Any() ? db.Analytics
                .Average(a => a.CustomerSatisfaction) : 0;

            // LINQ: tickets per day (last 7 days)
            var last7Days = DateTime.Now.AddDays(-7);
            model.TicketsPerDay = db.Tickets
                .Where(t => t.CreatedAt >= last7Days)
                .AsEnumerable()
                .GroupBy(t => t.CreatedAt.Date.ToString("MM/dd"))
                .ToDictionary(g => g.Key, g => g.Count());

            // LINQ: agent performance
            model.AgentPerformance = db.Agents
                .Include(a => a.AssignedTickets)
                .ToList()
                .Select(a => new AgentPerformanceViewModel
                {
                    AgentId = a.Id,
                    AgentName = a.Name,
                    TicketsResolved = a.AssignedTickets
                                       .Count(t => t.Status == "Closed"),
                    AverageResolutionTime = db.Analytics
                        .Where(an => db.Tickets
                            .Where(t => t.AgentId == a.Id)
                            .Select(t => t.Id)
                            .Contains(an.TicketId))
                        .AsEnumerable()
                        .Any() ? db.Analytics
                        .Where(an => db.Tickets
                            .Where(t => t.AgentId == a.Id)
                            .Select(t => t.Id)
                            .Contains(an.TicketId))
                        .AsEnumerable()
                        .Average(an => an.ResolutionTime.TotalHours) : 0,
                    AverageSatisfaction = db.Analytics
                        .Where(an => db.Tickets
                            .Where(t => t.AgentId == a.Id)
                            .Select(t => t.Id)
                            .Contains(an.TicketId))
                        .Any() ? db.Analytics
                        .Where(an => db.Tickets
                            .Where(t => t.AgentId == a.Id)
                            .Select(t => t.Id)
                            .Contains(an.TicketId))
                        .Average(an => an.CustomerSatisfaction) : 0
                }).ToList();

            return View(model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }

    } // END AnalyticsController
}
