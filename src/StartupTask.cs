using System;
using System.Security.Principal;
using System.Windows.Forms;

namespace VectorPowerHub {
    internal static class StartupTask {
        private const string Name = "VectorPowerHub_Startup";
        private const int InteractiveToken = 3, Highest = 1, LogonTrigger = 9, ExecAction = 0, CreateOrUpdate = 6;

        private static dynamic Connect() {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            service.Connect();
            return service;
        }

        internal static bool Enabled() {
            try { return Connect().GetFolder("\\").GetTask(Name).Enabled; }
            catch (Exception) { return false; }
        }

        internal static void Configure(bool enabled, string installerUser) {
            dynamic service = Connect();
            dynamic root = service.GetFolder("\\");
            if (!enabled) {
                root.GetTask(Name).Enabled = false;
                return;
            }
            using (var current = WindowsIdentity.GetCurrent()) {
                string sid = current.User.Value;
                if (current.IsSystem && installerUser != null)
                    sid = new SecurityIdentifier(installerUser).Value;
                dynamic task = CreateDefinition(service, sid, Application.ExecutablePath);
                root.RegisterTaskDefinition(Name, task, CreateOrUpdate, sid, null, InteractiveToken, null);
            }
        }

        internal static dynamic CreateDefinition(dynamic service, string sid, string executable) {
            dynamic task = service.NewTask(0);
            task.Principal.UserId = sid;
            task.Principal.LogonType = InteractiveToken;
            task.Principal.RunLevel = Highest;
            task.Settings.DisallowStartIfOnBatteries = false;
            task.Settings.StopIfGoingOnBatteries = false;
            task.Settings.ExecutionTimeLimit = "PT0S";
            task.Settings.StartWhenAvailable = true;
            dynamic trigger = task.Triggers.Create(LogonTrigger);
            trigger.UserId = sid;
            trigger.Delay = "PT10S";
            dynamic action = task.Actions.Create(ExecAction);
            action.Path = executable;
            action.Arguments = "/minimized";
            return task;
        }
    }
}
