using isms_bv1.Helper;
using isms_bv1.Model;
using isms_bv1.Service.inbound;
using NLog;
using System;
using System.Threading.Tasks;

namespace iSMSBV1.InboundTransaction
{
    internal class Program
    {
        private static readonly Logger _log = LogManager.GetCurrentClassLogger();

        private static async Task Main(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                _log.Error("argument command not found. Expected: importcsv --jobname=bv1-inbound_transaction ...");
                Environment.Exit(1);
            }

            if (!string.Equals(args[0], "importcsv", StringComparison.OrdinalIgnoreCase))
            {
                _log.Error($"Unsupported command '{args[0]}'. This executable only supports: importcsv");
                Environment.Exit(2);
            }

            ArgumentModel cfg = ArgumentHelper.Get(args);
            cfg.JobName = "bv1-inbound_transaction"; // force single-job
            string jobSession = Guid.NewGuid().ToString("N");

            if (!string.IsNullOrWhiteSpace(cfg.Logger) && System.IO.File.Exists(cfg.Logger))
                NLog.LogManager.Configuration = new NLog.Config.XmlLoggingConfiguration(cfg.Logger);

            try
            {
                IServiceInboundJob inbound = new ServiceInboundJob();
                await inbound.ExecJob(cfg, jobSession);
            }
            catch (Exception ex)
            {
                _log.Error(ex, "Inbound Transaction job failed");
                Environment.Exit(10);
            }
        }
    }
}
