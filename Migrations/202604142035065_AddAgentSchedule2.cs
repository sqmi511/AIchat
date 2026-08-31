namespace AIchat.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAgentSchedule2 : DbMigration
    {
        public override void Up()
        {
            DropColumn("dbo.AgentSchedules", "AgentId");
            RenameColumn(table: "dbo.AgentSchedules", name: "Id", newName: "AgentId");
            RenameIndex(table: "dbo.AgentSchedules", name: "IX_Id", newName: "IX_AgentId");
        }
        
        public override void Down()
        {
            RenameIndex(table: "dbo.AgentSchedules", name: "IX_AgentId", newName: "IX_Id");
            RenameColumn(table: "dbo.AgentSchedules", name: "AgentId", newName: "Id");
            AddColumn("dbo.AgentSchedules", "AgentId", c => c.Int(nullable: false));
        }
    }
}
