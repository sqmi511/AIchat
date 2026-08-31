using System;
using System.Linq;
using System.Web.Mvc;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Data.Entity;
using AIchat.Models;
using AIchat.Data;

namespace AIchat.Controllers
{
    public class AIController : Controller
    {
        private AppDbContext db = new AppDbContext();

        private async Task<bool> CheckIfSolved(string userMessage, string aiResponse)
        {
            try
            {
                string apiKey = System.Web.Configuration
                                .WebConfigurationManager
                                .AppSettings["OpenAI:ApiKey"];

                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.Clear();
                    client.DefaultRequestHeaders
                          .Add("Authorization", $"Bearer {apiKey}");

                    var messages = new List<object>
                    {
                        new { role = "system",
                              content = "You are an evaluator. Based on the customer message and AI response, determine if the customer's problem has been fully resolved. Reply with only YES or NO." },
                        new { role = "user",
                              content = $"Customer message: {userMessage}\n\nAI Response: {aiResponse}\n\nWas the problem fully resolved? Reply YES or NO only." }
                    };

                    var requestBody = new
                    {
                        model = "llama-3.3-70b-versatile",
                        messages = messages,
                        max_tokens = 10,
                        temperature = 0.1
                    };

                    var json = JsonConvert.SerializeObject(requestBody);
                    var content = new StringContent(
                                  json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(
                        "https://api.groq.com/openai/v1/chat/completions",
                        content);

                    if (!response.IsSuccessStatusCode)
                        return false;

                    var result = await response.Content.ReadAsStringAsync();
                    dynamic parsed = JsonConvert.DeserializeObject(result);
                    string answer = (string)parsed.choices[0].message.content;

                    return answer.Trim().ToUpper().Contains("YES");
                }
            }
            catch
            {
                return false;
            }
        }

        [HttpPost]
        public async Task<ActionResult> SendMessageToAI(int ticketId, string message)
        {
            if (Session["UserId"] == null)
                return Json(new { error = "Not authenticated" });

            try
            {
                var ticket = db.Tickets
                               .Include(t => t.Messages)
                               .Include(t => t.AIHistories)
                               .FirstOrDefault(t => t.Id == ticketId);

                if (ticket == null)
                    return Json(new { error = "Ticket not found" });

                var previousAI = db.AIHistories
                                   .Where(a => a.TicketId == ticketId)
                                   .OrderByDescending(a => a.CreatedAt)
                                   .Take(5)
                                   .ToList();

                string aiResponse = await CallAI(ticket, message, previousAI);

                var history = new AIHistory
                {
                    TicketId = ticketId,
                    AIRequest = message,
                    AIResponse = aiResponse,
                    CreatedAt = DateTime.Now
                };
                db.AIHistories.Add(history);

                // Check if solved — if yes, just notify, do NOT close
                bool isSolved = await CheckIfSolved(message, aiResponse);

                if (isSolved && ticket.Status != "Closed")
                {
                    var notifyMessage = new Message
                    {
                        TicketId = ticketId,
                        Content = "✅ AI believes this issue has been resolved. Waiting for the assigned agent to close the ticket.",
                        Author = "AI",
                        CreatedAt = DateTime.Now
                    };
                    db.Messages.Add(notifyMessage);
                }

                db.SaveChanges();

                return Json(new
                {
                    response = aiResponse,
                    ticketClosed = false,
                    solved = isSolved,
                    message = isSolved
                        ? "✅ AI believes your issue is resolved. An agent will close the ticket shortly."
                        : ""
                });
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        [HttpPost]
        public ActionResult EscalateTicket(int ticketId, string reason)
        {
            try
            {
                var ticket = db.Tickets.Find(ticketId);
                if (ticket == null)
                    return Json(new { error = "Ticket not found" });

                ticket.Status = "Open";

                var message = new Message
                {
                    TicketId = ticketId,
                    Content = $"AI Escalation: {reason}",
                    Author = "AI",
                    CreatedAt = DateTime.Now
                };

                db.Messages.Add(message);
                db.SaveChanges();

                return Json(new { success = "Ticket escalated to human agent" });
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<ActionResult> SummarizeTicket(int ticketId)
        {
            if (Session["UserId"] == null)
                return Json(new { error = "Not authenticated" });

            try
            {
                var ticket = db.Tickets
                               .Include(t => t.Messages)
                               .Include(t => t.AIHistories)
                               .FirstOrDefault(t => t.Id == ticketId);

                if (ticket == null)
                    return Json(new { error = "Ticket not found" });

                string allMessages = string.Join("\n",
                    ticket.Messages.Select(m => $"{m.Author}: {m.Content}"));

                string prompt = $"Summarize this support ticket:\n" +
                                $"Title: {ticket.Title}\n" +
                                $"Description: {ticket.Description}\n" +
                                $"Messages:\n{allMessages}";

                string summary = await CallAI(ticket, prompt, new List<AIHistory>());

                return Json(new { summary = summary });
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        private async Task<string> CallAI(Ticket ticket,
                                           string userMessage,
                                           List<AIHistory> previousAI)
        {
            string apiKey = System.Web.Configuration
                            .WebConfigurationManager
                            .AppSettings["OpenAI:ApiKey"];

            if (string.IsNullOrEmpty(apiKey))
                throw new Exception("API key is missing in Web.config");

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders
                      .Add("Authorization", $"Bearer {apiKey}");

                var messages = new List<object>
                {
                    new { role = "system",
                          content = "You are a helpful customer support AI assistant. Help customers resolve their issues clearly and professionally." },
                    new { role = "user",
                          content = $"Ticket Title: {ticket.Title}\nDescription: {ticket.Description}" }
                };

                foreach (var ai in previousAI.OrderBy(a => a.CreatedAt))
                {
                    messages.Add(new { role = "user", content = ai.AIRequest });
                    messages.Add(new { role = "assistant", content = ai.AIResponse });
                }

                messages.Add(new { role = "user", content = userMessage });

                var requestBody = new
                {
                    model = "llama-3.3-70b-versatile",
                    messages = messages,
                    max_tokens = 500,
                    temperature = 0.7
                };

                var json = JsonConvert.SerializeObject(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(
                    "https://api.groq.com/openai/v1/chat/completions",
                    content);

                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    throw new Exception($"API Error: {result}");

                dynamic parsed = JsonConvert.DeserializeObject(result);
                return (string)parsed.choices[0].message.content;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}