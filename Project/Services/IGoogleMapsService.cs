using Project.ViewModels;

namespace Project.Services
{
    public interface IGoogleMapsService
    {
        Task<GeocodeResultViewModel> GeocodeAddressAsync(string address);

        Task<GoogleMapsDistanceResult> GetDrivingDistanceAsync(
            decimal originLatitude,
            decimal originLongitude,
            decimal destinationLatitude,
            decimal destinationLongitude);
    }
}