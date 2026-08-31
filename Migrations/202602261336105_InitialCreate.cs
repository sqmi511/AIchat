namespace AIchat.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InitialCreate : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Agents",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(),
                        Email = c.String(),
                        Specialty = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.Tickets",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Title = c.String(),
                        Description = c.String(),
                        Status = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        CustomerId = c.Int(nullable: false),
                        AgentId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Agents", t => t.AgentId)
                .ForeignKey("dbo.Users", t => t.CustomerId)
                .Index(t => t.CustomerId)
                .Index(t => t.AgentId);
            
            CreateTable(
                "dbo.AIHistories",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        AIRequest = c.String(),
                        AIResponse = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        TicketId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Tickets", t => t.TicketId, cascadeDelete: true)
                .Index(t => t.TicketId);
            
            CreateTable(
                "dbo.Analytics",
                c => new
                    {
                        Id = c.Int(nullable: false),
                        ResolutionTime = c.Time(nullable: false, precision: 7),
                        CustomerSatisfaction = c.Int(nullable: false),
                        Actions = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        TicketId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Tickets", t => t.Id)
                .Index(t => t.Id);
            
            CreateTable(
                "dbo.Attachments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        FileName = c.String(),
                        FilePath = c.String(),
                        UploadedAt = c.DateTime(nullable: false),
                        UploadedBy = c.String(),
                        TicketId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Tickets", t => t.TicketId, cascadeDelete: true)
                .Index(t => t.TicketId);
            
            CreateTable(
                "dbo.Users",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(),
                        Email = c.String(),
                        PasswordHash = c.String(),
                        Role = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.Messages",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Content = c.String(),
                        Author = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        TicketId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Tickets", t => t.TicketId, cascadeDelete: true)
                .Index(t => t.TicketId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Messages", "TicketId", "dbo.Tickets");
            DropForeignKey("dbo.Tickets", "CustomerId", "dbo.Users");
            DropForeignKey("dbo.Attachments", "TicketId", "dbo.Tickets");
            DropForeignKey("dbo.Tickets", "AgentId", "dbo.Agents");
            DropForeignKey("dbo.Analytics", "Id", "dbo.Tickets");
            DropForeignKey("dbo.AIHistories", "TicketId", "dbo.Tickets");
            DropIndex("dbo.Messages", new[] { "TicketId" });
            DropIndex("dbo.Attachments", new[] { "TicketId" });
            DropIndex("dbo.Analytics", new[] { "Id" });
            DropIndex("dbo.AIHistories", new[] { "TicketId" });
            DropIndex("dbo.Tickets", new[] { "AgentId" });
            DropIndex("dbo.Tickets", new[] { "CustomerId" });
            DropTable("dbo.Messages");
            DropTable("dbo.Users");
            DropTable("dbo.Attachments");
            DropTable("dbo.Analytics");
            DropTable("dbo.AIHistories");
            DropTable("dbo.Tickets");
            DropTable("dbo.Agents");
        }
    }
}
