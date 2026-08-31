using AIchat.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Data.Entity;
using AIchat.Models;
namespace AIchat.Data
{
    public class AppDbContext : DbContext
    {
        // ============================================================
        // Constructor — connects to the connection string in Web.config
        // ============================================================
        public AppDbContext() : base("name=AppDbContext")
        {
        }

        // ============================================================
        // Tables — each DbSet = one table in the database
        // ============================================================
        public DbSet<User> Users { get; set; }
        public DbSet<Agent> Agents { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<AIHistory> AIHistories { get; set; }
        public DbSet<Attachment> Attachments { get; set; }
        public DbSet<Analytics> Analytics { get; set; }
        public DbSet<AgentSchedule> AgentSchedules { get; set; }
        // ============================================================
        // Relations — configure how tables connect to each other
        // ============================================================
        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {// Agent → Schedule (One to One)
            modelBuilder.Entity<AgentSchedule>()
                .HasRequired(s => s.Agent)
                .WithOptional(a => a.Schedule)
                .WillCascadeOnDelete(true);
            // ── User → Tickets (One to Many) ──────────────────────
            modelBuilder.Entity<Ticket>()
                .HasRequired(t => t.Customer)
                .WithMany(u => u.Tickets)
                .HasForeignKey(t => t.CustomerId)
                .WillCascadeOnDelete(false);

            // ── Agent → Tickets (One to Many) ─────────────────────
            modelBuilder.Entity<Ticket>()
                .HasOptional(t => t.AssignedAgent)
                .WithMany(a => a.AssignedTickets)
                .HasForeignKey(t => t.AgentId)
                .WillCascadeOnDelete(false);

            // ── Ticket → Messages (One to Many) ───────────────────
            modelBuilder.Entity<Message>()
                .HasRequired(m => m.Ticket)
                .WithMany(t => t.Messages)
                .HasForeignKey(m => m.TicketId)
                .WillCascadeOnDelete(true);

            // ── Ticket → AIHistory (One to Many) ──────────────────
            modelBuilder.Entity<AIHistory>()
                .HasRequired(a => a.Ticket)
                .WithMany(t => t.AIHistories)
                .HasForeignKey(a => a.TicketId)
                .WillCascadeOnDelete(true);

            // ── Ticket → Attachments (One to Many) ────────────────
            modelBuilder.Entity<Attachment>()
                .HasRequired(a => a.Ticket)
                .WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TicketId)
                .WillCascadeOnDelete(true);

            // ── Ticket → Analytics (One to One) ───────────────────
            modelBuilder.Entity<Analytics>()
                .HasRequired(a => a.Ticket)
                .WithOptional(t => t.Analytics);

            base.OnModelCreating(modelBuilder);
        }
    }
}