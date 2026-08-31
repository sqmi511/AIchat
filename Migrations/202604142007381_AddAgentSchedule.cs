namespace AIchat.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAgentSchedule : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AgentSchedules",
                c => new
                    {
                        Id = c.Int(nullable: false),
                        AgentId = c.Int(nullable: false),
                        WorkingDays = c.String(),
                        StartHour = c.Int(nullable: false),
                        EndHour = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Agents", t => t.Id, cascadeDelete: true)
                .Index(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.AgentSchedules", "Id", "dbo.Agents");
            DropIndex("dbo.AgentSchedules", new[] { "Id" });
            DropTable("dbo.AgentSchedules");
        }
    }
}
