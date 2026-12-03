
using OPAOWebService.Infrastructure.Logger;
using System;
using System.Diagnostics;

namespace OPAOWebService
{
    public class Global : System.Web.HttpApplication
    {

        protected void Application_Start(object sender, EventArgs e)
        {
            Debug.WriteLine("starting application in global.asax...................................");

            try
            {
                // If it fails here, it won't "brick" your Web Service classes.
                ILoggingConfig loggerSetup = new LoggingConfig();
                loggerSetup.Initialize();

            }
            catch (Exception ex)
            {
                // Log the error using your newly initialized logger
                System.Diagnostics.Debug.WriteLine($"Startup Error: {ex.Message}");
                // If you have a real logger: logger.Error("Startup failed", ex);
            }
        }
    }
}
