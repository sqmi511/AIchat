using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AIchat.Models
{
    public class Attachment
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public DateTime UploadedAt { get; set; }
        public string UploadedBy { get; set; }  // Customer / Agent

        // Foreign Key
        public int TicketId { get; set; }

        // Navigation Property
        public virtual Ticket Ticket { get; set; }
    }
}