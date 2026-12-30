using TipSimulator.Models;
namespace TipSimulator.Services;

public sealed class AndroidLocationProvider : ILocationProvider
{
    public async Task<TipLocation?> GetAsync(CancellationToken token)
    {
        var permission = await MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<Permissions.LocationWhenInUse>());
        if (permission != PermissionStatus.Granted) return null;
        var location = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(8)), token);
        if (location is null) return null;
        var result = new TipLocation(location.Latitude, location.Longitude, location.Accuracy);
        try
        {
            var place = (await Geocoding.Default.GetPlacemarksAsync(location.Latitude, location.Longitude).WaitAsync(token)).FirstOrDefault();
            if (place is not null)
            {
                var state = UsStates.Normalize(place.AdminArea, place.CountryCode);
                result = result with { City = place.Locality, State = state.Name, StateCode = state.Code, Country = place.CountryCode };
            }
        }
        catch (Exception) { /* Coordinates remain useful when reverse geocoding fails. */ }
        return result;
    }
}
