using Project.Models;

namespace Project.Services
{
    public interface IReceiptPdfService
    {
        byte[] GenerateReceiptPdf(Order order);
    }
}