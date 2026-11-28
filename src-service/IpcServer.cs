using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace VectorPowerHub.Service
{
    public class IpcServer
    {
        private const string PipeName = "VectorPowerHub_IPC";
        private volatile bool _isRunning;
        private Thread _listenerThread;

        public void Start()
        {
            _isRunning = true;
            _listenerThread = new Thread(ListenLoop);
            _listenerThread.IsBackground = true;
            _listenerThread.Start();
        }

        public void Stop()
        {
            _isRunning = false;
            // A dummy connection to unblock NamedPipeServerStream.WaitForConnection if waiting
            try
            {
                using (NamedPipeClientStream dummy = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    dummy.Connect(200);
                }
            }
            catch { }
        }

        private void ListenLoop()
        {
            while (_isRunning)
            {
                NamedPipeServerStream pipeStream = null;
                try
                {
                    PipeSecurity pipeSecurity = new PipeSecurity();
                    SecurityIdentifier sidUser = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
                    SecurityIdentifier sidSystem = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);

                    pipeSecurity.AddAccessRule(new PipeAccessRule(sidUser, PipeAccessRights.ReadWrite, AccessControlType.Allow));
                    pipeSecurity.AddAccessRule(new PipeAccessRule(sidSystem, PipeAccessRights.FullControl, AccessControlType.Allow));

                    pipeStream = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Message,
                        PipeOptions.Asynchronous,
                        4096,
                        4096,
                        pipeSecurity
                    );

                    pipeStream.WaitForConnection();

                    if (!_isRunning)
                    {
                        pipeStream.Close();
                        break;
                    }

                    // Handle connection in a separate thread to keep listener responsive
                    NamedPipeServerStream currentPipe = pipeStream;
                    pipeStream = null; // Prevent disposal in finally block
                    ThreadPool.QueueUserWorkItem(HandleClient, currentPipe);
                }
                catch (Exception)
                {
                    if (pipeStream != null)
                    {
                        try { pipeStream.Dispose(); } catch { }
                    }
                    Thread.Sleep(500);
                }
            }
        }

        private void HandleClient(object state)
        {
            NamedPipeServerStream pipe = state as NamedPipeServerStream;
            if (pipe == null) return;

            try
            {
                using (pipe)
                {
                    using (StreamReader reader = new StreamReader(pipe, Encoding.UTF8, true, 1024, true))
                    {
                        using (StreamWriter writer = new StreamWriter(pipe, Encoding.UTF8, 1024, true))
                        {
                            string line = reader.ReadLine();
                            if (line != null)
                            {
                                string response = CommandExecutor.Execute(line);
                                writer.WriteLine(response);
                                writer.Flush();
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Client connection error or disconnection
            }
        }
    }
}
