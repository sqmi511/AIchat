namespace AIchat.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddCategoryToTicket : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Tickets", "Category", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Tickets", "Category");
        }
    }
}
