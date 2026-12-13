# Goldfish Avatar Gallery

An avatar picker for Jellyfin Web profiles. Includes eight original illustrations
of the same goldfish mascot in different costumes, sized for profile pictures.
The picker adds one button to the signed-in user's own profile page and saves
images using Jellyfin's built-in profile-image upload.

## Compatibility

Build target is Jellyfin 12.4 and .NET 10. The server must have File
Transformation 3.x enabled. The picker runs in Jellyfin Web and web-based TV
clients. A native app needs its own picker UI, and can display the avatar saved
through Jellyfin Web.

## Build and install

```sh
dotnet build src/GoldfishGallery.csproj --configuration Release
```

Load `GoldfishGallery.dll` from a dedicated plugin folder on the server and
restart Jellyfin. In a client, open **Settings → Profile → Choose from gallery**.
If the button is missing, refresh Jellyfin Web and check that the scheduled
task **Register Goldfish Avatar Gallery** ran successfully.

Gallery pictures are embedded JPEGs. The routes authenticate image requests
with Jellyfin's existing user session. No external image host or new account
privileges are required.
