let profileLocationMap = null;
let profileLocationMarker = null;
let profileGoogleReady = false;
const locationText = (tr, en) => document.documentElement.lang === 'en' ? en : tr;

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
        setProfileLocationStatus(locationText("Tarayıcınız konum hizmetlerini desteklemiyor.", "Your browser does not support location services."), true);
        return;
    }

    setProfileLocationStatus(locationText("Konumunuz alınıyor…", "Getting your current location…"), false);

    navigator.geolocation.getCurrentPosition(
        function (position) {
            const latitude = position.coords.latitude;
            const longitude = position.coords.longitude;

            reverseGeocodeLocation(latitude, longitude);
        },
        function (error) {
            let message = locationText("Konumunuz alınamadı.", "Could not get your location.");

            if (error.code === error.PERMISSION_DENIED) {
                message = locationText("Konum izni verilmedi. Tarayıcınızdan izin verebilir veya adresinizi yazabilirsiniz.", "Location permission was denied. Allow access in your browser or type your address.");
            } else if (error.code === error.POSITION_UNAVAILABLE) {
                message = locationText("Konum bilgisi kullanılamıyor.", "Location information is unavailable.");
            } else if (error.code === error.TIMEOUT) {
                message = locationText("Konum isteği zaman aşımına uğradı.", "Location request timed out.");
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
        setProfileLocationStatus(locationText("Koordinatlar alındı. Harita kapalı olduğu için adresinizi yazıp profili kaydedin.", "Coordinates filled in. Maps is unavailable, so type your address and save your profile."), false);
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
                setProfileLocationStatus(locationText("Konumunuz bulundu ve adresiniz dolduruldu.", "Location detected and address filled in."), false);
            } else {
                setLocationFields(latitude, longitude, "");
                setProfileLocationStatus(locationText("Koordinatlar alındı. Adresinizi yazın.", "Coordinates filled in. Please type your address."), true);
            }
        }
    );
}

function geocodeTypedAddress() {
    const addressInput = getAddressInput();

    if (!addressInput || !addressInput.value.trim()) {
        setProfileLocationStatus(locationText("Önce adresinizi yazın.", "Please type an address first."), true);
        return;
    }

    if (!profileGoogleReady || typeof google === "undefined" || !google.maps) {
        setProfileLocationStatus(locationText("Harita henüz hazır değil. Birkaç saniye sonra tekrar deneyin.", "Google Maps is not ready yet. Please try again in a few seconds."), true);
        return;
    }

    const geocoder = new google.maps.Geocoder();

    setProfileLocationStatus(locationText("Adresiniz Google Haritalar ile kontrol ediliyor…", "Checking address with Google Maps…"), false);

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

                setProfileLocationStatus(locationText("Adresinizin koordinatları bulundu.", "Address converted to coordinates."), false);
            } else {
                setProfileLocationStatus(locationText("Google Haritalar bu adresi bulamadı.", "Google Maps could not find this address."), true);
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
            title: locationText("Seçilen konum", "Selected location")
        });
    } else {
        profileLocationMarker.setPosition(position);
    }
}
