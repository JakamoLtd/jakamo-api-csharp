using System.IO;
using System.Threading.Tasks;
using Ardalis.Result;
using Jakamo.Api.DTO;

namespace Jakamo.Api.Interfaces
{
    public interface IPurchaseOrderClient
    {
        Task<Result<bool>> SendOrder(Stream orderXml);
        Task<Result<bool>> UpdateOrder(string orderId, Stream orderXml);
        Task<Result<bool>> SendStatusMessage(string orderId, Stream statusMessageXml);
        Task<Result<bool>> CancelOrder(string orderId, Stream cancellationXml);
        Task<Result<bool>> OrderReceived(string orderId, Stream orderReceivedXml);
        Task<Result<PurchaseOrderDto>> GetOrderResponse();

        Task<Result<bool>> RemoveOrderResponseFromQueue(string acknowledgementUri);
    }
}