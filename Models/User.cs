using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AIchat.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsVerified { get; set; }
        public string VerificationCode { get; set; }

        // Navigation Properties
        public virtual ICollection<Ticket> Tickets { get; set; }
    }
}