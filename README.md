# Goldfish Avatar Gallery

An avatar picker for Jellyfin Web profiles. Includes eight original illustrations
of the same goldfish mascot in different costumes, sized for profile pictures.
The picker adds one button to the signed-in user's own profile page and saves
images using Jellyfin's built-in profile-image upload.

## Install from the Jellyfin catalog

A server administrator can install the gallery on Jellyfin 12.4 using the
prebuilt package.

1. Install **File Transformation 3.x** for your server version and make sure it
   is active. If it is already active, skip this step.
   [File Transformation installation guide](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation#installation)
2. In Jellyfin, open **Dashboard → Plugins → Repositories**, select **Add**,
   and enter **Goldfish Avatar Gallery** as the repository name. Paste this URL
   into the repository URL field and save.

   ```text
   https://raw.githubusercontent.com/roikeman/jellyfin-goldfish-gallery/main/manifest.json
   ```

3. Open **Dashboard → Plugins → Catalog**, select **Goldfish Avatar Gallery**,
   and choose **Install**. Restart Jellyfin once the installation completes.
4. In Jellyfin Web, reload the page and open **User Menu → Profile → Choose
   from gallery**. Pick an avatar and select **Use this picture**.

Users choose their pictures from their own profiles once the server
administrator has installed the plugin. Native clients can display the saved
picture through Jellyfin's standard profile image support.

## Troubleshooting

- If the gallery is missing from the catalog, confirm the repository is enabled
  and that the server runs Jellyfin 12.4 or later. This package was tested on
  Jellyfin 12.4.0 with File Transformation 3.0.3.0.
- If the gallery is installed but its button is missing, confirm **File
  Transformation** and **Goldfish Avatar Gallery** are active under
  **Dashboard → Plugins → My Plugins**. Run **Register Goldfish Avatar
  Gallery** under **Dashboard → Scheduled Tasks**, then reload Jellyfin Web.
- The avatar images are included in the package and served by your Jellyfin
  server to signed-in users.

## Uninstall

Open **Dashboard → Plugins → My Plugins**, uninstall **Goldfish Avatar Gallery**,
and restart Jellyfin. Pictures already saved to user profiles remain available.

## Build from source

For development, run this from a checkout with the .NET 10 SDK.

```sh
dotnet build src/GoldfishGallery.csproj --configuration Release --output dist
```
