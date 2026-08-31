using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AIchat.Models
{
    public class Message
    {
        public int Id { get; set; }
        public string Content { get; set; }
        public string Author { get; set; }  // Customer / Agent / AI
        public DateTime CreatedAt { get; set; }

        // Foreign Key
        public int TicketId { get; set; }

        // Navigation Property
        public virtual Ticket Ticket { get; set; }
    }
}