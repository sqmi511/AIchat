using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Data.Entity;
using MimeKit;
using MailKit.Net.Smtp;
using AIchat.Models;
using AIchat.Data;
using AIchat.ViewModels;

namespace AIchat.Controllers
{
    public class UserController : Controller
    {
        private AppDbContext db = new AppDbContext();

        // ============================================================
        // REGISTER
        // ============================================================
        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string captchaResponse = Request.Form["g-recaptcha-response"];
            if (!VerifyRecaptcha(captchaResponse))
            {
                ModelState.AddModelError("", "Please complete the CAPTCHA.");
                return View(model);
            }

            bool emailExists = db.Users.Any(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("", "Email is already registered.");
                return View(model);
            }

            string code = new Random().Next(100000, 999999).ToString();

            var user = new User
            {
                Name = model.Name,
                Email = model.Email,
                PasswordHash = HashPassword(model.Password),
                Role = "Customer",
                CreatedAt = DateTime.Now,
                IsVerified = false,
                VerificationCode = code
            };

            db.Users.Add(user);
            db.SaveChanges();

            SendVerificationEmail(model.Email, model.Name, code);

            TempData["Info"] = "A verification code was sent to your email.";
            return RedirectToAction("VerifyEmail", new { email = model.Email });
        }

        // ============================================================
        // VERIFY EMAIL
        // ============================================================
        [HttpGet]
        public ActionResult VerifyEmail(string email)
        {
            ViewBag.Email = email;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult VerifyEmail(string email, string code)
        {
            var user = db.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
            {
                TempData["Error"] = "User not found.";
                ViewBag.Email = email;
                return View();
            }

            if (user.VerificationCode != code)
            {
                TempData["Error"] = "Invalid code. Please try again.";
                ViewBag.Email = email;
                return View();
            }

            user.IsVerified = true;
            user.VerificationCode = null;
            db.SaveChanges();

            TempData["Success"] = "Email verified! You can now login.";
            return RedirectToAction("Login");
        }

        // ============================================================
        // RESEND CODE
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResendCode(string email)
        {
            var user = db.Users.FirstOrDefault(u => u.Email == email);

            if (user != null && !user.IsVerified)
            {
                string newCode = new Random().Next(100000, 999999).ToString();
                user.VerificationCode = newCode;
                db.SaveChanges();
                SendVerificationEmail(email, user.Name, newCode);
            }

            TempData["Info"] = "A new code was sent.";
            return RedirectToAction("VerifyEmail", new { email });
        }

        // ============================================================
        // LOGIN
        // ============================================================
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string hashed = HashPassword(model.Password);

            var user = db.Users
                         .FirstOrDefault(u => u.Email == model.Email
                                           && u.PasswordHash == hashed);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            if (!user.IsVerified)
            {
                ModelState.AddModelError("", "Please verify your email before logging in.");
                return View(model);
            }

            Session["UserId"] = user.Id;
            Session["UserName"] = user.Name;
            Session["UserRole"] = user.Role;
            Session["UserEmail"] = user.Email;

            if (user.Role == "Manager")
                return RedirectToAction("Dashboard", "Analytics");
            else if (user.Role == "Agent")
                return RedirectToAction("Index", "Ticket");
            else
                return RedirectToAction("ViewTicketAndChatHistory", "User");
        }

        // ============================================================
        // CREATE TICKET
        // ============================================================
        [HttpGet]
        public ActionResult CreateTicket()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateTicket(CreateTicketViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
                return View(model);

            var ticket = new Ticket
            {
                Title = model.Title,
                Description = model.Description,
                Category = model.Category,
                Status = "Open",
                CreatedAt = DateTime.Now,
                CustomerId = (int)Session["UserId"]
            };

            db.Tickets.Add(ticket);
            db.SaveChanges();

            // Email customer — ticket submitted
            SendTicketEmail(
                (string)Session["UserEmail"],
                (string)Session["UserName"],
                "Your Ticket Has Been Submitted",
                ticket,
                "Your support ticket has been <strong>submitted successfully</strong>. Our team will review it shortly.",
                "#1F3864"
            );

            var assignedAgent = AutoAssign(ticket);
            if (assignedAgent != null)
            {
                ticket.AgentId = assignedAgent.Id;
                ticket.Status = "Pending";
                db.SaveChanges();
                TempData["Success"] = $"Ticket #{ticket.Id} submitted and auto-assigned to {assignedAgent.Name}!";
            }
            else
            {
                TempData["Success"] = $"Ticket #{ticket.Id} submitted. No available agent found, manager will assign manually.";
            }

            if (model.AttachedFile != null && model.AttachedFile.ContentLength > 0)
            {
                string fileName = System.IO.Path.GetFileName(model.AttachedFile.FileName);
                string filePath = System.IO.Path.Combine(Server.MapPath("~/Uploads/"), fileName);
                model.AttachedFile.SaveAs(filePath);

                db.Attachments.Add(new Attachment
                {
                    TicketId = ticket.Id,
                    FileName = fileName,
                    FilePath = filePath,
                    UploadedAt = DateTime.Now,
                    UploadedBy = "Customer"
                });
                db.SaveChanges();
            }

            return RedirectToAction("ViewTicketAndChatHistory");
        }

        // ============================================================
        // AUTO-ASSIGN HELPER
        // ============================================================
        private Agent AutoAssign(Ticket ticket)
        {
            int currentHour = DateTime.Now.Hour;
            string currentDay = DateTime.Now.DayOfWeek.ToString().Substring(0, 3);

            var availableAgents = db.Agents
                .Include(a => a.Schedule)
                .Where(a => a.Specialty == ticket.Category
                         && a.Schedule != null
                         && a.Schedule.StartHour <= currentHour
                         && a.Schedule.EndHour > currentHour)
                .ToList()
                .Where(a => a.Schedule.WorkingDays.Split(',').Contains(currentDay))
                .ToList();

            if (!availableAgents.Any()) return null;

            return availableAgents
                .OrderBy(a => db.Tickets.Count(t => t.AgentId == a.Id && t.Status != "Closed"))
                .FirstOrDefault();
        }

        // ============================================================
        // CHAT WITH AI
        // ============================================================
        [HttpPost]
        public async Task<ActionResult> ChatWithAI(int ticketId, string message)
        {
            if (Session["UserId"] == null)
                return Json(new { error = "Not authenticated" });

            var ticket = db.Tickets.Include(t => t.Messages)
                           .FirstOrDefault(t => t.Id == ticketId);

            if (ticket == null)
                return Json(new { error = "Ticket not found" });

            var previousAI = db.AIHistories
                               .Where(a => a.TicketId == ticketId)
                               .OrderByDescending(a => a.CreatedAt)
                               .Take(5).ToList();

            string aiResponse = await SendToOpenAI(ticket, message, previousAI);

            db.AIHistories.Add(new AIHistory
            {
                TicketId = ticketId,
                AIRequest = message,
                AIResponse = aiResponse,
                CreatedAt = DateTime.Now
            });
            db.SaveChanges();

            return Json(new { response = aiResponse });
        }

        // ============================================================
        // VIEW TICKET AND CHAT HISTORY
        // ============================================================
        [HttpGet]
        public ActionResult ViewTicketAndChatHistory()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login");

            int customerId = (int)Session["UserId"];

            var tickets = db.Tickets
                .Where(t => t.CustomerId == customerId)
                .Include(t => t.Messages)
                .Include(t => t.AIHistories)
                .Include(t => t.Analytics)
                .OrderByDescending(t => t.CreatedAt)
                .ToList();

            ViewBag.OpenCount = db.Tickets.Count(t => t.CustomerId == customerId && t.Status == "Open");
            ViewBag.ClosedCount = db.Tickets.Count(t => t.CustomerId == customerId && t.Status == "Closed");
            ViewBag.PendingCount = db.Tickets.Count(t => t.CustomerId == customerId && t.Status == "Pending");

            return View(tickets);
        }

        // ============================================================
        // LOGOUT
        // ============================================================
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }

        // ============================================================
        // PRIVATE HELPERS
        // ============================================================

        private bool VerifyRecaptcha(string response)
        {
            try
            {
                string secretKey = System.Web.Configuration
                    .WebConfigurationManager.AppSettings["Recaptcha:SecretKey"];

                using (var client = new HttpClient())
                {
                    var result = client.PostAsync(
                        "https://www.google.com/recaptcha/api/siteverify",
                        new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            { "secret", secretKey },
                            { "response", response }
                        })
                    ).Result;

                    var json = result.Content.ReadAsStringAsync().Result;
                    dynamic parsed = JsonConvert.DeserializeObject(json);
                    return (bool)parsed.success;
                }
            }
            catch { return false; }
        }

        // Verification code email
        private void SendVerificationEmail(string toEmail, string name, string code)
        {
            string fromEmail = System.Web.Configuration
                .WebConfigurationManager.AppSettings["Gmail:Email"];
            string fromPassword = System.Web.Configuration
                .WebConfigurationManager.AppSettings["Gmail:Password"];

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("AIchat Support", fromEmail));
            message.To.Add(new MailboxAddress(name, toEmail));
            message.Subject = "Your Verification Code — AIchat";

            message.Body = new TextPart("html")
            {
                Text = $@"
                    <div style='font-family:Arial,sans-serif;max-width:500px;margin:auto'>
                        <h2 style='color:#1F3864'>AIchat — Email Verification</h2>
                        <p>Hello <strong>{name}</strong>,</p>
                        <p>Your verification code is:</p>
                        <div style='font-size:36px;font-weight:bold;
                                    letter-spacing:10px;color:#2E75B6;
                                    padding:20px;background:#f0f4ff;
                                    text-align:center;border-radius:8px'>
                            {code}
                        </div>
                        <p style='color:#888;margin-top:20px;font-size:13px'>
                            If you did not register, ignore this email.
                        </p>
                    </div>"
            };

            using (var smtp = new SmtpClient())
            {
                smtp.Connect("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                smtp.Authenticate(fromEmail, fromPassword);
                smtp.Send(message);
                smtp.Disconnect(true);
            }
        }

        // Ticket status email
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
                        <div style='font-family:Arial,sans-serif;max-width:550px;margin:auto;
                                    border:1px solid #ddd;border-radius:8px;overflow:hidden'>
                            <div style='background:{statusColor};padding:20px'>
                                <h2 style='color:white;margin:0'>AIchat Support</h2>
                            </div>
                            <div style='padding:24px'>
                                <p>Hello <strong>{toName}</strong>,</p>
                                <p>{bodyMessage}</p>
                                <div style='background:#f8f9fa;border-left:4px solid {statusColor};
                                            padding:16px;border-radius:4px;margin:16px 0'>
                                    <p style='margin:0'><strong>Ticket #:</strong> {ticket.Id}</p>
                                    <p style='margin:4px 0'><strong>Title:</strong> {ticket.Title}</p>
                                    <p style='margin:4px 0'><strong>Category:</strong> {ticket.Category}</p>
                                    <p style='margin:0'><strong>Status:</strong> {ticket.Status}</p>
                                </div>
                                <p style='color:#888;font-size:13px'>
                                    Login to AIchat to view your ticket details.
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

        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        private async Task<string> SendToOpenAI(Ticket ticket,
                                                 string userMessage,
                                                 List<AIHistory> previousAI)
        {
            string apiKey = System.Web.Configuration
                .WebConfigurationManager.AppSettings["OpenAI:ApiKey"];

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var messages = new List<object>
                {
                    new { role = "system", content = "You are a helpful customer support AI." },
                    new { role = "user", content = $"Ticket: {ticket.Title}\n{ticket.Description}" }
                };

                foreach (var ai in previousAI.OrderBy(a => a.CreatedAt))
                {
                    messages.Add(new { role = "user", content = ai.AIRequest });
                    messages.Add(new { role = "assistant", content = ai.AIResponse });
                }

                messages.Add(new { role = "user", content = userMessage });

                var requestBody = new { model = "gpt-4", messages };
                var json = JsonConvert.SerializeObject(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(
                    "https://api.openai.com/v1/chat/completions", content);

                var result = await response.Content.ReadAsStringAsync();
                dynamic parsed = JsonConvert.DeserializeObject(result);
                return (string)parsed.choices[0].message.content;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }

    } // END UserController
}