namespace SBSL.EmailFilesProcessor.Infrastructure.ServiceManager
{
    public static class ServiceHelpers
    {
        public static void RestartService()
        {
            //https://stackoverflow.com/questions/28431621/how-to-restart-windows-service-by-itself-c-sharp
            // has to be 1 so that the service sees it as a failure and restarts itself

            Environment.Exit(1);
        }
    }
}
