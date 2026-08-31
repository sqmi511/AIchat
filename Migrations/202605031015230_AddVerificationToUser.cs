namespace AIchat.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddVerificationToUser : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Users", "IsVerified", c => c.Boolean(nullable: false));
            AddColumn("dbo.Users", "VerificationCode", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Users", "VerificationCode");
            DropColumn("dbo.Users", "IsVerified");
        }
    }
}
