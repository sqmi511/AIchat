using System;
using System.Collections.Generic;

namespace AIchat.Models
{
    public class Ticket
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string Category { get; set; }
        public DateTime CreatedAt { get; set; }

        public int CustomerId { get; set; }
        public int? AgentId { get; set; }

        public virtual User Customer { get; set; }
        public virtual Agent AssignedAgent { get; set; }
        public virtual ICollection<Message> Messages { get; set; }
        public virtual ICollection<AIHistory> AIHistories { get; set; }
        public virtual ICollection<Attachment> Attachments { get; set; }
        public virtual Analytics Analytics { get; set; }
    }
}