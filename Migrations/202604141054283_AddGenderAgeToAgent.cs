namespace AIchat.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddGenderAgeToAgent : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Agents", "Gender", c => c.String());
            AddColumn("dbo.Agents", "Age", c => c.Int(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Agents", "Age");
            DropColumn("dbo.Agents", "Gender");
        }
    }
}
