using Project.Models;

namespace Project.Services
{
    public interface IAgreementPdfService
    {
        byte[] GenerateAgreementPdf(Order order);
    }
}