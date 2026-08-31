using AIchat.Data;
using AIchat.Models;
using AIchat.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MimeKit;
using MailKit.Net.Smtp;

namespace AIchat.Controllers
{
    public class TicketController : Controller
    {
        private AppDbContext db = new AppDbContext();

        // ============================================================
        // INDEX
        // ============================================================
        [HttpGet]
        public ActionResult Index(string status = null)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "User");

            string role = Session["UserRole"].ToString();

            var tickets = db.Tickets
                            .Include(t => t.Customer)
                            .Include(t => t.AssignedAgent)
                            .AsQueryable();

            if (role == "Agent")
            {
                string userEmail = Session["UserEmail"].ToString();
                var agent = db.Agents.FirstOrDefault(a => a.Email == userEmail);

                if (agent != null)
                    tickets = tickets.Where(t => t.AgentId == agent.Id);
                else
                {
                    TempData["Error"] = "Agent profile not found!";
                    return View(new List<Ticket>());
                }
            }

            if (!string.IsNullOrEmpty(status))
                tickets = tickets.Where(t => t.Status == status);

            var result = tickets.OrderByDescending(t => t.CreatedAt).ToList();
            ViewBag.CurrentStatus = status;
            return View(result);
        }

        // ============================================================
        // DETAILS
        // ============================================================
        [HttpGet]
        public ActionResult Details(int id)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "User");

            var ticket = db.Tickets
                           .Include(t => t.Customer)
                           .Include(t => t.AssignedAgent)
                           .Include(t => t.Messages)
                           .Include(t => t.AIHistories)
                           .Include(t => t.Attachments)
                           .FirstOrDefault(t => t.Id == id);

            if (ticket == null) return HttpNotFound();

            if (ticket.Messages == null) ticket.Messages = new List<Message>();
            if (ticket.AIHistories == null) ticket.AIHistories = new List<AIHistory>();
            if (ticket.Attachments == null) ticket.Attachments = new List<Attachment>();

            ViewBag.Agents = db.Agents.ToList();
            return View(ticket);
        }

        // ============================================================
        // ASSIGN TICKET — Manager only
        // ============================================================
        [HttpPost]
        public ActionResult AssignTicket(int ticketId, int agentId)
        {
            if (Session["UserRole"] == null ||
                Session["UserRole"].ToString() != "Manager")
                return RedirectToAction("Index");

            var ticket = db.Tickets
                           .Include(t => t.Customer)
                           .FirstOrDefault(t => t.Id == ticketId);
            if (ticket == null) return HttpNotFound();

            var agent = db.Agents.Find(agentId);
            if (agent == null)
            {
                TempData["Error"] = "Agent not found!";
                return RedirectToAction("Details", new { id = ticketId });
            }

            ticket.AgentId = agent.Id;
            ticket.Status = "Pending";
            db.SaveChanges();

            // Email customer — ticket is now pending
            if (ticket.Customer != null)
            {
                SendTicketEmail(
                    ticket.Customer.Email,
                    ticket.Customer.Name,
                    "Your Ticket is Being Processed",
                    ticket,
                    $"Your ticket has been assigned to agent <strong>{agent.Name}</strong> and is now being processed.",
                    "#17a2b8"
                );
            }

            TempData["Success"] = $"Ticket assigned to {agent.Name}!";
            return RedirectToAction("Details", new { id = ticketId });
        }

        // ============================================================
        // CHANGE STATUS — Agent only
        // ============================================================
        [HttpPost]
        public ActionResult ChangeStatus(int ticketId, string newStatus)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "User");

            try
            {
                var ticket = db.Tickets
                               .Include(t => t.Customer)
                               .FirstOrDefault(t => t.Id == ticketId);
                if (ticket == null) return HttpNotFound();

                ticket.Status = newStatus;
                db.SaveChanges();

                if (newStatus == "Closed")
                {
                    bool analyticsExists = db.Analytics.Any(a => a.TicketId == ticketId);
                    if (!analyticsExists)
                    {
                        TimeSpan resolutionTime = DateTime.Now - ticket.CreatedAt;
                        db.Database.ExecuteSqlCommand(
                            "INSERT INTO Analytics (Id, TicketId, ResolutionTime, CustomerSatisfaction, Actions, CreatedAt) VALUES (@p0, @p1, @p2, @p3, @p4, @p5)",
                            ticket.Id, ticket.Id, resolutionTime, 0, "Ticket Closed", DateTime.Now
                        );
                    }

                    // Email customer — ticket is closed
                    if (ticket.Customer != null)
                    {
                        SendTicketEmail(
                            ticket.Customer.Email,
                            ticket.Customer.Name,
                            "Your Ticket Has Been Resolved",
                            ticket,
                            "Your ticket has been <strong>closed</strong> by our support team. If you are satisfied, please rate your experience on your tickets page.",
                            "#28a745"
                        );
                    }
                }

                TempData["Success"] = $"Status changed to {newStatus}!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.InnerException?.Message ?? ex.Message}";
            }

            return RedirectToAction("Details", new { id = ticketId });
        }

        // ============================================================
        // RATE TICKET — Customer only
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RateTicket(int ticketId, int rating)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "User");

            try
            {
                if (rating < 1 || rating > 5)
                {
                    TempData["Error"] = "Invalid rating.";
                    return RedirectToAction("ViewTicketAndChatHistory", "User");
                }

                var analytics = db.Analytics.FirstOrDefault(a => a.TicketId == ticketId);
                if (analytics == null)
                {
                    TempData["Error"] = "Ticket analytics not found.";
                    return RedirectToAction("ViewTicketAndChatHistory", "User");
                }

                if (analytics.CustomerSatisfaction > 0)
                {
                    TempData["Error"] = "You have already rated this ticket.";
                    return RedirectToAction("ViewTicketAndChatHistory", "User");
                }

                analytics.CustomerSatisfaction = rating;
                db.SaveChanges();

                TempData["Success"] = "Thank you for your rating!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("ViewTicketAndChatHistory", "User");
        }

        // ============================================================
        // REPLY TICKET — Agent only
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ReplyTicket(ReplyTicketViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "User");

            if (!ModelState.IsValid)
                return RedirectToAction("Details", new { id = model.TicketId });

            var ticket = db.Tickets
                           .Include(t => t.Customer)
                           .FirstOrDefault(t => t.Id == model.TicketId);
            if (ticket == null) return HttpNotFound();

            var message = new Message
            {
                TicketId = model.TicketId,
                Content = model.Content,
                Author = "Agent",
                CreatedAt = DateTime.Now
            };
            db.Messages.Add(message);

            if (model.AttachedFile != null && model.AttachedFile.ContentLength > 0)
            {
                string fileName = System.IO.Path.GetFileName(model.AttachedFile.FileName);
                string filePath = System.IO.Path.Combine(Server.MapPath("~/Uploads/"), fileName);
                model.AttachedFile.SaveAs(filePath);

                db.Attachments.Add(new Attachment
                {
                    TicketId = model.TicketId,
                    FileName = fileName,
                    FilePath = filePath,
                    UploadedAt = DateTime.Now,
                    UploadedBy = "Agent"
                });
            }

            db.SaveChanges();

            TempData["Success"] = "Reply sent successfully!";
            return RedirectToAction("Details", new { id = model.TicketId });
        }

        // ============================================================
        // EMAIL HELPER
        // ============================================================
        private void SendTicketEmail(string toEmail, string toName,
                                      string subject, Ticket ticket,
                                      string bodyMessage, string statusColor)
        {
            try
            {
                string fromEmail = System.Web.Configuration
                    .WebConfigurationManager.AppSettings["Gmail:Email"];
                string fromPassword = System.Web.Configuration
                    .WebConfigurationManager.AppSettings["Gmail:Password"];

                var email = new MimeMessage();
                email.From.Add(new MailboxAddress("AIchat Support", fromEmail));
                email.To.Add(new MailboxAddress(toName, toEmail));
                email.Subject = subject;

                email.Body = new TextPart("html")
                {
                    Text = $@"
                        <div style='font-family:Arial,sans-serif;max-width:550px;margin:auto;border:1px solid #ddd;border-radius:8px;overflow:hidden'>
                            <div style='background:{statusColor};padding:20px'>
                                <h2 style='color:white;margin:0'>AIchat Support</h2>
                            </div>
                            <div style='padding:24px'>
                                <p>Hello <strong>{toName}</strong>,</p>
                                <p>{bodyMessage}</p>
                                <div style='background:#f8f9fa;border-left:4px solid {statusColor};padding:16px;border-radius:4px;margin:16px 0'>
                                    <p style='margin:0'><strong>Ticket #:</strong> {ticket.Id}</p>
                                    <p style='margin:4px 0'><strong>Title:</strong> {ticket.Title}</p>
                                    <p style='margin:4px 0'><strong>Category:</strong> {ticket.Category}</p>
                                    <p style='margin:0'><strong>Status:</strong> {ticket.Status}</p>
                                </div>
                                <p style='color:#888;font-size:13px'>
                                    You can login to AIchat to view your ticket details.
                                </p>
                            </div>
                            <div style='background:#f0f0f0;padding:12px;text-align:center'>
                                <small style='color:#aaa'>AIchat Customer Support Platform</small>
                            </div>
                        </div>"
                };

                using (var smtp = new SmtpClient())
                {
                    smtp.Connect("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                    smtp.Authenticate(fromEmail, fromPassword);
                    smtp.Send(email);
                    smtp.Disconnect(true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Email error: " + ex.Message);
            }
        }

        // ============================================================
        // DISPOSE
        // ============================================================
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }

    } // END TicketController
}