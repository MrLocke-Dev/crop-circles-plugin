# Crop Circles Icon Swap v5 (Windows)

Puts a Crop Circles picture on a Rust Workshop skin as its in-game inventory icon.

During Submit/Update, Rust writes the upload to `%TEMP%\tmpXXXX.tmp\` with `icon.png` (in-game icon),
`workshop_icon.png` (Steam page picture) and `manifest.txt`. This app watches %TEMP% and overwrites the two
pictures with the chosen strain icon (all seven are built in) before Steam uploads them.

1. Open the item in Rust's Workshop editor.
2. Keep your internet on (turning it off makes Steam cancel the upload).
3. Run the app, pick a strain, press Enter, then click Submit/Update in Rust.
4. The app swaps both pictures within milliseconds; let the upload finish.

Build: copy `workshop/*.png` into `icons/`, then
`GOOS=windows GOARCH=amd64 CGO_ENABLED=0 go build -ldflags "-s -w" -o "Crop Circles Icon Swap.exe" .`
