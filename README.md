# Goldfish Avatar Gallery

An avatar picker for Jellyfin Web profiles. Includes eight original illustrations
of the same goldfish mascot in different costumes, sized for profile pictures.
The picker adds one button to the signed-in user's own profile page and saves
images using Jellyfin's built-in profile-image upload.

## Requirements

- Jellyfin Server 12.4. The plugin was tested on 12.4.0.
- .NET 10 SDK on the machine that builds the plugin.
- File Transformation 3.x for your Jellyfin server version. The gallery was
  tested with version 3.0.3.0.

The picker is available in Jellyfin Web. Native clients can display the saved
picture through Jellyfin's standard profile image support.

## Install in Jellyfin

### 1. Enable File Transformation

If **File Transformation** is already active under **Dashboard → Plugins → My
Plugins**, skip this step. Otherwise, add the repository below under
**Dashboard → Plugins → Repositories**, then install **File Transformation**
from the plugin catalog. Restart Jellyfin and confirm the dependency is active.

```text
https://www.iamparadox.dev/jellyfin/plugins/manifest.json
```

[File Transformation installation guide](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation#installation)

### 2. Build the gallery

Install the gallery manually from source.

```sh
git clone https://github.com/roikeman/jellyfin-goldfish-gallery.git
cd jellyfin-goldfish-gallery
dotnet build src/GoldfishGallery.csproj --configuration Release --output dist
```

### 3. Copy the plugin to the server

Find the existing `plugins` directory on the Jellyfin server. It should already
contain the File Transformation plugin. Common paths depend on the installation.

| Installation | Typical plugin directory |
| --- | --- |
| Debian or Ubuntu package | `/var/lib/jellyfin/plugins` |
| Official Jellyfin container | `/config/plugins` inside the container |
| LinuxServer.io container | `/config/data/plugins` inside the container |
| Windows direct install | `%LOCALAPPDATA%\jellyfin\plugins` |

Create a subdirectory called `Goldfish Avatar Gallery_1.0.0.0` there and copy
`dist/GoldfishGallery.dll` into it. Only the gallery DLL is needed. For a
Debian or Ubuntu package installation, run this from the repository directory
on the server:

```sh
plugin_dir='/var/lib/jellyfin/plugins/Goldfish Avatar Gallery_1.0.0.0'
sudo install -d -m 0755 "$plugin_dir"
sudo install -m 0644 dist/GoldfishGallery.dll "$plugin_dir/GoldfishGallery.dll"
sudo systemctl restart jellyfin
```

For a container installation, copy the DLL into the corresponding directory
in Jellyfin's persistent configuration mount or volume. Ensure the Jellyfin
process can read the file and traverse the directory, then restart the
existing Jellyfin container.

[Jellyfin's manual plugin installation guide](https://jellyfin.org/docs/general/server/plugins/#manual)

### 4. Verify and use the gallery

1. In **Dashboard → Plugins → My Plugins**, confirm **Goldfish Avatar Gallery**
   and **File Transformation** are active.
2. Reload Jellyfin Web. Open your **User Menu → Profile → Choose from gallery**.
3. Select an avatar and choose **Use this picture**. Reload the profile to
   verify the picture was saved.

If the plugin appears in the dashboard but the gallery button is missing, run
**Register Goldfish Avatar Gallery** from **Dashboard → Scheduled Tasks** and
reload Jellyfin Web. If the task fails, check the Jellyfin server logs.

Gallery pictures are embedded JPEGs. The routes authenticate image requests
with Jellyfin's existing user session. No external image host or new account
privileges are required.

## Uninstall

Stop Jellyfin, move the `Goldfish Avatar Gallery_1.0.0.0` directory out of its
`plugins` directory, and start Jellyfin again. Profile pictures already
chosen from the gallery are stored as Jellyfin user images and remain available.
