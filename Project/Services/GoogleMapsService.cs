using System.Text.Json;
using Microsoft.Extensions.Options;
using Project.Models;
using Project.ViewModels;

namespace Project.Services
{
    public class GoogleMapsService : IGoogleMapsService
    {
        private readonly HttpClient _httpClient;
        private readonly GoogleMapsSettings _settings;

        public GoogleMapsService(HttpClient httpClient, IOptions<GoogleMapsSettings> settings)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
        }

        public async Task<GeocodeResultViewModel> GeocodeAddressAsync(string address)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey) || _settings.ApiKey == "YOUR_GOOGLE_MAPS_API_KEY")
            {
                return new GeocodeResultViewModel
                {
                    Success = false,
                    ErrorMessage = "Google Maps API key is missing."
                };
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                return new GeocodeResultViewModel
                {
                    Success = false,
                    ErrorMessage = "Address is empty."
                };
            }

            string url =
                "https://maps.googleapis.com/maps/api/geocode/json" +
                $"?address={Uri.EscapeDataString(address)}" +
                $"&key={Uri.EscapeDataString(_settings.ApiKey)}";

            try
            {
                string json = await _httpClient.GetStringAsync(url);

                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                string status = root.GetProperty("status").GetString() ?? "";

                if (status != "OK")
                {
                    return new GeocodeResultViewModel
                    {
                        Success = false,
                        ErrorMessage = $"Google Geocoding failed: {status}"
                    };
                }

                var firstResult = root.GetProperty("results")[0];
                var location = firstResult
                    .GetProperty("geometry")
                    .GetProperty("location");

                decimal latitude = location.GetProperty("lat").GetDecimal();
                decimal longitude = location.GetProperty("lng").GetDecimal();

                string formattedAddress = firstResult.GetProperty("formatted_address").GetString() ?? address;

                return new GeocodeResultViewModel
                {
                    Success = true,
                    Latitude = latitude,
                    Longitude = longitude,
                    FormattedAddress = formattedAddress
                };
            }
            catch (Exception ex)
            {
                return new GeocodeResultViewModel
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<GoogleMapsDistanceResult> GetDrivingDistanceAsync(
            decimal originLatitude,
            decimal originLongitude,
            decimal destinationLatitude,
            decimal destinationLongitude)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey) || _settings.ApiKey == "YOUR_GOOGLE_MAPS_API_KEY")
            {
                return new GoogleMapsDistanceResult
                {
                    Success = false,
                    ErrorMessage = "Google Maps API key is missing."
                };
            }

            string origin = $"{originLatitude},{originLongitude}";
            string destination = $"{destinationLatitude},{destinationLongitude}";

            string url =
                "https://maps.googleapis.com/maps/api/distancematrix/json" +
                $"?origins={Uri.EscapeDataString(origin)}" +
                $"&destinations={Uri.EscapeDataString(destination)}" +
                "&mode=driving" +
                "&units=metric" +
                $"&key={Uri.EscapeDataString(_settings.ApiKey)}";

            try
            {
                string json = await _httpClient.GetStringAsync(url);

                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                string status = root.GetProperty("status").GetString() ?? "";

                if (status != "OK")
                {
                    return new GoogleMapsDistanceResult
                    {
                        Success = false,
                        ErrorMessage = $"Google Distance Matrix failed: {status}"
                    };
                }

                var element = root
                    .GetProperty("rows")[0]
                    .GetProperty("elements")[0];

                string elementStatus = element.GetProperty("status").GetString() ?? "";

                if (elementStatus != "OK")
                {
                    return new GoogleMapsDistanceResult
                    {
                        Success = false,
                        ErrorMessage = $"Google route failed: {elementStatus}"
                    };
                }

                double distanceMeters = element
                    .GetProperty("distance")
                    .GetProperty("value")
                    .GetDouble();

                string distanceText = element
                    .GetProperty("distance")
                    .GetProperty("text")
                    .GetString() ?? "";

                string durationText = element
                    .GetProperty("duration")
                    .GetProperty("text")
                    .GetString() ?? "";

                return new GoogleMapsDistanceResult
                {
                    Success = true,
                    DistanceKm = distanceMeters / 1000.0,
                    DistanceText = distanceText,
                    DurationText = durationText
                };
            }
            catch (Exception ex)
            {
                return new GoogleMapsDistanceResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }
    }
}