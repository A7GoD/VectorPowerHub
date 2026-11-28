using System.ServiceProcess;

namespace VectorPowerHub.Service
{
    public class PowerService : ServiceBase
    {
        private readonly IpcServer _ipcServer;

        public PowerService()
        {
            this.ServiceName = "VectorPowerService";
            this.CanStop = true;
            this.CanShutdown = true;
            this.AutoLog = true;
            _ipcServer = new IpcServer();
        }

        protected override void OnStart(string[] args)
        {
            _ipcServer.Start();
        }

        protected override void OnStop()
        {
            _ipcServer.Stop();
            base.OnStop();
        }

        protected override void OnShutdown()
        {
            _ipcServer.Stop();
            base.OnShutdown();
        }
    }
}
