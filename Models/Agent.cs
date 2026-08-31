using System.Collections.Generic;

namespace AIchat.Models
{
    public class Agent
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Specialty { get; set; }
        public string Gender { get; set; }
        public int Age { get; set; }
        public virtual AgentSchedule Schedule { get; set; }
        public virtual ICollection<Ticket> AssignedTickets { get; set; }
    }
}