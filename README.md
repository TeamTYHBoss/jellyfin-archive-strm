# Archive.org STRM for Jellyfin

Archive.org only. Searches the Internet Archive's Advanced Search API and Metadata API, then writes `.strm` files into:

- `Movies/Title (Year)/Title (Year).strm`
- `TV/Show/Season 01/Show S01E01.strm`
- `Music/Artist/Album/Track.strm`

Build with `dotnet publish -c Release`, copy the output into a folder under Jellyfin's `plugins` directory, and restart Jellyfin.

## Install from the plugin repository

Add this URL under Dashboard > Plugins > Repositories:

`https://raw.githubusercontent.com/TeamTYHBoss/jellyfin-archive-strm/main/manifest.json`

Configure an output folder that Jellyfin can write to, select media types, and set the item cap. Run Dashboard > Scheduled Tasks > "Sync archive.org STRM library".

Point libraries at the generated `Movies`, `TV` and `Music` directories.

Audio note: Jellyfin core only resolves `.strm` files for video. Music `.strm` playback needs a companion plugin such as Jellyfin-STRM-Audio. Without it, music entries may scan but fail to play.

Archive.org content has mixed licensing. Check each item's rights statement before streaming or redistributing it.
