using isms_bv1.Model;
using System.Threading.Tasks;

namespace isms_bv1.Service.inbound
{
    public interface IServiceInboundJob
    {
        Task ExecJob(ArgumentModel cfg, string sessionId);
        Task ProcessTransaction(ArgumentModel cfg, string sessionId);
        Task ProcessPriceList(ArgumentModel cfg, string sessionId);
    }
}
