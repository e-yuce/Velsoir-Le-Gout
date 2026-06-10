let profileLocationMap = null;
let profileLocationMarker = null;
let profileGoogleReady = false;

function initProfileLocationTools() {
    profileGoogleReady = true;
    setupProfileLocationTools();
}

document.addEventListener("DOMContentLoaded", function () {
    setupProfileLocationTools();
});

function setupProfileLocationTools() {
    const useCurrentButton = document.getElementById("use-current-location-button");
    const geocodeAddressButton = document.getElementById("geocode-address-button");

    if (useCurrentButton && !useCurrentButton.dataset.bound) {
        useCurrentButton.dataset.bound = "true";

        useCurrentButton.addEventListener("click", function () {
            useCurrentLocation();
        });
    }

    if (geocodeAddressButton && !geocodeAddressButton.dataset.bound) {
        geocodeAddressButton.dataset.bound = "true";

        geocodeAddressButton.addEventListener("click", function () {
            geocodeTypedAddress();
        });
    }

    renderProfileMapFromFields();
}

function setProfileLocationStatus(message, isError) {
    const statusElement = document.getElementById("profile-location-status");

    if (!statusElement) {
        return;
    }

    statusElement.textContent = message;
    statusElement.className = isError ? "alert alert-danger" : "alert alert-info";
    statusElement.style.display = "block";
}

function getAddressInput() {
    return document.getElementById("Address");
}

function getLatitudeInput() {
    return document.getElementById("Latitude");
}

function getLongitudeInput() {
    return document.getElementById("Longitude");
}

function setLocationFields(latitude, longitude, address) {
    const latitudeInput = getLatitudeInput();
    const longitudeInput = getLongitudeInput();
    const addressInput = getAddressInput();

    if (latitudeInput) {
        latitudeInput.value = Number(latitude).toFixed(6);
    }

    if (longitudeInput) {
        longitudeInput.value = Number(longitude).toFixed(6);
    }

    if (addressInput && address) {
        addressInput.value = address;
    }

    renderProfileMap(Number(latitude), Number(longitude));
}

function useCurrentLocation() {
    if (!navigator.geolocation) {
        setProfileLocationStatus("Your browser does not support location services.", true);
        return;
    }

    setProfileLocationStatus("Getting your current location...", false);

    navigator.geolocation.getCurrentPosition(
        function (position) {
            const latitude = position.coords.latitude;
            const longitude = position.coords.longitude;

            reverseGeocodeLocation(latitude, longitude);
        },
        function (error) {
            let message = "Could not get your location.";

            if (error.code === error.PERMISSION_DENIED) {
                message = "Location permission was denied. Please allow location access in your browser.";
            } else if (error.code === error.POSITION_UNAVAILABLE) {
                message = "Location information is unavailable.";
            } else if (error.code === error.TIMEOUT) {
                message = "Location request timed out.";
            }

            setProfileLocationStatus(message, true);
        },
        {
            enableHighAccuracy: true,
            timeout: 15000,
            maximumAge: 0
        }
    );
}

function reverseGeocodeLocation(latitude, longitude) {
    if (!profileGoogleReady || typeof google === "undefined" || !google.maps) {
        setLocationFields(latitude, longitude, "");
        setProfileLocationStatus("Coordinates saved, but Google Maps is not ready to convert them into an address.", true);
        return;
    }

    const geocoder = new google.maps.Geocoder();

    geocoder.geocode(
        {
            location: {
                lat: Number(latitude),
                lng: Number(longitude)
            }
        },
        function (results, status) {
            if (status === "OK" && results && results.length > 0) {
                setLocationFields(latitude, longitude, results[0].formatted_address);
                setProfileLocationStatus("Location detected and address filled successfully.", false);
            } else {
                setLocationFields(latitude, longitude, "");
                setProfileLocationStatus("Coordinates saved, but address could not be detected.", true);
            }
        }
    );
}

function geocodeTypedAddress() {
    const addressInput = getAddressInput();

    if (!addressInput || !addressInput.value.trim()) {
        setProfileLocationStatus("Please type an address first.", true);
        return;
    }

    if (!profileGoogleReady || typeof google === "undefined" || !google.maps) {
        setProfileLocationStatus("Google Maps is not ready yet. Please try again in a few seconds.", true);
        return;
    }

    const geocoder = new google.maps.Geocoder();

    setProfileLocationStatus("Checking address with Google Maps...", false);

    geocoder.geocode(
        {
            address: addressInput.value.trim()
        },
        function (results, status) {
            if (status === "OK" && results && results.length > 0) {
                const location = results[0].geometry.location;

                setLocationFields(
                    location.lat(),
                    location.lng(),
                    results[0].formatted_address
                );

                setProfileLocationStatus("Address converted to coordinates successfully.", false);
            } else {
                setProfileLocationStatus("Google Maps could not find this address.", true);
            }
        }
    );
}

function renderProfileMapFromFields() {
    const latitudeInput = getLatitudeInput();
    const longitudeInput = getLongitudeInput();

    if (!latitudeInput || !longitudeInput) {
        return;
    }

    const latitude = Number(latitudeInput.value);
    const longitude = Number(longitudeInput.value);

    if (!Number.isFinite(latitude) || !Number.isFinite(longitude)) {
        return;
    }

    if (latitude === 0 && longitude === 0) {
        return;
    }

    renderProfileMap(latitude, longitude);
}

function renderProfileMap(latitude, longitude) {
    const mapElement = document.getElementById("profile-location-map");

    if (!mapElement) {
        return;
    }

    if (!profileGoogleReady || typeof google === "undefined" || !google.maps) {
        return;
    }

    const position = {
        lat: Number(latitude),
        lng: Number(longitude)
    };

    if (!profileLocationMap) {
        profileLocationMap = new google.maps.Map(mapElement, {
            center: position,
            zoom: 14,
            mapTypeControl: false,
            streetViewControl: false,
            fullscreenControl: true
        });
    } else {
        profileLocationMap.setCenter(position);
        profileLocationMap.setZoom(14);
    }

    if (!profileLocationMarker) {
        profileLocationMarker = new google.maps.Marker({
            position: position,
            map: profileLocationMap,
            title: "Selected Location"
        });
    } else {
        profileLocationMarker.setPosition(position);
    }
}