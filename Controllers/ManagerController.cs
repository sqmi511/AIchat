using System;
using System.Linq;
using System.Web.Mvc;
using System.Security.Cryptography;
using System.Text;
using AIchat.Models;
using AIchat.Data;
using AIchat.ViewModels;

namespace AIchat.Controllers
{
    public class ManagerController : Controller
    {
        private AppDbContext db = new AppDbContext();

        private bool IsManager()
        {
            return Session["UserRole"] != null &&
                   Session["UserRole"].ToString() == "Manager";
        }

        [HttpGet]
        public ActionResult Agents()
        {
            if (!IsManager())
                return RedirectToAction("Login", "User");

            var agents = db.Agents.ToList();
            var agentUsers = db.Users
                               .Where(u => u.Role == "Agent")
                               .ToList();

            ViewBag.AgentUsers = agentUsers;
            return View(agents);
        }

        [HttpGet]
        public ActionResult AddAgent()
        {
            if (!IsManager())
                return RedirectToAction("Login", "User");

            return View(new AddAgentViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAgent(AddAgentViewModel model, string[] SelectedDays)
        {
            if (!IsManager())
                return RedirectToAction("Login", "User");

            if (!ModelState.IsValid)
                return View(model);

            bool emailExists = db.Users.Any(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("", "Email already exists.");
                return View(model);
            }

            // Create User
            var user = new User
            {
                Name = model.Name,
                Email = model.Email,
                PasswordHash = HashPassword(model.Password),
                Role = "Agent",
                CreatedAt = DateTime.Now
            };
            db.Users.Add(user);
            db.SaveChanges();

            // Create Agent
            var agent = new Agent
            {
                Name = model.Name,
                Email = model.Email,
                Specialty = model.Specialty ?? "General Support",
                Gender = model.Gender,
                Age = model.Age
            };
            db.Agents.Add(agent);
            db.SaveChanges();

            // Save Schedule
            string workingDays = SelectedDays != null
                ? string.Join(",", SelectedDays)
                : "";

            var schedule = new AgentSchedule
            {
                AgentId = agent.Id,
                WorkingDays = workingDays,
                StartHour = model.StartHour,
                EndHour = model.EndHour
            };
            db.AgentSchedules.Add(schedule);
            db.SaveChanges();

            TempData["Success"] = $"Agent {model.Name} created successfully!";
            return RedirectToAction("Agents");
        }

        [HttpPost]
        public ActionResult DeleteAgent(int userId)
        {
            if (!IsManager())
                return RedirectToAction("Login", "User");

            try
            {
                var user = db.Users.Find(userId);
                if (user == null)
                {
                    TempData["Error"] = "User not found!";
                    return RedirectToAction("Agents");
                }

                var agent = db.Agents.FirstOrDefault(a => a.Email == user.Email);

                if (agent != null)
                {
                    var hasTickets = db.Tickets.Any(t => t.AgentId == agent.Id);
                    if (hasTickets)
                    {
                        var tickets = db.Tickets
                                        .Where(t => t.AgentId == agent.Id)
                                        .ToList();
                        foreach (var ticket in tickets)
                        {
                            ticket.AgentId = null;
                            ticket.Status = "Open";
                        }
                    }
                    db.Agents.Remove(agent);
                }

                db.Users.Remove(user);
                db.SaveChanges();

                TempData["Success"] = "Agent deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting agent: {ex.Message}";
            }

            return RedirectToAction("Agents");
        }

        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}