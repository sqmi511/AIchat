using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIchat.Models
{
    public class AgentSchedule
    {
        [Key, ForeignKey("Agent")]
        public int AgentId { get; set; }
        public string WorkingDays { get; set; } // e.g. "Mon,Tue,Wed,Thu,Fri"
        public int StartHour { get; set; }      // e.g. 8  = 8:00 AM
        public int EndHour { get; set; }        // e.g. 17 = 5:00 PM

        public virtual Agent Agent { get; set; }
    }
}