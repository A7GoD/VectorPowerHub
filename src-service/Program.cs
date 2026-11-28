using System.ServiceProcess;

namespace VectorPowerHub.Service
{
    static class Program
    {
        static void Main()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[] 
            {
                new PowerService()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}
