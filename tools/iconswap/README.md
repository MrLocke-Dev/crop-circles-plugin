# Crop Circles Icon Swap v4 (Windows)

Puts a Crop Circles picture on a Rust Workshop skin as its in-game inventory icon.

During Submit/Update, Rust writes the upload to `%TEMP%\tmpXXXX.tmp\` with `icon.png` (in-game icon),
`workshop_icon.png` (Steam page picture) and `manifest.txt`. This app watches %TEMP% and overwrites the two
pictures with the chosen strain icon (all seven are built in) before Steam uploads them.

1. Open the item in Rust's Workshop editor.
2. Run as administrator and the app turns your internet off and back on itself (otherwise disconnect it yourself).
3. Run the app, pick a strain, press Enter, then click Submit/Update in Rust.
4. When it says "Both icons replaced", reconnect your internet.

Build: copy `workshop/*.png` into `icons/`, then
`GOOS=windows GOARCH=amd64 CGO_ENABLED=0 go build -ldflags "-s -w" -o "Crop Circles Icon Swap.exe" .`
