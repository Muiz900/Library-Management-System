using System;
using System.Web;
using Server.Database;
using Server.Services;

namespace Server
{
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            var ctx = new MongoContext();
            DbSeeder.SeedAdminUser(ctx);
            DbSeeder.SeedDemoData(ctx);
            // Start the background maintenance scheduler
            SchedulerService.Start();
        }

        protected void Application_End(object sender, EventArgs e)
        {
            // Stop the scheduler when the application pool recycles or shuts down
            SchedulerService.Stop();
        }
    }
}
