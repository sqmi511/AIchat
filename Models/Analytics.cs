using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AIchat.Models
{
    public class Analytics
    {
        public int Id { get; set; }
        public TimeSpan ResolutionTime { get; set; }
        public int CustomerSatisfaction { get; set; }
        public string Actions { get; set; }
        public DateTime CreatedAt { get; set; }

        // Foreign Key
        public int TicketId { get; set; }

        // Navigation Property
        public virtual Ticket Ticket { get; set; }
    }
}