using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AIchat.Models
{
    public class AIHistory
    {
        public int Id { get; set; }
        public string AIRequest { get; set; }
        public string AIResponse { get; set; }
        public DateTime CreatedAt { get; set; }

        // Foreign Key
        public int TicketId { get; set; }

        // Navigation Property
        public virtual Ticket Ticket { get; set; }
    }
}