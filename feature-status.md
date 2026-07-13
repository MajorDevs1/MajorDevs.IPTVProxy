# Feature Status

## Filter Preview API
- Status: Implemented
- Endpoint: `POST /diag/providers/{providerIndex}/filter-preview`
- Purpose: Preview channel filtering against a provider playlist without changing the live lineup configuration.
- Behavior:
  - Loads the selected provider playlist without applying the active import filter first.
  - Applies the requested filter overrides using the provider's existing filter logic.
  - Returns passed and excluded channel samples plus a tag summary to help tune mappings such as SkyQ UK.
- Request fields:
  - `filter`
  - `filterKey`
  - `filterRaw`
  - `includeOnly`
  - `includeOnlyTag`
  - `sampleLimit`
  - `tagSummaryLimit`
- Notes:
  - Omitting the request body uses the provider's current filter configuration.
  - Supplying only specific fields overrides just those values for the preview.

## Xtream Playlist Filtering
- Status: Updated
- Change: Removed Xtream pre-filtering during playlist construction.
- Result: Xtream channels are now always loaded into the provider playlist first, then filtered by the normal track filter logic.
- Reason: `tvg-name` regex filtering was being blocked by earlier category-based filtering, which could hide valid channels such as `BBC One South (FHD)`.
